using System;

namespace Glimmer.Services;

internal sealed partial class AmbientSceneVoice
{
    private uint _natureRng = 0x4D7AC12Bu;
    private double _natureTime;
    private float _oceanElapsed, _oceanDuration = 7.4f;

    private float NatureRandom() => (NextNoise(ref _natureRng) + 1f) * 0.5f;

    private void GenerateRecordedNature(out float l, out float r)
    {
        float[] recording = _natureRecording ??= RecordedAmbient.ForScene(_scene)
            ?? throw new InvalidOperationException("该声景没有内置录音。");
        l = recording[_natureRecordingPosition++];
        r = recording[_natureRecordingPosition++];
        if (_natureRecordingPosition == recording.Length) _natureRecordingPosition = 0;
    }

    private void GenerateOcean(out float l, out float r)
    {
        _oceanElapsed += Dt;
        if (_oceanElapsed >= _oceanDuration)
        {
            _oceanElapsed = 0;
            _oceanDuration = 6f + NatureRandom() * 3.5f;
        }
        float p = _oceanElapsed / _oceanDuration;
        float wave = MathF.Sin(MathF.PI * MathF.Pow(p, 0.65f));
        float swell = wave * wave;
        float nl = NextNoise(ref _rngL), nr = NextNoise(ref _rngR);
        _lpL1 += 0.012f * (nl - _lpL1);
        _lpR1 += 0.012f * (nr - _lpR1);
        float foamCut = 0.045f + swell * 0.11f;
        _lpL2 += foamCut * (nl - _lpL2);
        _lpR2 += foamCut * (nr - _lpR2);
        _lpHL1 += 0.08f * (_lpL2 - _lpHL1);
        _lpHR1 += 0.08f * (_lpR2 - _lpHR1);
        float strength = (0.14f + swell * 1.5f) * 0.65f;
        l = (_lpL1 * 2.4f + (_lpHL1 - _lpL1) * 1.5f) * strength;
        r = (_lpR1 * 2.4f + (_lpHR1 - _lpR1) * 1.5f) * strength;
    }

    private void GenerateCrickets(out float l, out float r)
    {
        _natureTime += Dt;
        GenerateWind(0.06f, 0.08f, out l, out r);
        float left = CricketPhrase(_natureTime, 2.3, 0.48f, 21f, 3150f);
        float right = CricketPhrase(_natureTime + 0.83, 3.1, 0.62f, 26f, 3870f);
        l += left * 0.22f + right * 0.06f;
        r += right * 0.22f + left * 0.06f;
    }

    private static float CricketPhrase(double time, double period, float length, float pulses, float pitch)
    {
        float t = (float)(time % period);
        if (t >= length) return 0;
        float phrase = MathF.Sin(MathF.PI * t / length);
        float pulse = MathF.Max(0, MathF.Sin(TwoPi * t * pulses));
        double phase = time * pitch * TwoPi + 0.4 * Math.Sin(time * 23);
        return (float)Math.Sin(phase) * phrase * phrase * pulse * pulse * pulse;
    }

}
