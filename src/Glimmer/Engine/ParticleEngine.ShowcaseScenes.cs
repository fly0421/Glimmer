using System;
using System.Collections.Generic;
using Glimmer.Models;

namespace Glimmer.Engine;

public sealed partial class ParticleEngine
{
    private double _showcaseDensity = -1, _showcaseTime;
    private bool UsesShowcaseScene(AppSettings settings) =>
        (!settings.UseCustomParticles || _sprites.Count == 0) &&
        (_themeKind is ThemeKind.RingPlanets or ThemeKind.EclipseRing or ThemeKind.CoralGarden or
        ThemeKind.LavenderField or ThemeKind.SnowLamp or ThemeKind.Clockwork or ThemeKind.Hourglass or
        ThemeKind.FoldingFan or ThemeKind.VinylRecord or ThemeKind.PolarIce);

    private void FillShowcaseScene(AppSettings settings, double width, double height)
    {
        _particles.Clear(); _showcaseDensity = TargetCount(settings);
        if (_showcaseDensity <= 0) return;
        IReadOnlyList<SpriteData> s = BuiltInSpriteLibrary.GetArtSprites(_themeKind, _brightBackdrop);
        if (s.Count < 3) return;
        double unit = Math.Clamp(height / 800, 0.65, 1.4);
        switch (_themeKind)
        {
            case ThemeKind.RingPlanets:
                if (s.Count < 4) return;
                AddShowcaseStars(width, height);
                for (int group = 0; group < 2; group++)
                {
                    double size = (group == 0 ? 95 : 61) * unit, x = group == 0 ? 0.28 : 0.76, y = group == 0 ? 0.39 : 0.68;
                    for (int role = 0; role < 3; role++)
                    {
                        int sprite = role == 0 ? 1 : role == 2 ? 2 : group == 0 ? 0 : 3;
                        var p = ArtParticle(s[sprite], role, x, y, role == 1 ? size : size * 1.75, 0.96, width, height);
                        p.Phase = group * 1.8; p.RotationSpeed = group == 0 ? -0.24 : 0.30;
                    }
                }
                break;
            case ThemeKind.EclipseRing:
                AddShowcaseStars(width, height);
                double eclipseSize = Math.Clamp(height * 0.24, 100, 230);
                ArtParticle(s[0], 0, 0.67, 0.36, eclipseSize, 0.98, width, height);
                ArtParticle(s[1], 1, 0.67, 0.36, eclipseSize, 1, width, height);
                ArtParticle(s[2], 2, 0.67, 0.36, 18 * unit, 0.95, width, height);
                break;
            case ThemeKind.CoralGarden:
                int corals = Math.Clamp((int)(_showcaseDensity / 22), 3, 12);
                for (int i = 0; i < corals; i++)
                {
                    var p = ArtParticle(s[i % 3], 0, (i + 0.5) / corals, 1.015, Rand(82, 124) * unit, 0.91, width, height); p.PivotY = 0.963;
                }
                var motes = BuiltInSpriteLibrary.GetArtSprites(ThemeKind.BlueTears, _brightBackdrop);
                if (motes.Count > 2) for (int i = 0; i < Math.Clamp((int)(_showcaseDensity * 0.22), 10, 65); i++) ArtParticle(motes[2], 1, Rand(0, 1), Rand(0.4, 1), Rand(1, 2.4), 0.52, width, height);
                break;
            case ThemeKind.LavenderField:
                int stems = Math.Clamp((int)(_showcaseDensity * 0.32), 16, 90);
                for (int i = 0; i < stems; i++)
                {
                    var p = ArtParticle(s[i % 2], 0, (i + 0.5) / stems, 1.02 + (i % 3) * 0.023, Rand(78, 115) * unit, 0.93, width, height); p.PivotY = 0.975;
                }
                for (int i = 0; i < 7; i++) ArtParticle(s[2], 1, Rand(0.03, 0.97), Rand(0.63, 0.92), Rand(4, 7), 0.53, width, height);
                break;
            case ThemeKind.SnowLamp:
                if (s.Count < 4) return;
                double lampSize = Math.Clamp(height * 0.38, 150, 440);
                var cone = ArtParticle(s[1], 1, 0.86, 1.015, lampSize, 0.90, width, height); cone.PivotY = 1;
                var lamp = ArtParticle(s[0], 0, 0.86, 1.015, lampSize, 0.98, width, height); lamp.PivotY = 1;
                for (int i = 0; i < Math.Clamp((int)(_showcaseDensity * 0.60), 20, 150); i++)
                {
                    var p = ArtParticle(s[2], 2, Rand(0, 1), Rand(0, 1), Rand(1.2, 3.5), Rand(0.58, 0.96), width, height); p.VY = Rand(24, 55);
                }
                break;
            case ThemeKind.Clockwork:
                for (int group = 0; group < 2; group++)
                {
                    double size = (group == 0 ? 125 : 90) * unit, x = width * (group == 0 ? 0.14 : 0.86), y = height * (group == 0 ? 0.83 : 0.20);
                    for (int role = 0; role < 3; role++)
                    {
                        int teeth = role == 0 ? 24 : role == 1 ? 16 : 12;
                        double r = size * teeth / 24, angle = role == 1 ? (group == 0 ? -0.2 : 2.9) : (group == 0 ? -1.60 : 1.50);
                        double distance = (size + r) * 212 / 256;
                        var p = ArtParticle(s[role], role, (x + (role == 0 ? 0 : Math.Cos(angle) * distance)) / width, (y + (role == 0 ? 0 : Math.Sin(angle) * distance)) / height, r, 0.91, width, height);
                        p.BaseSpeed = teeth; p.Phase = angle; p.TravelDistance = group * 0.9;
                    }
                }
                break;
            case ThemeKind.Hourglass:
                if (s.Count < 27) return;
                double hourSize = Math.Clamp(height * 0.36, 150, 340);
                for (int role = 1; role <= 4; role++) ArtParticle(s[role < 3 ? 1 : 13], role, 0.79, 0.56, hourSize, 0.95, width, height);
                var stream = ArtParticle(s[25], 5, 0.79, 0.56, 20, 0.8, width, height); stream.BaseSpeed = hourSize; stream.PivotY = 0;
                for (int i = 0; i < 12; i++)
                {
                    var p = ArtParticle(s[26], 6, 0.79, 0.56, Rand(1.4, 2.3), 0.94, width, height); p.BaseSpeed = hourSize; p.Phase = i / 12.0;
                }
                ArtParticle(s[0], 0, 0.79, 0.56, hourSize, 0.98, width, height);
                break;
            case ThemeKind.FoldingFan:
                for (int group = 0; group < 2; group++) for (int i = 0; i < 14; i++)
                {
                    var p = ArtParticle(s[(i + group) % 3], 0, group == 0 ? 0.19 : 0.81, group == 0 ? 0.94 : 1.0, Math.Clamp(height * (group == 0 ? 0.24 : 0.20), 95, 230), 0.98, width, height);
                    p.PivotY = 490.0 / 512; p.RotationSpeed = i / 13.0 - 0.5; p.Phase = group * 2.4; p.TravelDistance = group == 0 ? -0.26 : 0.30;
                }
                break;
            case ThemeKind.VinylRecord:
                double vinylSize = 172 * unit;
                ArtParticle(s[2], 0, 0.23, 0.77, vinylSize * 1.08, 0.75, width, height);
                ArtParticle(s[0], 1, 0.23, 0.77, vinylSize, 0.99, width, height);
                var arm = ArtParticle(s[1], 2, 0.23, 0.77, vinylSize, 0.99, width, height); arm.PivotX = 477.0 / 512; arm.PivotY = 57.0 / 512;
                break;
            case ThemeKind.PolarIce:
                var ripples = BuiltInSpriteLibrary.GetWaterRipples(_brightBackdrop);
                if (ripples.Count > 0) for (int i = 0; i < 4; i++) ArtParticle(ripples[i % ripples.Count], 1, Rand(0.1, 0.9), Rand(0.76, 0.98), Rand(45, 90), 0.40, width, height);
                for (int i = 0; i < Math.Clamp((int)(_showcaseDensity / 16), 4, 18); i++)
                {
                    var p = ArtParticle(s[i % 3], 0, Rand(0, 1), 0.75 + (i % 3) * 0.08, Rand(40, 89) * unit, 0.92, width, height);
                    p.VX = Rand(2, 6) * (i % 2 == 0 ? 1 : -1); p.RotationSpeed = Rand(-0.15, 0.15);
                }
                break;
        }
    }

    private void AddShowcaseStars(double width, double height)
    {
        var stars = BuiltInSpriteLibrary.GetArtSprites(ThemeKind.Constellation, _brightBackdrop);
        if (stars.Count < 5) return;
        for (int i = 0; i < Math.Clamp((int)(_showcaseDensity * 0.30), 12, 90); i++) ArtParticle(stars[4], 9, Rand(0, 1), Rand(0, 1), Rand(0.8, 1.8), Rand(0.25, 0.65), width, height);
    }

    private void UpdateShowcaseScene(double dt, AppSettings settings, double width, double height)
    {
        if (_showcaseDensity != TargetCount(settings)) FillShowcaseScene(settings, width, height);
        if (_showcaseDensity <= 0) return;
        double step = dt * Math.Clamp(settings.Speed, 0.05, 5); _showcaseTime += step;
        double t = _showcaseTime, visibility = Math.Clamp(_showcaseDensity / 140, 0.12, 1);
        var s = BuiltInSpriteLibrary.GetArtSprites(_themeKind, _brightBackdrop);
        foreach (Particle p in _particles)
        {
            double wave = Math.Sin(t * 0.35 + p.Phase);
            if (p.SceneRole == 9) { p.Alpha = p.BaseAlpha * (0.25 + 0.75 * Math.Pow(0.5 + 0.5 * wave, 2)); continue; }
            switch (_themeKind)
            {
                case ThemeKind.RingPlanets:
                    p.Y = height * p.WobbleAmp + Math.Sin(t * 0.08 + p.Phase) * 2;
                    p.Rotation = p.RotationSpeed + (p.SceneRole == 1 ? t * 0.035 : Math.Sin(t * 0.055 + p.Phase) * 0.015);
                    p.Alpha = p.BaseAlpha * visibility;
                    break;
                case ThemeKind.EclipseRing:
                    double offset = Math.Sin(t * 0.095 + 0.6) * 1.05;
                    if (p.SceneRole == 1) { p.X = width * p.BaseRotation + offset * p.BaseSpeed; p.Alpha = PoeticEase((1.14 - Math.Abs(offset)) / 0.26); }
                    if (p.SceneRole == 2) { p.X = width * p.BaseRotation + 0.29 * s[0].Width / 512 * Math.Clamp(height * 0.24, 100, 230); p.Y = height * p.WobbleAmp - 0.25 * Math.Clamp(height * 0.24, 100, 230); p.Alpha = Math.Exp(-offset * offset / 0.006) * 0.9; }
                    break;
                case ThemeKind.CoralGarden:
                    if (p.SceneRole == 0) { p.Rotation = Math.Sin(t * 0.40 + p.Phase) * 0.035; p.Alpha = p.BaseAlpha * visibility; }
                    else { p.Y = ArtWrap(p.WobbleAmp - t * (0.002 + p.PhaseSpeed * 0.0015)) * height; p.X = p.BaseRotation * width + Math.Sin(t * 0.2 + p.Phase) * 5; p.Alpha = p.BaseAlpha * (0.45 + 0.55 * (0.5 + 0.5 * wave)); }
                    break;
                case ThemeKind.LavenderField:
                    if (p.SceneRole == 0) p.Rotation = Math.Sin(t * 0.55 - p.BaseRotation * 5 + p.Phase * 0.2) * 0.10;
                    else { p.X = p.BaseRotation * width + Math.Sin(t * 0.20 + p.Phase) * 12; p.Y = p.WobbleAmp * height + Math.Sin(t * 0.12 + p.Phase) * 8; p.Rotation = t * 0.10 + p.Phase; }
                    p.Alpha = p.BaseAlpha * visibility;
                    break;
                case ThemeKind.SnowLamp:
                    if (p.SceneRole == 2)
                    {
                        p.Y += p.VY * step; if (p.Y > height + 8) p.Y = -8;
                        p.X = width * p.BaseRotation + Math.Sin(t * 0.4 + p.Phase) * 9;
                        double lampSize = Math.Clamp(height * 0.38, 150, 440), headY = height * 1.015 - lampSize * 2 * (1 - 185.0 / 768), headX = width * 0.86 + lampSize * 2 * 25 / 768;
                        double dy = p.Y - headY, half = dy * 0.37 + 8, distance = Math.Abs(p.X - headX);
                        bool lit = dy > 0 && distance < half;
                        p.Sprite = s[lit ? 3 : 2]; p.Alpha = p.BaseAlpha * (lit ? 1 : 0.35);
                    }
                    break;
                case ThemeKind.Clockwork:
                    double drive = t * 0.10 + p.TravelDistance;
                    p.Rotation = p.SceneRole == 0 ? drive : p.Phase * (1 + 24 / p.BaseSpeed) + Math.PI - Math.PI / p.BaseSpeed - drive * 24 / p.BaseSpeed;
                    p.Alpha = p.BaseAlpha * visibility;
                    break;
                case ThemeKind.Hourglass:
                    double age = t % 44, progress = Math.Min(1, age / 40), flip = Math.PI * PoeticEase((age - 40) / 4);
                    double rootSize = Math.Clamp(height * 0.36, 150, 340), length = 210 * (1 - Math.Sqrt(progress)) / 768 * rootSize * 2;
                    if (p.SceneRole == 0) p.Rotation = Math.Floor(t / 44) * Math.PI + flip;
                    else if (p.SceneRole < 5)
                    {
                        double fill = p.SceneRole < 3 ? 1 - progress : progress, level = fill * 11;
                        int low = Math.Clamp((int)Math.Floor(level), 0, 11), high = Math.Min(11, low + 1); double fraction = level - low;
                        bool upper = p.SceneRole == 1 || p.SceneRole == 3;
                        int first = p.SceneRole < 3 ? 1 : 13;
                        p.Sprite = s[first + (upper ? low : high)]; p.Alpha = p.BaseAlpha * (upper ? 1 - fraction : fraction); p.Rotation = flip; p.TravelDistance = fill;
                    }
                    else if (p.SceneRole == 5) { p.Size = Math.Max(0.5, length / 2); p.Alpha = age < 40 && length > 2 ? p.BaseAlpha : 0; }
                    else { p.X = width * p.BaseRotation + Math.Sin(p.Phase * 31 + t) * 0.6; p.Y = height * p.WobbleAmp + ArtWrap(t * 1.8 + p.Phase) * length; p.Alpha = age < 40 && length > 2 ? p.BaseAlpha : 0; }
                    break;
                case ThemeKind.FoldingFan:
                    double opening = 0.22 + 2.45 * PoeticEase(0.5 + 0.5 * Math.Sin(t * 0.17 + p.Phase));
                    p.Rotation = p.TravelDistance + p.RotationSpeed * opening; p.Alpha = p.BaseAlpha * visibility;
                    break;
                case ThemeKind.VinylRecord:
                    if (p.SceneRole == 1) p.Rotation = t * 0.23;
                    else if (p.SceneRole == 2)
                    {
                        p.X = width * p.BaseRotation + (477 - 256) / 512.0 * p.Size * 2;
                        p.Y = height * p.WobbleAmp + (57 - 256) / 512.0 * p.Size * 2;
                        p.Rotation = -0.30 * (1 - PoeticEase(t / 7));
                    }
                    break;
                case ThemeKind.PolarIce:
                    if (p.SceneRole == 0) { p.X += p.VX * step; if (p.X > width + p.Size) p.X = -p.Size; else if (p.X < -p.Size) p.X = width + p.Size; p.Y = p.WobbleAmp * height + wave * 2; p.Rotation = p.RotationSpeed + Math.Sin(t * 0.12 + p.Phase) * 0.018; }
                    else { double a = ArtWrap((t + p.Phase) / 7); p.Size = 10 + p.BaseSpeed * a; p.Alpha = p.BaseAlpha * Math.Sin(Math.PI * a) * (1 - a); }
                    break;
            }
        }
    }
}
