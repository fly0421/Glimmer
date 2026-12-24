using System;
using System.Collections.Generic;
using Glimmer.Models;

namespace Glimmer.Engine;

public sealed partial class ParticleEngine
{
    private double _artDensity = -1;
    private double _artTime;

    private bool UsesArtScene(AppSettings settings) =>
        (!settings.UseCustomParticles || _sprites.Count == 0) &&
        (_themeKind is ThemeKind.BlueTears or ThemeKind.Underwater or ThemeKind.GoldSand or
         ThemeKind.GlassLight or ThemeKind.DewWeb or ThemeKind.BambooShadow or ThemeKind.Lanterns or ThemeKind.Bloom);

    private Particle ArtParticle(SpriteData sprite, int role, double nx, double ny, double size, double alpha,
        double width, double height)
    {
        var p = new Particle
        {
            Sprite = sprite, Shape = ShapeKind.SpriteSoft, SceneRole = role,
            X = nx * width, Y = ny * height, BaseRotation = nx, WobbleAmp = ny,
            Size = size, BaseSpeed = size, BaseAlpha = alpha, Alpha = alpha,
            Phase = Rand(0, Math.PI * 2), PhaseSpeed = Rand(0.2, 0.6), Color = 0xFFFFFFFF,
        };
        _particles.Add(p);
        return p;
    }

    private void FillArtScene(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        _artDensity = TargetCount(settings);
        if (_artDensity <= 0) return;
        IReadOnlyList<SpriteData> s = BuiltInSpriteLibrary.GetArtSprites(_themeKind, _brightBackdrop);
        if (s.Count < 3) return;
        switch (_themeKind)
        {
            case ThemeKind.BlueTears:
                for (int i = 0; i < 3; i++) ArtParticle(s[i % 2], 0, 0.5, 0.93 + i * 0.028, width * (0.56 + i * 0.035), 0.68 - i * 0.10, width, height);
                for (int i = 0; i < Math.Clamp((int)(_artDensity * 0.55), 8, 140); i++)
                    ArtParticle(s[2], 1, Rand(0.015, 0.985), Rand(0.86, 0.995), Rand(1, 3), Rand(0.4, 0.95), width, height);
                break;
            case ThemeKind.Underwater:
                for (int i = 0; i < 4; i++) ArtParticle(s[i % 2], 0, 0.23 + (i % 2) * 0.54, 0.22 + (i / 2) * 0.56, Math.Min(width, height) * 0.58, 0.48, width, height);
                for (int i = 0; i < 2; i++)
                {
                    var p = ArtParticle(s[2], 1, i == 0 ? 0.16 : 0.82, -0.02, height * 0.62, 0.6, width, height);
                    p.PivotY = 0;
                }
                var motes = BuiltInSpriteLibrary.GetArtSprites(ThemeKind.BlueTears, _brightBackdrop);
                if (motes.Count >= 3) for (int i = 0; i < Math.Clamp((int)(_artDensity * 0.45), 8, 120); i++)
                    ArtParticle(motes[2], 2, Rand(0, 1), Rand(0, 1), Rand(0.8, 2), Rand(0.25, 0.6), width, height);
                break;
            case ThemeKind.GoldSand:
                for (int i = 0; i < Math.Clamp((int)(_artDensity * 4.0), 20, 600); i++)
                {
                    var p = ArtParticle(s[i % 3], i % 3, Rand(0, 1), Rand(-0.023, 0.023), Rand(1.1, i % 24 == 0 ? 3.8 : 2.6), Rand(0.58, 0.98), width, height);
                    p.VX = Rand(10, 32);
                }
                break;
            case ThemeKind.GlassLight:
                for (int i = 0; i < 3; i++)
                {
                    var p = ArtParticle(s[i], 0, 0.17 + i * 0.33, 0.40 + (i % 2) * 0.23, Math.Min(width * 0.36, height * 0.76), 0.70, width, height);
                    p.RotationSpeed = -0.23 + i * 0.15;
                }
                break;
            case ThemeKind.DewWeb:
                double extent = Math.Min(width * 0.42, height * 0.53);
                for (int side = 0; side < 2; side++)
                {
                    var web = ArtParticle(s[0], 0, side, 0, extent * 0.5, 0.86, width, height);
                    web.PivotX = web.PivotY = 0; web.Rotation = side == 0 ? 0 : Math.PI / 2;
                    for (int i = 0; i < Math.Clamp((int)(_artDensity / 7), 4, 35); i++)
                    {
                        int ray = _rng.Next(1, 8), ring = _rng.Next(2, 9);
                        double a = 0.04 + ray * 1.49 / 8, r = ring * 71 / 640.0 * extent;
                        double x = Math.Cos(a) * r, y = Math.Sin(a) * r;
                        ArtParticle(s[1], 1, (side == 0 ? x : width - y) / width, (side == 0 ? y : x) / height, Rand(3, 6.5), 0.86, width, height);
                    }
                }
                break;
            case ThemeKind.BambooShadow:
                for (int side = 0; side < 2; side++)
                {
                    var p = ArtParticle(s[side], 0, side == 0 ? -0.015 : 1.015, 1.02, height * 0.59, 0.76, width, height);
                    p.PivotX = side == 0 ? 0.26 : 0.74; p.PivotY = 1;
                }
                for (int i = 0; i < Math.Clamp((int)(_artDensity * 0.04), 1, 12); i++)
                {
                    var p = ArtParticle(s[2], 1, Rand(0, 1), Rand(0, 1), Rand(13, 23), 0.66, width, height);
                    p.VY = Rand(3, 7);
                }
                break;
            case ThemeKind.Lanterns:
                for (int i = 0; i < Math.Clamp((int)(_artDensity * 0.085), 2, 28); i++)
                {
                    var p = ArtParticle(s[i % 3], 0, Rand(0.04, 0.96), Rand(-0.1, 1.1), Rand(55, 100), Rand(0.7, 0.95), width, height);
                    p.VY = -Rand(6, 16);
                }
                break;
            case ThemeKind.Bloom:
                for (int i = 0; i < Math.Clamp((int)(_artDensity * 0.085), 3, 25); i++)
                    NewArtFlower(s, width, height, initial: true);
                break;
        }
    }

    private static double ArtWrap(double x) => x - Math.Floor(x);

    private void UpdateArtScene(double dt, AppSettings settings, double width, double height)
    {
        if (_artDensity != TargetCount(settings)) FillArtScene(settings, width, height);
        if (_artDensity <= 0) return;
        double step = dt * Math.Clamp(settings.Speed, 0.05, 5);
        _artTime += step;
        double t = _artTime;
        double visibility = Math.Clamp(_artDensity / 140, 0.1, 1.0);
        if (_themeKind == ThemeKind.Bloom) { UpdateArtFlowers(step, width, height); return; }
        foreach (Particle p in _particles)
        {
            double wave = Math.Sin(t * p.PhaseSpeed + p.Phase);
            switch (_themeKind)
            {
                case ThemeKind.BlueTears:
                    p.X = width * p.BaseRotation + Math.Sin(t * 0.12 + p.Phase) * (p.SceneRole == 0 ? width * 0.012 : 3);
                    p.Y = height * p.WobbleAmp + wave * (p.SceneRole == 0 ? 3 : 1.6);
                    p.Alpha = p.BaseAlpha * (p.SceneRole == 0 ? 0.8 + 0.2 * wave : 0.18 + 0.82 * Math.Pow(0.5 + 0.5 * wave, 2)) * visibility;
                    break;
                case ThemeKind.Underwater:
                    if (p.SceneRole == 0)
                    {
                        p.X = width * p.BaseRotation + Math.Sin(t * 0.10 + p.Phase) * 14;
                        p.Y = height * p.WobbleAmp + Math.Cos(t * 0.09 + p.Phase) * 11;
                        p.Rotation = Math.Sin(t * 0.045 + p.Phase) * 0.08;
                        p.Alpha = p.BaseAlpha * (0.82 + 0.18 * wave) * visibility;
                    }
                    else if (p.SceneRole == 1) { p.Rotation = Math.Sin(t * 0.08 + p.Phase) * 0.12; p.Alpha = p.BaseAlpha * visibility; }
                    else
                    {
                        p.Y = ArtWrap(p.WobbleAmp - t * (0.0015 + p.PhaseSpeed * 0.003)) * height;
                        p.X = p.BaseRotation * width + Math.Sin(t * 0.12 + p.Phase) * 7;
                        p.Alpha = p.BaseAlpha * (0.7 + 0.3 * wave);
                    }
                    break;
                case ThemeKind.GoldSand:
                    p.X += p.VX * step; if (p.X > width + 8) p.X = -8;
                    double u = p.X / width;
                    p.Y = height * (0.23 + p.SceneRole * 0.24 + 0.075 * Math.Sin(u * 5.5 + t * 0.16 + p.SceneRole * 1.8) + p.WobbleAmp);
                    p.Alpha = p.BaseAlpha * (0.48 + 0.52 * Math.Pow(0.5 + 0.5 * wave, 2));
                    break;
                case ThemeKind.GlassLight:
                    p.X = width * p.BaseRotation + Math.Sin(t * 0.055 + p.Phase) * width * 0.018;
                    p.Y = height * p.WobbleAmp + Math.Cos(t * 0.045 + p.Phase) * height * 0.012;
                    p.Rotation = p.RotationSpeed + Math.Sin(t * 0.035 + p.Phase) * 0.035;
                    p.Alpha = p.BaseAlpha * (0.88 + 0.12 * wave) * visibility;
                    break;
                case ThemeKind.DewWeb:
                    p.Alpha = p.BaseAlpha * visibility;
                    if (p.SceneRole == 1) p.Alpha *= 0.83 + 0.17 * wave;
                    break;
                case ThemeKind.BambooShadow:
                    if (p.SceneRole == 0) { p.Rotation = Math.Sin(t * 0.22 + p.Phase) * 0.018; p.Alpha = p.BaseAlpha * visibility; }
                    else
                    {
                        p.Y += p.VY * step; if (p.Y > height + 30) p.Y = -30;
                        p.X = p.BaseRotation * width + Math.Sin(t * 0.18 + p.Phase) * 18;
                        p.Rotation = -0.45 + Math.Sin(t * 0.24 + p.Phase) * 0.6;
                    }
                    break;
                case ThemeKind.Lanterns:
                    p.Y += p.VY * step;
                    if (p.Y < -p.Size * 1.3) { p.Y = height + p.Size * 1.3; p.BaseRotation = Rand(0.04, 0.96); }
                    p.X = p.BaseRotation * width + Math.Sin(t * 0.16 + p.Phase) * 11;
                    p.Rotation = Math.Sin(t * 0.2 + p.Phase) * 0.045;
                    p.Alpha = p.BaseAlpha * (0.93 + 0.07 * Math.Sin(t * 1.1 + p.Phase));
                    break;
            }
        }
    }

    private void NewArtFlower(IReadOnlyList<SpriteData> sprites, double width, double height, bool initial)
    {
        int variant = _rng.Next(2);
        var p = ArtParticle(sprites[variant], 0, Rand(0.07, 0.93), Rand(0.12, 0.92), Rand(25, 48), 0.94, width, height);
        p.VX = variant; p.Life = initial ? Rand(0, 14) : 0; p.MaxLife = 14;
    }

    private void UpdateArtFlowers(double step, double width, double height)
    {
        IReadOnlyList<SpriteData> sprites = BuiltInSpriteLibrary.GetArtSprites(ThemeKind.Bloom, _brightBackdrop);
        if (sprites.Count < 4) return;
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            if (p.SceneRole == 1)
            {
                p.Life -= step;
                if (p.Life <= 0) { _particles.RemoveAt(i); continue; }
                p.X += (p.VX + Math.Sin(_artTime * 0.6 + p.Phase) * 3) * step;
                p.Y += p.VY * step;
                p.Rotation += p.RotationSpeed * step;
                p.Alpha = p.BaseAlpha * Math.Min(1, p.Life / 2.5);
                continue;
            }
            p.Life += step;
            if (p.Life > 14)
            {
                p.Life = 0; p.TravelDistance = 0; p.BaseRotation = Rand(0.07, 0.93); p.WobbleAmp = Rand(0.12, 0.92);
                p.VX = _rng.Next(2); p.Sprite = sprites[(int)p.VX];
            }
            double progress = Math.Clamp(p.Life / 4, 0, 1);
            progress = progress * progress * (3 - 2 * progress);
            p.Size = p.BaseSpeed * (0.08 + 0.92 * progress);
            p.X = p.BaseRotation * width; p.Y = p.WobbleAmp * height;
            p.Rotation = Math.Sin(_artTime * 0.08 + p.Phase) * 0.04;
            p.Alpha = p.BaseAlpha * Math.Min(1, p.Life * 0.7) * Math.Clamp((9.8 - p.Life) / 1.8, 0, 1);
            if (p.Life >= 8 && p.TravelDistance == 0)
            {
                p.TravelDistance = 1;
                for (int k = 0; k < 6 && _particles.Count < 200; k++)
                {
                    double a = k * Math.PI / 3;
                    double life = Rand(6, 10);
                    _particles.Add(new Particle
                    {
                        X = p.X + Math.Cos(a) * p.Size * 0.5, Y = p.Y + Math.Sin(a) * p.Size * 0.5,
                        Size = Rand(10, 17), Shape = ShapeKind.SpriteSoft, Sprite = sprites[2 + (int)p.VX], SceneRole = 1,
                        VX = Rand(-7, 7), VY = Rand(6, 14), Rotation = a, RotationSpeed = Rand(-0.28, 0.28),
                        Phase = Rand(0, Math.PI * 2), BaseAlpha = 0.82, Alpha = 0.82, Life = life, MaxLife = life,
                    });
                }
            }
        }
    }
}
