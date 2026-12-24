"""Prepare the eight real ambience recordings for offline playback.

Development dependencies: numpy, soundfile. No pitch changes, synthetic layers,
or time stretching are used. Sources and processing details ship with the app.
"""
import argparse
import json
import os
from pathlib import Path
import sys

CLIPS = {
    "bamboo-wind": (2, 50, .060, 1.5),
    "window-rain": (1, 44, .065, 1.5),
    "eaves-rain": (1, 45, .060, 1.5),
    "lake-shore": (10, 60, .060, 1.5),
    "distant-thunder": (None, 60, .045, 1.5),
    "winter-hearth": (1, 59, .055, 1.5),
    "morning-courtyard": (1, 38, .055, 1.0),
    "snow-steps": (1, 42, .065, .10),
}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source-folder", default=str(Path(os.environ.get("TEMP", ".")) / "glimmer-ambient-real"))
    parser.add_argument("--output", default="src/DesktopFX/data/sounds")
    parser.add_argument("--packages")
    args = parser.parse_args()
    if args.packages:
        sys.path.insert(0, args.packages)
    import numpy as np
    import soundfile as sf
    folder, output = Path(args.source_folder), Path(args.output)
    output.mkdir(parents=True, exist_ok=True)
    processed = []
    for name, (begin, seconds, target, fade_seconds) in CLIPS.items():
        info = json.loads((folder / (name + ".json")).read_text(encoding="utf-8"))
        data, sample_rate = sf.read(folder / (name + ".mp3"), dtype="float32", always_2d=True)
        source_seconds = len(data) / sample_rate
        if source_seconds < 20 or not np.isfinite(data).all():
            raise ValueError("Incomplete or invalid recording: " + name)
        if begin is None:
            # Put an actual distant roll near the beginning of the 10-second preview.
            blocks = np.array([np.mean(data[i * sample_rate:(i + 1) * sample_rate] ** 2)
                               for i in range(int(source_seconds))])
            valid = blocks[2:max(3, len(blocks) - 24)]
            begin = max(1, int(np.argmax(valid)) + 2 - 3)
        end = min(source_seconds - .5, begin + seconds)
        if name == "snow-steps":
            # Cut in quiet spaces between steps; do not overlap two walking rhythms.
            def quiet_near(time):
                first = max(0, int((time - .35) * sample_rate))
                last = min(len(data), int((time + .35) * sample_rate))
                hop = max(1, int(.01 * sample_rate))
                candidates = range(first, last - hop, hop)
                return min(candidates, key=lambda i: float(np.mean(data[i:i + hop] ** 2))) / sample_rate
            begin, end = quiet_near(begin), quiet_near(end)
        segment = data[int(begin * sample_rate):int(end * sample_rate)].copy()
        segment -= segment.mean(axis=0)
        if segment.shape[1] == 1:
            segment = np.repeat(segment, 2, axis=1)
        if segment.shape[1] != 2:
            raise ValueError("Unexpected channel count: " + name)
        if sample_rate != 44100:
            n = np.arange(-48, 49, dtype="float64")
            cutoff = min(18000, sample_rate * .42) / sample_rate
            kernel = 2 * cutoff * np.sinc(2 * cutoff * n) * np.hamming(len(n))
            kernel /= kernel.sum()
            filtered = np.column_stack([np.convolve(segment[:, c], kernel, mode="same") for c in range(2)])
            count = int(len(filtered) * 44100 / sample_rate)
            positions = np.arange(count) * sample_rate / 44100
            segment = np.column_stack([np.interp(positions, np.arange(len(filtered)), filtered[:, c])
                                       for c in range(2)]).astype("float32")
            sample_rate = 44100
        # Gentle level adjustment retains real transients and avoids hard clipping.
        low, high = 0., 30.
        for _ in range(24):
            gain = (low + high) * .5
            rms = float(np.sqrt(np.mean((.85 * np.tanh(segment * gain)) ** 2)))
            if rms < target:
                low = gain
            else:
                high = gain
        segment = (.85 * np.tanh(segment * ((low + high) * .5))).astype("float32")
        fade = int(fade_seconds * sample_rate)
        theta = np.linspace(0, np.pi / 2, fade, dtype="float32")[:, None]
        loop = np.concatenate((segment[fade:-fade],
            segment[-fade:] * np.cos(theta) + segment[:fade] * np.sin(theta)), axis=0)
        peak = float(np.abs(loop).max())
        if peak > .85:
            loop *= .85 / peak
        path = output / (name + ".wav")
        sf.write(path, loop, sample_rate, subtype="PCM_16")
        info.update({"clip_start_seconds": round(begin, 4), "clip_end_seconds": round(end, 4),
                     "loop_crossfade_seconds": fade_seconds, "loop_seconds": len(loop) / sample_rate,
                     "rms": float(np.sqrt(np.mean(loop * loop))), "peak": float(np.abs(loop).max())})
        processed.append(info)
        print(json.dumps(info, ensure_ascii=True), flush=True)
    (output / "nature-sources.json").write_text(json.dumps(processed, indent=2, ensure_ascii=True), encoding="utf-8")
    attribution = output / "ATTRIBUTION.txt"
    marker = "\nNature ambience expansion (8 recordings)\n"
    text = attribution.read_text(encoding="utf-8").split(marker)[0].rstrip() + "\n" + marker
    for info in processed:
        text += (f"\n{info['name']}.wav\n{info['title']}\nSource: {info['source']}\n"
                 f"Source preview: {info['preview']}\nLicense: {info['license']}\n"
                 f"Changes: extracted {info['clip_start_seconds']}-{info['clip_end_seconds']} seconds, "
                 "removed mean signal offset, adjusted level, resampled with an anti-alias filter where needed, "
                 f"applied a {info['loop_crossfade_seconds']}-second loop crossfade, and converted to "
                 "44.1 kHz stereo 16-bit PCM WAV. No synthetic audio layers.\n")
    attribution.write_text(text, encoding="utf-8")


if __name__ == "__main__":
    main()
