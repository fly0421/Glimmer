using System;
using System.Buffers.Binary;
using System.IO;
using NAudio.Wave;

namespace Glimmer.Services;

/// <summary>Recordings are decoded once per selected sound and shared between voices.</summary>
internal static class RecordedAmbient
{
    private static readonly Lazy<float[]> Rain = new(() => Load("rain"));
    private static readonly Lazy<float[]> Water = new(() => Load("water"));
    private static readonly Lazy<float[]> Fire = new(() => Load("fire"));
    private static readonly Lazy<float[]> Stream = new(() => Load("stream"));
    private static readonly Lazy<float[]> Chimes = new(() => Load("chimes"));
    private static readonly Lazy<float[]> ShellChimes = new(() => Load("shell-chimes"));
    private static readonly Lazy<float[]> BambooWind = new(() => Load("bamboo-wind"));
    private static readonly Lazy<float[]> WindowRain = new(() => Load("window-rain"));
    private static readonly Lazy<float[]> EavesRain = new(() => Load("eaves-rain"));
    private static readonly Lazy<float[]> LakeShore = new(() => Load("lake-shore"));
    private static readonly Lazy<float[]> DistantThunder = new(() => Load("distant-thunder"));
    private static readonly Lazy<float[]> WinterHearth = new(() => Load("winter-hearth"));
    private static readonly Lazy<float[]> MorningCourtyard = new(() => Load("morning-courtyard"));
    private static readonly Lazy<float[]> SnowSteps = new(() => Load("snow-steps"));

    internal static float[]? ForScene(AmbientScene scene) => scene switch
    {
        AmbientScene.Rain or AmbientScene.Thunder => Rain.Value,
        AmbientScene.Water => Water.Value, AmbientScene.Fire => Fire.Value,
        AmbientScene.Stream => Stream.Value, AmbientScene.Chimes => Chimes.Value,
        AmbientScene.ShellChimes => ShellChimes.Value,
        AmbientScene.BambooWind => BambooWind.Value, AmbientScene.WindowRain => WindowRain.Value,
        AmbientScene.EavesRain => EavesRain.Value, AmbientScene.LakeShore => LakeShore.Value,
        AmbientScene.DistantThunder => DistantThunder.Value, AmbientScene.WinterHearth => WinterHearth.Value,
        AmbientScene.MorningCourtyard => MorningCourtyard.Value, AmbientScene.SnowSteps => SnowSteps.Value, _ => null,
    };

    internal static void Preload(AmbientScene scene) => _ = ForScene(scene);

    private static float[] Load(string name)
    {
        using System.IO.Stream stream = typeof(RecordedAmbient).Assembly.GetManifestResourceStream($"Glimmer.Audio.{name}.wav")
            ?? throw new InvalidDataException($"内置环境音录音缺失：{name}");
        using var reader = new WaveFileReader(stream);
        if (reader.WaveFormat.SampleRate != 44100 || reader.WaveFormat.Channels != 2 ||
            reader.WaveFormat.BitsPerSample != 16 || reader.WaveFormat.Encoding != WaveFormatEncoding.Pcm)
            throw new InvalidDataException($"内置环境音格式不正确：{name}");
        byte[] bytes = new byte[checked((int)reader.Length)];
        int read = 0;
        while (read < bytes.Length)
        {
            int count = reader.Read(bytes, read, bytes.Length - read);
            if (count == 0) throw new EndOfStreamException($"内置环境音录音不完整：{name}");
            read += count;
        }
        if (bytes.Length < 44100 * 4 || bytes.Length % 4 != 0)
            throw new InvalidDataException($"内置环境音录音长度不正确：{name}");
        float[] samples = new float[bytes.Length / 2];
        for (int i = 0; i < samples.Length; i++)
            samples[i] = BinaryPrimitives.ReadInt16LittleEndian(bytes.AsSpan(i * 2, 2)) / 32768f;
        return samples;
    }
}
