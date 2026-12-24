"""Fetch the explicitly selected public recordings and their license metadata.

Development only. Run with --proxy when the local network requires one.
No network access is needed by the published application.
"""
import argparse
import concurrent.futures
import html
import json
import os
from pathlib import Path
import re
import urllib.request

SOURCES = [
    ("bamboo-wind", 808163, ["bamboo"]),
    ("window-rain", 432237, ["window"]),
    ("eaves-rain", 645923, ["roof", "drip"]),
    ("lake-shore", 568819, ["lake"]),
    ("distant-thunder", 648668, ["thunder"]),
    ("winter-hearth", 717579, ["fire"]),
    ("morning-courtyard", 798842, ["garden", "morning"]),
    ("snow-steps", 611277, ["snow"]),
]


def request(url, proxy, limit=None):
    last = None
    for attempt in range(3):
        active_proxy = proxy if attempt != 1 else None
        proxies = {"http": active_proxy, "https": active_proxy} if active_proxy else {}
        opener = urllib.request.build_opener(urllib.request.ProxyHandler(proxies))
        try:
            req = urllib.request.Request(url, headers={
                "User-Agent": "Mozilla/5.0", "Referer": "https://freesound.org/",
            })
            with opener.open(req, timeout=12) as response:
                if limit is None:
                    return response.read(), response.geturl()
                content = b""
                while len(content) < limit:
                    try:
                        block = response.read(4096)
                    except TimeoutError:
                        if content:
                            return content, response.geturl()
                        raise
                    if not block:
                        break
                    content += block
                    if b"creativecommons.org/" in content and b"</title>" in content:
                        break
                return content, response.geturl()
        except Exception as error:
            last = error
    raise last


def fetch(source, folder, proxy):
    name, sound_id, keywords = source
    manifest = folder / (name + ".json")
    audio = folder / (name + ".mp3")
    if manifest.exists() and audio.exists():
        print("CACHED " + name, flush=True)
        return
    print("FETCHING " + name, flush=True)
    widget, _ = request(f"https://freesound.org/embed/sound/iframe/{sound_id}/simple/medium/", proxy)
    widget = widget.decode("utf-8", "replace")
    canonical = re.search(r'https://freesound.org/people/[^\s"<>]+/sounds/' + str(sound_id) + '/', widget)
    preview = re.search(r'https://cdn\.freesound\.org/[^\s"<>]+-lq\.mp3', widget)
    if not canonical or not preview:
        raise ValueError("Missing sound metadata: " + name)
    page, page_url = request(canonical.group(), proxy, 250000)
    page = page.decode("utf-8", "replace")
    title = re.search(r"<title>(.*?)</title>", page, re.S)
    if not title:
        raise ValueError("Missing recording title: " + name)
    title = html.unescape(title.group(1)).strip()
    if not any(word in title.lower() for word in keywords):
        raise ValueError(f"Source does not match requested sound: {name}: {title}")
    licenses = re.findall(r'https?://creativecommons.org/[^\s"<>]+', page)
    licenses = list(dict.fromkeys(html.unescape(value) for value in licenses))
    accepted = next((value for value in licenses if any(path in value for path in [
        "/publicdomain/zero/1.0/", "/licenses/by/4.0/", "/licenses/by/3.0/",
    ])), None)
    if not accepted:
        raise ValueError("Unverified recording license: " + name + " " + str(licenses))
    print("VERIFIED " + name + " " + title + " " + accepted, flush=True)
    preview_url = preview.group().replace("-lq.mp3", "-hq.mp3")
    content, _ = request(preview_url, proxy)
    if len(content) < 10000:
        raise ValueError("Audio download incomplete: " + name)
    audio.write_bytes(content)
    info = {"name": name, "sound_id": sound_id, "title": title, "source": page_url,
            "preview": preview_url, "license": accepted, "bytes": len(content)}
    manifest.write_text(json.dumps(info, ensure_ascii=True, indent=2), encoding="utf-8")
    print("SAVED " + json.dumps(info, ensure_ascii=True), flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--proxy")
    parser.add_argument("--folder", default=str(Path(os.environ.get("TEMP", ".")) / "glimmer-ambient-real"))
    args = parser.parse_args()
    folder = Path(args.folder)
    folder.mkdir(parents=True, exist_ok=True)
    errors = []
    with concurrent.futures.ThreadPoolExecutor(max_workers=1) as pool:
        futures = {pool.submit(fetch, source, folder, args.proxy): source[0] for source in SOURCES}
        for future in concurrent.futures.as_completed(futures):
            try:
                future.result()
            except Exception as error:
                errors.append(futures[future])
                print("FAILED " + futures[future] + ": " + str(error), flush=True)
    if errors:
        raise SystemExit("Incomplete recordings: " + ", ".join(errors))


if __name__ == "__main__":
    main()
