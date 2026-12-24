using System;
using NAudio.Wave;
using Glimmer.Engine;

namespace Glimmer.Services;

public enum AmbientScene
{
    None = 0,
    Rain = 1,
    Thunder = 2,
    Wind = 3,
    Breeze = 4,
    Water = 5,
    Forest = 6,
    Fire = 7,
    Ocean = 8,
    Stream = 9,
    Crickets = 10,
    Chimes = 11,
    ShellChimes = 12,
    BambooWind = 13,
    WindowRain = 14,
    EavesRain = 15,
    LakeShore = 16,
    DistantThunder = 17,
    WinterHearth = 18,
    MorningCourtyard = 19,
    SnowSteps = 20,
}

/// <summary>
/// 主题环境音：内置实录与合成声景，无需联网播放。
/// 切换声音时交叉淡入淡出，保持各声景独立的合成状态。
/// </summary>
public sealed class AmbientSoundService : IDisposable
{
    private readonly object _sync = new();
    private WaveOutEvent? _output;
    private AmbientSampleProvider? _provider;
    private bool _disposed;
    private bool _failing;
    private DateTime _retryAtUtc;
    private DateTime _disabledSince;

    public bool IsAvailable => _output != null && _provider != null;

    public string Status { get; private set; } = "未启用";

    public static string SceneName(AmbientScene scene) => scene switch
    {
        AmbientScene.Rain => "自然雨声", AmbientScene.Thunder => "雷雨",
        AmbientScene.Wind => "旷野风声", AmbientScene.Breeze => "轻柔微风",
        AmbientScene.Water => "清脆水滴", AmbientScene.Forest => "林间鸟鸣",
        AmbientScene.Fire => "篝火噼啪", AmbientScene.Ocean => "海浪",
        AmbientScene.Stream => "山间溪流", AmbientScene.Crickets => "夏夜虫鸣",
        AmbientScene.Chimes => "木质风铃", AmbientScene.ShellChimes => "果壳风铃",
        AmbientScene.BambooWind => "竹林风声", AmbientScene.WindowRain => "雨打窗户",
        AmbientScene.EavesRain => "雨落屋檐", AmbientScene.LakeShore => "湖水拍岸",
        AmbientScene.DistantThunder => "山谷远雷", AmbientScene.WinterHearth => "冬夜炉火",
        AmbientScene.MorningCourtyard => "清晨庭院", AmbientScene.SnowSteps => "雪地脚步", _ => "静音",
    };

    public static AmbientScene ForTheme(ThemeKind kind) => kind switch
    {
        ThemeKind.Rain => AmbientScene.Rain,
        ThemeKind.NeonRain or ThemeKind.WaterDrop => AmbientScene.WindowRain,
        ThemeKind.Thunderstorm => AmbientScene.DistantThunder,
        ThemeKind.BambooShadow => AmbientScene.BambooWind,
        ThemeKind.Ink => AmbientScene.EavesRain,
        ThemeKind.Ripples or ThemeKind.LotusPond => AmbientScene.LakeShore,
        ThemeKind.SnowLamp => AmbientScene.WinterHearth,
        ThemeKind.Bloom or ThemeKind.LavenderField => AmbientScene.MorningCourtyard,
        ThemeKind.Snow or ThemeKind.Snowflakes => AmbientScene.SnowSteps,
        ThemeKind.MistyMountains => AmbientScene.Rain,
        ThemeKind.Bubble or ThemeKind.PolarIce => AmbientScene.Water,
        ThemeKind.Koi => AmbientScene.Stream,
        ThemeKind.BlueTears or ThemeKind.Underwater or ThemeKind.SeaMoon or ThemeKind.CoralGarden => AmbientScene.Ocean,
        ThemeKind.Firefly or ThemeKind.FireflyGrove or ThemeKind.MoonFlower => AmbientScene.Crickets,
        ThemeKind.WindChime => AmbientScene.Chimes,
        ThemeKind.Ember => AmbientScene.Fire,
        ThemeKind.Leaf or ThemeKind.Ginkgo or ThemeKind.Sakura or ThemeKind.Dandelion
            or ThemeKind.PetalTornado or ThemeKind.Butterfly
            or ThemeKind.DewWeb or ThemeKind.RoseStardust => AmbientScene.Forest,
        ThemeKind.CloudSea or ThemeKind.Lanterns
            or ThemeKind.TeaSmoke => AmbientScene.Breeze,
        _ => AmbientScene.Wind,
    };

    public void Update(AmbientScene scene, bool enabled, float volume, string? pausedStatus = null)
    {
        lock (_sync)
        {
            if (_disposed) return;
            float target = Math.Clamp(volume, 0f, 1f) * 0.7f;

            if (enabled)
            {
                if (_failing && DateTime.UtcNow < _retryAtUtc) return;
                _failing = false;
                _disabledSince = default;
                if (_output?.PlaybackState == PlaybackState.Stopped) StopLocked();
                if (_output == null) StartLocked();
                if (_provider != null)
                {
                    try
                    {
                        _provider.RequestScene(scene);
                        _provider.TargetVolume = target;
                        Status = target == 0 ? $"已静音 · {SceneName(scene)}" : $"播放中 · {SceneName(scene)}";
                    }
                    catch (Exception ex)
                    {
                        StopLocked();
                        _failing = true; _retryAtUtc = DateTime.UtcNow.AddSeconds(15);
                        Status = "环境音加载失败：" + ex.Message;
                    }
                }
            }
            else if (_output != null)
            {
                if (_provider != null)
                {
                    _provider.TargetVolume = 0f;
                    _provider.RequestScene(AmbientScene.None);
                }

                if (_disabledSince == default)
                {
                    _disabledSince = DateTime.UtcNow;
                }
                else if ((DateTime.UtcNow - _disabledSince).TotalMilliseconds > 1300)
                {
                    StopLocked();
                }
            }
            if (!enabled)
            {
                _failing = false;
                Status = pausedStatus ?? "未启用";
            }
        }
    }

    private void StartLocked()
    {
        try
        {
            _provider = new AmbientSampleProvider();
            _output = new WaveOutEvent { DesiredLatency = 220, NumberOfBuffers = 3 };
            _output.Init(_provider);
            _output.Play();
            Status = "播放中";
        }
        catch (Exception ex)
        {
            Status = "音频设备不可用，15 秒后重试：" + ex.Message;
            _failing = true;
            _retryAtUtc = DateTime.UtcNow.AddSeconds(15);
            try { _output?.Dispose(); } catch { }
            _output = null;
            _provider = null;
        }
    }

    private void StopLocked()
    {
        WaveOutEvent? output = _output;
        _output = null;
        _provider = null;
        try
        {
            output?.Stop();
            output?.Dispose();
        }
        catch
        {
            // 忽略
        }

        Status = "未启用";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        lock (_sync)
        {
            StopLocked();
        }
    }
}

internal sealed class AmbientSampleProvider : ISampleProvider
{
    private const int SampleRate = 44100;
    private const float BlendStep = 1f / (SampleRate * 0.35f); // About one second to settle.
    private const int SceneCount = (int)AmbientScene.SnowSteps + 1;
    private readonly AmbientSceneVoice[] _voices = new AmbientSceneVoice[SceneCount];
    private readonly float[] _weights = new float[SceneCount];
    private volatile int _requestedScene;
    private volatile float _targetVolume;
    private float _volume;

    public AmbientSampleProvider()
    {
        for (int i = 1; i < _voices.Length; i++) _voices[i] = new AmbientSceneVoice((AmbientScene)i);
    }

    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 2);
    public float TargetVolume { get => _targetVolume; set => _targetVolume = Math.Clamp(value, 0f, 1f); }
    public void RequestScene(AmbientScene scene)
    {
        RecordedAmbient.Preload(scene); // Decode on the caller before publishing the audio-thread request.
        _requestedScene = Enum.IsDefined(scene) ? (int)scene : 0;
    }

    public int Read(float[] buffer, int offset, int count)
    {
        for (int f = 0; f < count / 2; f++)
        {
            int requested = _requestedScene;
            _volume += (_targetVolume - _volume) * 0.00035f;
            float l = 0f, r = 0f;
            for (int i = 1; i < _voices.Length; i++)
            {
                float target = i == requested ? 1f : 0f;
                float weight = _weights[i] + (target - _weights[i]) * BlendStep;
                if (target == 0 && weight < 0.00001f) weight = 0;
                _weights[i] = weight;
                if (weight == 0) continue;
                _voices[i].GenerateFrame(out float left, out float right);
                l += left * weight; r += right * weight;
            }
            buffer[offset + f * 2] = Math.Clamp(l * _volume, -1f, 1f);
            buffer[offset + f * 2 + 1] = Math.Clamp(r * _volume, -1f, 1f);
        }
        if ((count & 1) != 0) buffer[offset + count - 1] = 0;
        return count;
    }
}

internal sealed partial class AmbientSceneVoice
{
    private const int SampleRate = 44100;
    private const float Dt = 1f / SampleRate;
    private const float TwoPi = (float)(Math.PI * 2.0);
    private readonly AmbientScene _scene;
    private float[]? _rainRecording;
    private int _rainPosition;
    private float[]? _natureRecording;
    private int _natureRecordingPosition;

    private uint _rngL = 0x1234567u;
    private uint _rngR = 0x89ABCDEu;
    private uint _rngE = 0x51F15EEDu;

    private float _lpL1, _lpL2, _lpR1, _lpR2;
    private float _lpHL1, _lpHL2, _lpHR1, _lpHR2;
    private float _phX;



    private float _thunderTimer, _thunderPhase, _thunderDur, _thunderRollPhase;

    private float _birdTimer, _birdElapsed, _birdNoteDur, _birdFreq, _birdPhase, _birdGap;
    private int _birdNotesLeft;


    private double _windTime;
    private float _windGustElapsed, _windGustDuration, _windGustPower;
    private float _windRumbleL1, _windRumbleL2, _windRumbleR1, _windRumbleR2;
    private float _windSubL, _windSubR;
    private float _windAirL1, _windAirL2, _windAirR1, _windAirR2;
    private float _windResLowL, _windResBandL, _windResLowR, _windResBandR;

    public AmbientSceneVoice(AmbientScene scene)
    {
        _scene = scene;
        ResetScene();
    }

    public void GenerateFrame(out float l, out float r)
    {
        l = 0f; r = 0f;
        switch (_scene)
        {
            case AmbientScene.Rain:
                GenerateRain(out l, out r);
                break;
            case AmbientScene.Thunder:
                GenerateRain(out l, out r);
                GenerateThunder(out float thunderL, out float thunderR);
                l += thunderL; r += thunderR;
                break;
            case AmbientScene.Wind:
                GenerateWind(1.0f, 0.11f, out l, out r);
                break;
            case AmbientScene.Breeze:
                GenerateWind(0.72f, 0.08f, out l, out r);
                break;
            case AmbientScene.Water:
            case AmbientScene.Fire:
            case AmbientScene.Stream:
            case AmbientScene.Chimes:
            case AmbientScene.ShellChimes:
            case AmbientScene.BambooWind:
            case AmbientScene.WindowRain:
            case AmbientScene.EavesRain:
            case AmbientScene.LakeShore:
            case AmbientScene.DistantThunder:
            case AmbientScene.WinterHearth:
            case AmbientScene.MorningCourtyard:
            case AmbientScene.SnowSteps:
                GenerateRecordedNature(out l, out r);
                break;
            case AmbientScene.Forest:
                GenerateWind(0.28f, 0.10f, out l, out r);
                GenerateForestExtra(ref l, ref r);
                break;
            case AmbientScene.Ocean:
                GenerateOcean(out l, out r);
                break;
            case AmbientScene.Crickets:
                GenerateCrickets(out l, out r);
                break;
        }
    }

    private void ResetScene()
    {
        _lpL1 = _lpL2 = _lpR1 = _lpR2 = 0f;
        _lpHL1 = _lpHL2 = _lpHR1 = _lpHR2 = 0f;
        _phX = 0.5f;


        _thunderTimer = 5f;
        _thunderPhase = 0f;
        _thunderDur = 0f;
        _thunderRollPhase = 0f;

        _birdTimer = 1.0f;
        _birdNotesLeft = 0;
        _birdElapsed = 0f;
        _birdGap = 0f;
        _birdPhase = 0f;

    }

    private static float NextNoise(ref uint state)
    {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        return (state & 0xFFFFFF) / 8388607.5f - 1f;
    }

    private void GenerateRain(out float l, out float r)
    {
        float[] recording = _rainRecording ??= RecordedRain.Samples;
        l = recording[_rainPosition++];
        r = recording[_rainPosition++];
        if (_rainPosition == recording.Length) _rainPosition = 0;
    }

    private void GenerateThunder(out float l, out float r)
    {
        l = 0f;
        r = 0f;

        _thunderTimer -= Dt;
        if (_thunderTimer <= 0f)
        {
            _thunderTimer = 8f + (NextNoise(ref _rngE) + 1f) * 7f;
            _thunderPhase = 0f;
            _thunderDur = 3.2f + (NextNoise(ref _rngE) + 1f) * 2.4f;
            _thunderRollPhase = 0f;
        }

        if (_thunderDur <= 0f) return;

        _thunderPhase += Dt;
        if (_thunderPhase >= _thunderDur)
        {
            _thunderDur = 0f;
            return;
        }

        float p = _thunderPhase;
        float env = (1f - MathF.Exp(-p * 5.5f)) * MathF.Exp(-p * 0.9f);
        _thunderRollPhase += Dt * TwoPi * 0.33f;
        float roll = 0.72f + 0.28f * MathF.Sin(_thunderRollPhase) + 0.12f * NextNoise(ref _rngE);
        if (roll < 0.2f) roll = 0.2f;

        float nl = NextNoise(ref _rngR);
        float nr = NextNoise(ref _rngL);
        _lpHL1 += 0.012f * (nl - _lpHL1);
        _lpHL2 += 0.035f * (_lpHL1 - _lpHL2);
        _lpHR1 += 0.012f * (nr - _lpHR1);
        _lpHR2 += 0.035f * (_lpHR1 - _lpHR2);

        float g = env * roll * 5.5f;
        l = _lpHL2 * g;
        r = _lpHR2 * g;
    }

    private void GenerateWind(float gain, float lfoHz, out float l, out float r)
    {
        float nl = NextNoise(ref _rngL);
        float nr = NextNoise(ref _rngR);
        _windTime += Dt;
        if (_windGustDuration == 0)
        {
            _windGustDuration = 5.8f * 0.11f / lfoHz;
            _windGustPower = 0.9f;
        }
        _windGustElapsed += Dt;
        if (_windGustElapsed >= _windGustDuration)
        {
            _windGustElapsed = 0;
            _windGustDuration = (4f + (NextNoise(ref _rngE) + 1f) * 2.5f) * 0.11f / lfoHz;
            _windGustPower = 0.65f + (NextNoise(ref _rngE) + 1f) * 0.175f;
        }
        float swell = MathF.Sin(MathF.PI * _windGustElapsed / _windGustDuration);
        float gust = swell * swell * _windGustPower;
        float drift = (float)Math.Sin(_windTime * 0.43);

        // Correlated turbulence gives a coherent gust, with a small moving stereo image.
        float center = (nl + nr) * 0.5f;
        float inputL = center * 0.65f + nl * 0.35f;
        float inputR = center * 0.65f + nr * 0.35f;
        _windRumbleL1 += 0.013f * (inputL - _windRumbleL1);
        _windRumbleL2 += 0.013f * (_windRumbleL1 - _windRumbleL2);
        _windRumbleR1 += 0.013f * (inputR - _windRumbleR1);
        _windRumbleR2 += 0.013f * (_windRumbleR1 - _windRumbleR2);
        _windSubL += 0.0025f * (_windRumbleL2 - _windSubL);
        _windSubR += 0.0025f * (_windRumbleR2 - _windSubR);

        // Two low-pass stages remove the high-frequency hiss; gusts open the filter.
        float cutoff = 0.035f + gust * 0.06f;
        _windAirL1 += cutoff * (inputL - _windAirL1);
        _windAirL2 += cutoff * (_windAirL1 - _windAirL2);
        _windAirR1 += cutoff * (inputR - _windAirR1);
        _windAirR2 += cutoff * (_windAirR1 - _windAirR2);

        // A noise-driven resonance rises with the gust, rather than a continuous sine tone.
        float resonance = 2f * MathF.Sin(MathF.PI * (180f + 250f * gust + 24f * drift) / SampleRate);
        _windResLowL += resonance * _windResBandL;
        _windResBandL += resonance * (inputL - _windResLowL - 0.28f * _windResBandL);
        _windResLowR += resonance * _windResBandR;
        _windResBandR += resonance * (inputR - _windResLowR - 0.28f * _windResBandR);
        float howl = (_scene == AmbientScene.Wind ? 0.65f : _scene == AmbientScene.Breeze ? 0.18f : 0.08f) * gust * gust;
        float strength = (0.22f + gust * 0.78f) * gain;
        float pan = drift * 0.10f;
        l = ((_windRumbleL2 - _windSubL) * 3f + (_windAirL2 - _windRumbleL2) * 2.3f
            + _windResBandL * howl) * strength * (1f - pan);
        r = ((_windRumbleR2 - _windSubR) * 3f + (_windAirR2 - _windRumbleR2) * 2.3f
            + _windResBandR * howl) * strength * (1f + pan);
    }

    private void GenerateForestExtra(ref float l, ref float r)
    {
        float nl = NextNoise(ref _rngE);
        float nr = NextNoise(ref _rngE);

        _lpHL1 += 0.35f * (nl - _lpHL1);
        _lpHR1 += 0.35f * (nr - _lpHR1);

        _phX += Dt * TwoPi * 0.21f;
        float flutL = MathF.Max(0f, MathF.Sin(_phX * 3.1f));
        float flutR = MathF.Max(0f, MathF.Sin(_phX * 2.6f + 1.2f));
        l += (nl - _lpHL1) * flutL * flutL * 0.025f;
        r += (nr - _lpHR1) * flutR * flutR * 0.022f;

        _birdTimer -= Dt;
        if (_birdTimer <= 0f && _birdNotesLeft <= 0 && _birdElapsed <= 0f)
        {
            _birdTimer = 2.6f + (NextNoise(ref _rngE) + 1f) * 1.0f;
            _birdNotesLeft = 3 + (int)((NextNoise(ref _rngE) + 1f) * 1.4f);
            _birdFreq = 1700f + (NextNoise(ref _rngE) + 1f) * 450f;
            _birdPhase = 0f;
            _birdElapsed = 0f;
            _birdNoteDur = 0.12f + (NextNoise(ref _rngE) + 1f) * 0.04f;
            _birdGap = 0.02f;
        }

        if (_birdNotesLeft > 0)
        {
            if (_birdElapsed <= 0f && _birdGap > 0f)
            {
                _birdGap -= Dt;
            }
            else
            {
                _birdElapsed += Dt;
                float prog = _birdElapsed / _birdNoteDur;
                if (prog >= 1f)
                {
                    _birdElapsed = 0f;
                    _birdNotesLeft--;
                    _birdGap = 0.08f;
                    _birdFreq *= 1.035f;
                }
                else
                {
                    float glide = 1f + 0.28f * MathF.Sin(prog * MathF.PI) - 0.20f * prog
                        + 0.045f * MathF.Sin(prog * TwoPi * 2f);
                    _birdPhase += Dt * TwoPi * _birdFreq * glide;
                    if (_birdPhase >= TwoPi) _birdPhase -= TwoPi;
                    float env = MathF.Sin(prog * MathF.PI);
                    env = env * env * 0.32f;
                    float s = (0.88f * MathF.Sin(_birdPhase) + 0.12f * MathF.Sin(_birdPhase * 2f)) * env;
                    l += s;
                    r += s * 0.85f;
                }
            }
        }
    }

}
