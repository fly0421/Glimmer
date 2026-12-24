using System;
using System.Collections.Generic;
using Glimmer.Models;

namespace Glimmer.Engine;

public sealed partial class ParticleEngine
{
    private double _poeticDensity = -1;
    private double _poeticTime;

    private bool UsesPoeticScene(AppSettings settings) =>
        (!settings.UseCustomParticles || _sprites.Count == 0) &&
        (_themeKind is ThemeKind.Koi or ThemeKind.Constellation or ThemeKind.MoonFlower or ThemeKind.WindChime or
         ThemeKind.MistyMountains or ThemeKind.SeaMoon or ThemeKind.TeaSmoke or ThemeKind.RoseStardust or
         ThemeKind.GlassMarbles or ThemeKind.PaperPlanes);

    private void FillPoeticScene(AppSettings settings, double width, double height)
    {
        _particles.Clear(); _poeticDensity = TargetCount(settings);
        if (_poeticDensity <= 0) return;
        IReadOnlyList<SpriteData> s = BuiltInSpriteLibrary.GetArtSprites(_themeKind, _brightBackdrop);
        if (s.Count < 3) return;
        double unit = Math.Clamp(height / 800, 0.65, 1.3);
        switch (_themeKind)
        {
            case ThemeKind.Koi:
                if (s.Count < 4) return;
                for (int i = 0; i < Math.Clamp((int)(_poeticDensity / 28), 2, 9); i++)
                {
                    int variant = i % 2; double phase = Rand(0, Math.PI * 2), frequency = Rand(0.045, 0.075), size = Rand(46, 68) * unit, lane = Rand(0.42, 0.62);
                    var tail = ArtParticle(s[variant + 2], 1, 0.5, lane, size * 0.55, 0.91, width, height);
                    tail.PivotX = 170.0 / 192; tail.Phase = phase; tail.PhaseSpeed = frequency; tail.BaseSpeed = size;
                    var body = ArtParticle(s[variant], 0, 0.5, lane, size, 0.96, width, height);
                    body.Phase = phase; body.PhaseSpeed = frequency;
                }
                var rings = BuiltInSpriteLibrary.GetWaterRipples(_brightBackdrop);
                if (rings.Count > 0) for (int i = 0; i < 4; i++) ArtParticle(rings[i % rings.Count], 2, Rand(0.1, 0.9), Rand(0.3, 0.9), Rand(35, 70), 0.42, width, height);
                break;
            case ThemeKind.Constellation:
                if (s.Count < 5) return;
                for (int i = 0; i < Math.Clamp((int)(_poeticDensity * 0.5), 15, 160); i++) ArtParticle(s[4], 2, Rand(0, 1), Rand(0, 1), Rand(0.8, 2), Rand(0.30, 0.8), width, height);
                for (int i = 0; i < 2; i++)
                {
                    double phase = i * 8, size = Math.Min(width * 0.24, height * 0.42), x = i == 0 ? 0.27 : 0.73, y = i == 0 ? 0.38 : 0.64;
                    var lines = ArtParticle(s[i * 2], 0, x, y, size, 0.95, width, height); lines.Phase = phase;
                    var nodes = ArtParticle(s[i * 2 + 1], 1, x, y, size, 0.95, width, height); nodes.Phase = phase;
                }
                break;
            case ThemeKind.MoonFlower:
                ArtParticle(s[2], 2, 0.83, 0.16, 78 * unit, 0.91, width, height);
                var leaves = ArtParticle(s[1], 1, 0.15, 0.99, height * 0.28, 0.86, width, height); leaves.PivotY = 1;
                ArtParticle(s[0], 0, 0.18, 0.79, Math.Clamp(height * 0.16, 65, 145), 0.95, width, height);
                var points = BuiltInSpriteLibrary.GetArtSprites(ThemeKind.Constellation, _brightBackdrop);
                if (points.Count > 4) for (int i = 0; i < Math.Clamp((int)(_poeticDensity / 10), 4, 25); i++) ArtParticle(points[4], 3, Rand(0.03, 0.36), Rand(0.53, 0.93), Rand(1, 2), 0.45, width, height);
                break;
            case ThemeKind.WindChime:
                if (s.Count < 4) return;
                for (int group = 0; group < 2; group++)
                {
                    double x = group == 0 ? 0.14 : 0.84, y = group == 0 ? 0.09 : 0.13, phase = group * 1.8;
                    for (int role = 0; role < 4; role++)
                    {
                        int sprite = role == 2 ? 3 : role == 3 ? 2 : role;
                        double size = role == 0 ? 40 : role == 1 ? 60 : role == 2 ? 31 : 54;
                        var p = ArtParticle(s[sprite], role, x, y, size * unit, 0.94, width, height);
                        p.BaseSpeed = unit; p.Phase = phase;
                        if (role == 1) p.PivotY = 0.125;
                        if (role == 2) p.PivotY = 0;
                        if (role == 3) p.PivotY = 0.09;
                    }
                }
                break;
            case ThemeKind.MistyMountains:
                for (int i = 0; i < 3; i++) ArtParticle(s[i % 2], 0, 0.5, 0.74 + i * 0.085, width * (0.57 + i * 0.025), 0.73 + i * 0.07, width, height);
                for (int i = 0; i < 2; i++) ArtParticle(s[2], 1, 0.5, 0.72 + i * 0.15, width * 0.66, 0.68, width, height);
                if (s.Count > 3) for (int i = 0; i < Math.Clamp((int)(_poeticDensity * 0.28), 8, 80); i++) ArtParticle(s[3], 2, Rand(0, 1), Rand(0, 1), Rand(15, 26), 0.34, width, height);
                break;
            case ThemeKind.SeaMoon:
                ArtParticle(s[0], 0, 0.76, 0.18, 82 * unit, 0.95, width, height);
                ArtParticle(s[1], 1, 0.76, 0.80, height * 0.36, 0.73, width, height);
                for (int i = 0; i < 3; i++) ArtParticle(s[2], 2, 0.50, 0.88 + i * 0.045, width * (0.58 + i * 0.04), 0.68, width, height);
                break;
            case ThemeKind.TeaSmoke:
                var cup = ArtParticle(s[0], 0, 0.14, 0.965, Math.Clamp(height * 0.14, 65, 145), 0.95, width, height); cup.PivotY = 0.80;
                for (int i = 0; i < Math.Clamp((int)(_poeticDensity / 20), 3, 14); i++)
                {
                    var p = ArtParticle(s[1 + i % 2], 1, 0.14, 0.965, 65 * unit, 0.29, width, height);
                    p.Phase = i * 2.6; p.PivotY = 1;
                }
                break;
            case ThemeKind.RoseStardust:
                for (int role = 0; role < 2; role++)
                {
                    int count = role == 0 ? Math.Clamp((int)(_poeticDensity * 0.18), 6, 55) : Math.Clamp((int)(_poeticDensity * 0.55), 15, 160);
                    for (int i = 0; i < count; i++)
                    {
                        var p = ArtParticle(s[role == 0 ? i % 2 : 2], role, Rand(0, Math.PI * 2), Rand(0.12, 0.49), role == 0 ? Rand(10, 19) : Rand(1.8, 3.6), role == 0 ? 0.91 : Rand(0.55, 0.95), width, height);
                        p.PhaseSpeed = Rand(0.035, 0.075);
                    }
                }
                break;
            case ThemeKind.GlassMarbles:
                for (int i = 0; i < Math.Clamp((int)(_poeticDensity * 0.12), 4, 36); i++)
                {
                    var p = ArtParticle(s[i % s.Count], 0, Rand(0, 1), Rand(0.28, 0.88), Rand(15, 29), 0.94, width, height);
                    p.VX = Rand(8, 17) * (i % 2 == 0 ? 1 : -1);
                }
                break;
            case ThemeKind.PaperPlanes:
                if (s.Count < 4) return;
                for (int i = 0; i < Math.Clamp((int)(_poeticDensity / 22), 2, 12); i++)
                {
                    double phase = Rand(0, Math.PI * 2), frequency = Rand(0.045, 0.075), size = Rand(43, 66) * unit;
                    var trail = ArtParticle(s[3], 1, 0.5, 0.5, size * 1.3, 0.67, width, height);
                    trail.Phase = phase; trail.PhaseSpeed = frequency; trail.BaseSpeed = size; trail.PivotX = 1;
                    var plane = ArtParticle(s[i % 3], 0, 0.5, 0.5, size, 0.96, width, height); plane.Phase = phase; plane.PhaseSpeed = frequency;
                }
                break;
        }
    }

    private static double PoeticEase(double x)
    {
        x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x);
    }

    private void UpdatePoeticScene(double dt, AppSettings settings, double width, double height)
    {
        if (_poeticDensity != TargetCount(settings)) FillPoeticScene(settings, width, height);
        if (_poeticDensity <= 0) return;
        double step = dt * Math.Clamp(settings.Speed, 0.05, 5); _poeticTime += step;
        double t = _poeticTime, visibility = Math.Clamp(_poeticDensity / 140, 0.12, 1);
        foreach (Particle p in _particles)
        {
            double wave = Math.Sin(t * 0.35 + p.Phase);
            switch (_themeKind)
            {
                case ThemeKind.Koi:
                    if (p.SceneRole < 2)
                    {
                        double u = t * p.PhaseSpeed + p.Phase;
                        double x = width * (0.5 + 0.40 * Math.Sin(u)), y = height * (p.WobbleAmp + 0.20 * Math.Cos(u));
                        double angle = Math.Atan2(-height * 0.20 * Math.Sin(u), width * 0.40 * Math.Cos(u));
                        p.X = x; p.Y = y; p.Rotation = angle;
                        if (p.SceneRole == 1) { p.X -= Math.Cos(angle) * p.BaseSpeed * 0.67; p.Y -= Math.Sin(angle) * p.BaseSpeed * 0.67; p.Rotation += Math.Sin(t * 2.7 + p.Phase) * 0.25; }
                    }
                    else
                    {
                        double age = ArtWrap((t + p.Phase) / 6);
                        p.Size = 12 + p.BaseSpeed * age; p.Alpha = p.BaseAlpha * Math.Sin(Math.PI * age) * (1 - age);
                    }
                    break;
                case ThemeKind.Constellation:
                    if (p.SceneRole == 2) p.Alpha = p.BaseAlpha * (0.25 + 0.75 * Math.Pow(0.5 + 0.5 * wave, 2));
                    else
                    {
                        double age = ArtWrap((t + p.Phase) / 22) * 22;
                        if (p.SceneRole == 0) p.Alpha = p.BaseAlpha * PoeticEase((age - 4) / 4) * (1 - PoeticEase((age - 17) / 3)) * visibility;
                        else p.Alpha = p.BaseAlpha * (0.14 + 0.86 * PoeticEase(age / 3) * (1 - PoeticEase((age - 18) / 4)));
                    }
                    break;
                case ThemeKind.MoonFlower:
                    if (p.SceneRole == 0) { p.Size = p.BaseSpeed * (0.24 + 0.76 * PoeticEase(t / 22)); p.Alpha = p.BaseAlpha * PoeticEase(t / 5) * visibility; }
                    else if (p.SceneRole == 1) { p.Rotation = Math.Sin(t * 0.13) * 0.012; p.Alpha = p.BaseAlpha * visibility; }
                    else if (p.SceneRole == 3) { p.Y = height * p.WobbleAmp + Math.Sin(t * 0.1 + p.Phase) * 7; p.Alpha = p.BaseAlpha * (0.3 + 0.7 * (0.5 + 0.5 * wave)); }
                    break;
                case ThemeKind.WindChime:
                    double unit = p.BaseSpeed, angle1 = Math.Sin(t * 0.55 + p.Phase) * 0.12, angle2 = angle1 * 0.75 + Math.Sin(t * 0.86 + p.Phase + 0.5) * 0.085;
                    double rootX = width * p.BaseRotation, rootY = height * p.WobbleAmp;
                    p.X = rootX; p.Y = rootY;
                    if (p.SceneRole == 1) p.Rotation = angle1;
                    if (p.SceneRole == 2 || p.SceneRole == 3)
                    {
                        p.X -= Math.Sin(angle1) * 78 * unit; p.Y += Math.Cos(angle1) * 78 * unit; p.Rotation = angle2;
                        if (p.SceneRole == 3) { p.X -= Math.Sin(angle2) * 62 * unit; p.Y += Math.Cos(angle2) * 62 * unit; }
                    }
                    p.Alpha = p.BaseAlpha * visibility;
                    break;
                case ThemeKind.MistyMountains:
                    if (p.SceneRole == 0) { p.X = p.BaseRotation * width + Math.Sin(t * 0.045 + p.Phase) * width * 0.008; p.Alpha = p.BaseAlpha * visibility; }
                    else if (p.SceneRole == 1) { p.X = p.BaseRotation * width + Math.Sin(t * 0.065 + p.Phase) * width * 0.03; p.Y = p.WobbleAmp * height + Math.Sin(t * 0.10 + p.Phase) * 3; p.Alpha = p.BaseAlpha * visibility; }
                    else { p.X = ArtWrap(p.BaseRotation + t * 0.004) * width; p.Y = ArtWrap(p.WobbleAmp + t * 0.15) * height; p.Rotation = -0.04; }
                    break;
                case ThemeKind.SeaMoon:
                    if (p.SceneRole == 1) { p.X = width * p.BaseRotation + Math.Sin(t * 0.42) * 3; p.Alpha = p.BaseAlpha * (0.72 + 0.28 * wave) * visibility; }
                    else if (p.SceneRole == 2) { p.X = width * p.BaseRotation + Math.Sin(t * 0.13 + p.Phase) * width * 0.012; p.Y = height * p.WobbleAmp + wave * 1.5; p.Alpha = p.BaseAlpha * (0.82 + 0.18 * wave) * visibility; }
                    break;
                case ThemeKind.TeaSmoke:
                    if (p.SceneRole == 1)
                    {
                        double age = ArtWrap((t + p.Phase) / 19);
                        double cupSize = Math.Clamp(height * 0.14, 65, 145);
                        p.X = width * p.BaseRotation + Math.Sin(age * 6 + p.Phase) * (5 + age * 12) + age * 8;
                        p.Y = height * p.WobbleAmp - cupSize * 0.42 - age * height * 0.27;
                        p.Size = p.BaseSpeed * (0.48 + 1.20 * age);
                        p.Rotation = Math.Sin(age * 2 + p.Phase) * 0.08;
                        p.Alpha = p.BaseAlpha * Math.Pow(Math.Sin(Math.PI * age), 0.85) * visibility;
                    }
                    break;
                case ThemeKind.RoseStardust:
                    double a = p.BaseRotation + t * p.PhaseSpeed, r = p.WobbleAmp * (0.94 + 0.06 * Math.Sin(t * 0.1 + p.Phase));
                    p.X = width * (0.5 + r * Math.Cos(a)); p.Y = height * (0.5 + r * 0.76 * Math.Sin(a));
                    p.Rotation = a + Math.Sin(t * 0.25 + p.Phase) * 0.5;
                    p.Alpha = p.BaseAlpha * (p.SceneRole == 0 ? 1 : 0.25 + 0.75 * Math.Pow(0.5 + 0.5 * wave, 2));
                    break;
                case ThemeKind.GlassMarbles:
                    p.X += p.VX * step;
                    if (p.X > width + p.Size * 1.4) p.X = -p.Size * 1.4;
                    else if (p.X < -p.Size * 1.4) p.X = width + p.Size * 1.4;
                    p.Y = height * p.WobbleAmp + Math.Sin(p.X / width * 5 + p.Phase) * height * 0.026;
                    p.Rotation += p.VX / p.BaseSpeed * step * 0.30;
                    break;
                case ThemeKind.PaperPlanes:
                    double uPlane = t * p.PhaseSpeed + p.Phase;
                    double px = width * (0.5 + 0.57 * Math.Sin(uPlane)), py = height * (0.5 + 0.34 * Math.Sin(uPlane * 0.78 + p.Phase * 0.23));
                    double heading = Math.Atan2(height * 0.34 * 0.78 * Math.Cos(uPlane * 0.78 + p.Phase * 0.23), width * 0.57 * Math.Cos(uPlane));
                    p.X = px; p.Y = py; p.Rotation = heading + 0.30;
                    if (p.SceneRole == 1) { p.X -= Math.Cos(heading) * p.BaseSpeed * 0.55; p.Y -= Math.Sin(heading) * p.BaseSpeed * 0.55; p.Rotation = heading; }
                    break;
            }
        }
    }
}
