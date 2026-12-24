using System;
using System.Collections.Generic;
using Glimmer.Models;

namespace Glimmer.Engine;

public sealed partial class ParticleEngine
{
    private readonly List<Particle> _surprises = new();
    private double _surpriseCountdown;
    private bool _surprisesWereEnabled;
    private SurpriseFrequency _surpriseFrequency;
    public IReadOnlyList<Particle> Surprises => _surprises;

    private void ResetSurprises()
    {
        _surprises.Clear();
        _surprisesWereEnabled = false;
        _surpriseCountdown = 0;
    }

    private double NextSurpriseDelay(SurpriseFrequency frequency) => frequency switch
    {
        SurpriseFrequency.Rare => Rand(90, 150),
        SurpriseFrequency.Frequent => Rand(18, 30),
        _ => Rand(40, 70),
    };

    private void UpdateSurprises(double dt, AppSettings settings, double width, double height)
    {
        if (!settings.Enabled || !settings.SurprisesEnabled)
        {
            ResetSurprises();
            return;
        }
        if (!_surprisesWereEnabled || _surpriseFrequency != settings.SurpriseFrequency)
        {
            _surpriseFrequency = settings.SurpriseFrequency;
            _surpriseCountdown = NextSurpriseDelay(_surpriseFrequency);
            _surprisesWereEnabled = true;
        }
        _surpriseCountdown -= dt;
        if (_surpriseCountdown <= 0)
            TriggerSurprise(settings, width, height);
        double step = dt * Math.Clamp(settings.Speed, .2, 3);
        for (int i = _surprises.Count - 1; i >= 0; i--)
        {
            Particle p = _surprises[i];
            p.Life -= step;
            if (p.Life <= 0) { _surprises.RemoveAt(i); continue; }
            double age = p.MaxLife - p.Life;
            p.X += p.VX * step + Math.Sin(age * 1.4 + p.Phase) * p.WobbleAmp * step;
            p.Y += p.VY * step;
            p.Rotation += p.RotationSpeed * step;
            p.Flap = .88 + .12 * Math.Sin(age * 2 + p.Phase);
            p.Alpha = p.BaseAlpha * Math.Min(1, age / .65) * Math.Min(1, p.Life / 1.5);
        }
    }

    /// <summary>A bounded, finite-lived accent. Timer uses active time, independent of particle speed.</summary>
    public void TriggerSurprise(AppSettings settings, double width, double height)
    {
        if (!settings.Enabled || !settings.SurprisesEnabled || width <= 1 || height <= 1) return;
        _surprises.Clear();
        _surprisesWereEnabled = true;
        _surpriseFrequency = settings.SurpriseFrequency;
        _surpriseCountdown = NextSurpriseDelay(_surpriseFrequency);
        var category = ThemeCategoryCatalog.CategoryFor(_themeKind);
        if (category == ThemeCategory.Cosmos)
        {
            var meteors = BuiltInSpriteLibrary.GetGalaxyMeteor(_brightBackdrop);
            double vx = width * .30, vy = height * .19;
            _surprises.Add(new Particle { X = width * Rand(.10, .3), Y = height * Rand(.08, .28),
                VX = vx, VY = vy, Size = meteors.Count > 0 ? 140 * Math.Clamp(width / 1920, .5, 1.3) : 5.5,
                Shape = meteors.Count > 0 ? ShapeKind.Sprite : ShapeKind.Streak,
                Sprite = meteors.Count > 0 ? meteors[0] : null,
                Rotation = Math.Atan2(vy, vx), PivotX = .86, PivotY = .5,
                Color = 0xFFFFE5BE, Life = 3.8, MaxLife = 3.8, BaseAlpha = .95 });
            return;
        }
        int count = _themeKind == ThemeKind.Jellyfish ? 3 : category == ThemeCategory.Nature ? 14 : 9;
        for (int i = 0; i < count; i++)
        {
            double life = Rand(6, 10);
            var p = new Particle { X = width * Rand(.15, .85), Y = height * Rand(.2, .72),
                VX = Rand(-15, 15), VY = Rand(-26, -10), Size = Rand(3, 7), Shape = ShapeKind.Sparkle,
                Color = _theme.Colors[i % _theme.Colors.Length], Life = life, MaxLife = life,
                BaseAlpha = Rand(.45, .8), Phase = Rand(0, Math.PI * 2), WobbleAmp = 8, RotationSpeed = Rand(-.4, .4) };
            if (_themeKind == ThemeKind.Jellyfish)
            {
                var sprites = BuiltInSpriteLibrary.GetJellyfish(_brightBackdrop);
                p.Sprite = sprites.Count > 0 ? sprites[i % sprites.Count] : null;
                p.Shape = p.Sprite != null ? ShapeKind.Sprite : ShapeKind.Jellyfish;
                p.PulseSprite = true; p.Size = Rand(38, 56); p.X = width * (.27 + i * .23);
                p.Y = height * (.9 + i * .06); p.VY = -height * .052; p.Life = p.MaxLife = 14;
            }
            else if (category == ThemeCategory.Nature)
            {
                p.Shape = _themeKind is ThemeKind.Firefly or ThemeKind.FireflyGrove ? ShapeKind.Glow : ShapeKind.Petal;
                p.X = width * (.15 + i / (double)count * .7); p.Y = height * Rand(.12, .35);
                p.Size = Rand(5, 10); p.VX = Rand(20, 48); p.VY = Rand(15, 32); p.WobbleAmp = 22;
            }
            else if (category == ThemeCategory.WaterLight)
            {
                p.Shape = ShapeKind.Ring; p.Size = Rand(8, 18); p.Y = height * Rand(.65, .92);
            }
            else if (category == ThemeCategory.Weather)
            {
                p.Shape = ShapeKind.SoftFlake; p.Y = height * Rand(.08, .3); p.VX = Rand(30, 70); p.VY = Rand(10, 24);
            }
            _surprises.Add(p);
        }
    }
}
