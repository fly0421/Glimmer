using System;
using System.Collections.Generic;
using Glimmer.Models;

namespace Glimmer.Engine;

public sealed partial class ParticleEngine
{
    private double _gardenDensity = -1;
    private double _pondRippleTimer;

    private int WindowBeadCount(AppSettings settings) => Math.Min(200, TargetCount(settings));

    private Particle NewWindowBead(double width, double height, bool initial)
    {
        IReadOnlyList<SpriteData> sprites = BuiltInSpriteLibrary.GetWaterDrops(_brightBackdrop);
        bool pinned = _rng.NextDouble() < 0.66;
        double size = pinned ? Rand(2.5, 7.0) : Rand(9, 20);
        double life = pinned ? Rand(40, 95) : Rand(85, 150);
        double x = Rand(8, Math.Max(9, width - 8));
        return new Particle
        {
            X = x, Y = initial || pinned ? Rand(0, height) : -30,
            Size = size, Shape = ShapeKind.SpriteSoft,
            Sprite = sprites.Count > 0 ? sprites[_rng.Next(sprites.Count)] : null,
            SceneRole = pinned ? 0 : 1, BaseRotation = x,
            BaseSpeed = pinned ? 0 : 6 + size * 0.8,
            Phase = Rand(0, Math.PI * 2),
            BaseAlpha = Rand(0.72, 0.96), Alpha = initial ? 0.8 : 0,
            Life = initial ? Rand(life * 0.3, life * 0.85) : life, MaxLife = life,
        };
    }

    private void FillWindowRain(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        for (int i = 0; i < WindowBeadCount(settings); i++)
            _particles.Add(NewWindowBead(width, height, initial: true));
    }

    private void UpdateWindowRain(double dt, AppSettings settings, double width, double height)
    {
        int target = WindowBeadCount(settings);
        if (target == 0) { _particles.Clear(); return; }
        int beads = 0, traces = 0;
        foreach (Particle p in _particles)
            if (p.SceneRole == 2) traces++; else beads++;
        for (int i = _particles.Count - 1; beads > target && i >= 0; i--)
            if (_particles[i].SceneRole != 2) { _particles.RemoveAt(i); beads--; }
        for (int i = 0; i < Math.Min(5, target - beads); i++)
            _particles.Add(NewWindowBead(width, height, initial: false));

        double step = dt * Math.Clamp(settings.Speed, 0.05, 5);
        IReadOnlyList<SpriteData> trailSprites = BuiltInSpriteLibrary.GetWindowTraces(_brightBackdrop);
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.Life -= step;
            if (p.SceneRole == 2)
            {
                if (p.Life <= 0) { _particles.RemoveAt(i); continue; }
                p.Alpha = p.BaseAlpha * Math.Pow(p.Life / p.MaxLife, 1.3);
                continue;
            }
            if (p.Life <= 0 || p.Y > height + 35)
            {
                _particles[i] = NewWindowBead(width, height, initial: false);
                continue;
            }
            if (p.SceneRole == 1)
            {
                // Surface tension holds a bead, then releases it into a slow glide.
                double release = Math.Clamp((Math.Sin(_time * 0.32 + p.Phase) + 0.18) / 0.88, 0, 1);
                release = release * release * (3 - 2 * release);
                double desired = p.BaseSpeed * (0.015 + 0.985 * release);
                p.VY += (desired - p.VY) * (1 - Math.Exp(-step * 2.2));
                double oldX = p.X;
                p.X = p.BaseRotation + Math.Sin(_time * 0.17 + p.Phase) * 1.2;
                p.VX = dt > 0 ? (p.X - oldX) / dt : 0;
                double travel = p.VY * step;
                p.Y += travel;
                p.TravelDistance += travel;
                if (p.TravelDistance >= 8 && traces < 160 && trailSprites.Count > 0)
                {
                    p.TravelDistance = 0;
                    double life = Rand(4, 6);
                    // Fine wet marks stay on the glass, behind the moving bead.
                    _particles.Insert(0, new Particle
                    {
                        X = p.X, Y = p.Y - 19, Size = 20,
                        Shape = ShapeKind.SpriteSoft, Sprite = trailSprites[0], SceneRole = 2,
                        BaseAlpha = 0.60, Alpha = 0.60, Life = life, MaxLife = life,
                    });
                    traces++;
                    // Insertion shifts the current bead one slot forward.
                    i++;
                }
            }
            double age = p.MaxLife - p.Life;
            p.Alpha = p.BaseAlpha * Math.Min(1, age / 1.6) * Math.Min(1, p.Life / 3);
        }
    }

    private void FillFrostWindow(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        _gardenDensity = TargetCount(settings);
        if (_gardenDensity <= 0) return;
        IReadOnlyList<SpriteData> sprites = BuiltInSpriteLibrary.GetFrostWindow(_brightBackdrop);
        if (sprites.Count == 0) return;
        for (int side = 0; side < 4; side++)
        {
            int count = side < 2 ? 5 : 3;
            for (int i = 0; i < count; i++)
            {
                double t = (i + 0.5) / count;
                double x = side < 2 ? t : side == 2 ? -0.005 : 1.005;
                double y = side < 2 ? (side == 0 ? 1.005 : -0.005) : t;
                _particles.Add(new Particle
                {
                    X = width * x, Y = height * y,
                    BaseRotation = x, WobbleAmp = y,
                    BaseSpeed = side < 2 ? Math.Clamp(height * 0.14, 65, 160) : Math.Clamp(width * 0.075, 65, 165),
                    Size = 40, PivotX = 0.5, PivotY = 1,
                    Rotation = side == 0 ? 0 : side == 1 ? Math.PI : side == 2 ? Math.PI / 2 : -Math.PI / 2,
                    Phase = Rand(0, 5), BaseAlpha = Rand(0.62, 0.92), Alpha = 0,
                    Shape = ShapeKind.SpriteSoft, Sprite = sprites[(i + side) % sprites.Count],
                });
            }
        }
    }

    private void UpdateFrostWindow(double dt, AppSettings settings, double width, double height)
    {
        if (_gardenDensity != TargetCount(settings)) FillFrostWindow(settings, width, height);
        double density = Math.Clamp(_gardenDensity / 140.0, 0, 1.3);
        foreach (Particle p in _particles)
        {
            // The root remains attached to the window frame while frost spreads inward.
            double growth = Math.Clamp((_time * Math.Clamp(settings.Speed, 0.05, 5) - p.Phase) / 30, 0, 1);
            growth = growth * growth * (3 - 2 * growth);
            p.X = width * p.BaseRotation; p.Y = height * p.WobbleAmp;
            p.Size = p.BaseSpeed * (0.32 + 0.68 * growth);
            p.Alpha = p.BaseAlpha * (0.22 + 0.78 * growth) * density;
        }
    }

    private void FillLotusPond(AppSettings settings, double width, double height)
    {
        _particles.Clear(); _pondRippleTimer = 0;
        _gardenDensity = TargetCount(settings);
        if (_gardenDensity <= 0) return;
        IReadOnlyList<SpriteData> sprites = BuiltInSpriteLibrary.GetLotusPond(_brightBackdrop);
        if (sprites.Count < 3) return;
        int leaves = Math.Clamp((int)Math.Round(6 * _gardenDensity / 140), 2, 9);
        for (int role = 0; role < 3; role++)
        {
            int count = role == 0 ? leaves : role == 1 ? Math.Max(1, leaves / 3) : leaves + 2;
            for (int i = 0; i < count; i++)
            {
                double x = role == 2 ? Rand(0.04, 0.96) : (i + 0.55) / count;
                double y = role == 2 ? Rand(0.46, 0.96) : 0.82 + (i % 3) * 0.055;
                double size = role == 0 ? Math.Clamp(width * 0.075, 48, 105) : role == 1 ? 45 : Rand(7, 12);
                _particles.Add(new Particle
                {
                    X = x * width, Y = y * height, BaseRotation = x, WobbleAmp = y,
                    BaseSpeed = size, Size = size, Phase = Rand(0, Math.PI * 2),
                    SceneRole = role, Shape = ShapeKind.SpriteSoft, Sprite = sprites[role],
                    BaseAlpha = role == 2 ? 0.70 : 0.93, Alpha = 0,
                });
            }
        }
    }

    private void UpdateLotusPond(double dt, AppSettings settings, double width, double height)
    {
        if (_gardenDensity != TargetCount(settings)) FillLotusPond(settings, width, height);
        if (_gardenDensity <= 0) return;
        double clock = _time * Math.Clamp(settings.Speed, 0.05, 5);
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            if (p.SceneRole == 3)
            {
                p.Life -= dt * Math.Clamp(settings.Speed, 0.05, 5);
                if (p.Life <= 0) { _particles.RemoveAt(i); continue; }
                double progress = 1 - p.Life / p.MaxLife;
                p.Size = 7 + p.BaseSpeed * (1 - Math.Pow(1 - progress, 1.5));
                p.Alpha = p.BaseAlpha * Math.Min(1, progress * 8) * (1 - progress);
                continue;
            }
            p.X = width * p.BaseRotation + Math.Sin(clock * 0.12 + p.Phase) * (p.SceneRole == 2 ? 14 : 3);
            p.Y = height * p.WobbleAmp + Math.Sin(clock * 0.23 + p.Phase) * (p.SceneRole == 2 ? 4 : 1.8);
            p.Rotation = Math.Sin(clock * 0.10 + p.Phase) * (p.SceneRole == 2 ? 0.6 : 0.035);
            p.Alpha = p.BaseAlpha * Math.Min(1, _time * 0.6);
        }
        _pondRippleTimer -= dt;
        if (_pondRippleTimer <= 0)
        {
            _pondRippleTimer = Rand(1.7, 3.2);
            IReadOnlyList<SpriteData> rings = BuiltInSpriteLibrary.GetWaterRipples(_brightBackdrop);
            if (rings.Count > 0) _particles.Insert(0, new Particle
            {
                X = Rand(width * 0.08, width * 0.92), Y = Rand(height * 0.55, height * 0.98),
                Size = 7, BaseSpeed = Rand(45, 95), SceneRole = 3,
                Shape = ShapeKind.SpriteSoft, Sprite = rings[_rng.Next(rings.Count)],
                BaseAlpha = 0.48, Alpha = 0, Life = 4.8, MaxLife = 4.8,
            });
        }
    }
}
