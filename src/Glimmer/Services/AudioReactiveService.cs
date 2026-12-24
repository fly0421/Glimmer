using System;
using System.Runtime.InteropServices;
using System.Threading;
using NAudio.Wave;

namespace Glimmer.Services;

/// <summary>
/// 用 WASAPI 回环采集系统正在播放的声音,做简单的能量节拍检测。
/// </summary>
public sealed class AudioReactiveService : IDisposable
{
    private WasapiLoopbackCapture? _capture;
    private double _energy;
    private long _lastBeatTicks;
    private double _pendingBeat;
    private bool _disposed;

    private double _lpBass;
    private double _lpMid;
    private double _bassLevel;
    private double _trebleLevel;

    public bool IsAvailable { get; private set; }

    /// <summary>低频能量 0..1(约 150Hz 以下)。</summary>
    public double BassLevel => _bassLevel;

    /// <summary>高频能量 0..1(约 1.5kHz 以上)。</summary>
    public double TrebleLevel => _trebleLevel;

    public string Status { get; private set; } = "未启用";

    public void Start()
    {
        if (_disposed || _capture != null) return;

        try
        {
            _capture = new WasapiLoopbackCapture();
            _capture.DataAvailable += OnDataAvailable;
            _capture.RecordingStopped += OnRecordingStopped;
            _capture.StartRecording();
            IsAvailable = true;
            Status = "正在监听系统声音";
        }
        catch (Exception ex)
        {
            Status = "不可用:" + ex.Message;
            IsAvailable = false;
            CleanupCapture();
        }
    }

    private void CleanupCapture()
    {
        WasapiLoopbackCapture? capture = _capture;
        _capture = null;
        if (capture == null) return;

        try
        {
            capture.DataAvailable -= OnDataAvailable;
            capture.RecordingStopped -= OnRecordingStopped;
            capture.Dispose();
        }
        catch
        {
            // 忽略
        }

        _bassLevel = 0;
        _trebleLevel = 0;
        _lpBass = 0;
        _lpMid = 0;
    }

    private static void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        // 音频设备变化时停止;下次启用会重新创建
    }

    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded <= 0) return;

        WaveFormat? format = _capture?.WaveFormat;
        if (format == null) return;

        int channels = Math.Max(1, format.Channels);
        int sampleRate = Math.Max(8000, format.SampleRate);
        double alphaBass = 1.0 - Math.Exp(-2.0 * Math.PI * 150.0 / sampleRate);
        double alphaMid = 1.0 - Math.Exp(-2.0 * Math.PI * 1500.0 / sampleRate);

        double sum = 0;
        double sumBass = 0;
        double sumTreble = 0;
        int frames = 0;

        try
        {
            if (format.Encoding == WaveFormatEncoding.IeeeFloat && format.BitsPerSample == 32)
            {
                ReadOnlySpan<float> samples =
                    MemoryMarshal.Cast<byte, float>(e.Buffer.AsSpan(0, e.BytesRecorded));
                frames = samples.Length / channels;
                for (int f = 0; f < frames; f++)
                {
                    double x = 0;
                    int baseIndex = f * channels;
                    for (int c = 0; c < channels; c++) x += samples[baseIndex + c];
                    x /= channels;

                    sum += x * x;
                    _lpBass += (x - _lpBass) * alphaBass;
                    sumBass += _lpBass * _lpBass;
                    _lpMid += (x - _lpMid) * alphaMid;
                    double high = x - _lpMid;
                    sumTreble += high * high;
                }
            }
            else if (format.BitsPerSample == 16)
            {
                ReadOnlySpan<short> samples =
                    MemoryMarshal.Cast<byte, short>(e.Buffer.AsSpan(0, e.BytesRecorded));
                frames = samples.Length / channels;
                for (int f = 0; f < frames; f++)
                {
                    double x = 0;
                    int baseIndex = f * channels;
                    for (int c = 0; c < channels; c++) x += samples[baseIndex + c] / 32768.0;
                    x /= channels;

                    sum += x * x;
                    _lpBass += (x - _lpBass) * alphaBass;
                    sumBass += _lpBass * _lpBass;
                    _lpMid += (x - _lpMid) * alphaMid;
                    double high = x - _lpMid;
                    sumTreble += high * high;
                }
            }
            else
            {
                return;
            }
        }
        catch
        {
            return;
        }

        if (frames <= 0) return;

        double rms = Math.Sqrt(sum / frames);
        double bassRms = Math.Sqrt(sumBass / frames);
        double trebleRms = Math.Sqrt(sumTreble / frames);

        double bufferSeconds = frames / (double)sampleRate;
        double attack = 1.0 - Math.Exp(-bufferSeconds * 26.0);
        double release = 1.0 - Math.Exp(-bufferSeconds * 5.0);

        double targetBass = Math.Clamp(bassRms * 7.0, 0.0, 1.0);
        double targetTreble = Math.Clamp(trebleRms * 10.0, 0.0, 1.0);
        _bassLevel += (targetBass - _bassLevel) * (targetBass > _bassLevel ? attack : release);
        _trebleLevel += (targetTreble - _trebleLevel) * (targetTreble > _trebleLevel ? attack : release);
        _bassLevel = Math.Clamp(_bassLevel, 0.0, 1.0);
        _trebleLevel = Math.Clamp(_trebleLevel, 0.0, 1.0);

        _energy = _energy <= 0 ? rms : _energy * 0.92 + rms * 0.08;

        long now = Environment.TickCount64;
        if (rms > 0.012 && rms > _energy * 1.45 && now - _lastBeatTicks > 200)
        {
            _lastBeatTicks = now;
            double strength = Math.Clamp(rms * 9.0, 0.6, 2.5);
            Interlocked.Exchange(ref _pendingBeat, strength);
        }
    }

    public double ConsumeBeat()
    {
        return Interlocked.Exchange(ref _pendingBeat, 0.0);
    }

    public void Stop()
    {
        CleanupCapture();
        IsAvailable = false;
        Status = "已关闭";
        _bassLevel = 0;
        _trebleLevel = 0;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        CleanupCapture();
    }
}
