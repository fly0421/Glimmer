using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Glimmer.Models;
using Glimmer.Services;
using Drawing = System.Drawing;

namespace Glimmer.Engine;

public sealed partial class ParticleEngine
{
    private readonly List<Particle> _particles = new();
    private readonly List<Particle> _trails = new();
    private readonly List<Particle> _texts = new();
    private long _lastTextSpawnTick;
    private bool _hasTextSpawnTick;
    private readonly Random _rng = new();
    private IReadOnlyList<SpriteData> _sprites = Array.Empty<SpriteData>();
    private readonly Particle _pet = new();
    private bool _petActive;
    private double _fireworkTimer;
    private double _rippleTimer;
    private double _stormTimer;
    private double _rayDensity = -1;
    private double _meteorDensity = -1;
    private double _lensDensity = -1;
    private double _matrixDensity = -1;
    private double _meteorSpawnTimer;
    private double _galaxyDensity = -1;
    private bool _lightBackdrop;
    private bool _brightBackdrop;

    private CursorInfo _cursor;
    private bool _hasPrevCursor;
    private double _prevCursorX, _prevCursorY;
    private double _cursorVX, _cursorVY;
    private double _cursorDeltaX, _cursorDeltaY;
    private bool _hasRippleCursor;
    private double _rippleCursorX, _rippleCursorY;
    private double _rippleCursorCooldown;

    private ThemeKind _themeKind = ThemeKind.Snow;
    private ThemeLayout _cursorLayout;
    private double _neonBeat;
    private bool _neonBeatPulse;
    private double _neonSparkTimer = 1.0;
    private double _dandelionSwipeCooldown;
    private double _galaxyMeteorTimer = 4.0;
    private int _galaxyClickStars;
    private double _rainRippleTimer = 0.05;
    private double _vortexBoost;
    private double _bassLevel;
    private double _trebleLevel;
    private double _rayFlash;
    private int _auroraClickStars;
    private int _nebulaClickStars;

    /// <summary>鼠标左键是否按下(用于拖拽拨动雾气、极光、星云)。</summary>
    public bool CursorDown { get; set; }

    /// <summary>深色壁纸(自适应):水墨改用浅墨贴图。</summary>
    public bool LightBackdrop
    {
        get => _lightBackdrop;
        set
        {
            if (_lightBackdrop == value) return;
            _lightBackdrop = value;
            _needsFill = true;
        }
    }

    /// <summary>浅色壁纸(自适应):内置贴图自动加浓。</summary>
    public bool BrightBackdrop
    {
        get => _brightBackdrop;
        set
        {
            if (_brightBackdrop == value) return;
            _brightBackdrop = value;
            _needsFill = true;
        }
    }
    private double _nebulaDensity = -1;
    private double _auroraDensity = -1;

    private ThemeDefinition _theme = ThemeCatalog.Get(ThemeKind.Snow);
    private double _time;
    private bool _needsFill = true;
    private double _lastWidth;
    private double _lastHeight;
    private double _lastCursorX;
    private double _lastCursorY;
    private bool _hasLastCursor;
    private double _trailSampleRemainder;

    public IReadOnlyList<Particle> Particles => _particles;
    public IReadOnlyList<Particle> Trails => _trails;
    public IReadOnlyList<Particle> Texts => _texts;
    public double SceneWidth => _lastWidth;
    public double SceneHeight => _lastHeight;

    /// <summary>按住左键拖拽时加强光带。</summary>
    public bool TrailBoost { get; set; }
    public ThemeDefinition Theme => _theme;
    public Particle? Pet => _petActive ? _pet : null;

    /// <summary>电池省电模式下的密度倍率。</summary>
    public double DensityScale { get; set; } = 1.0;

    /// <summary>低耗能模式:降低拖尾、点击与音乐爆发的粒子数量。</summary>
    public bool LowSpecMode { get; set; }

    /// <summary>显示器独立密度(为 null 时使用全局密度)。</summary>
    public int? DensityOverride { get; set; }

    public void SetSprites(IReadOnlyList<SpriteData> sprites)
    {
        _sprites = sprites ?? Array.Empty<SpriteData>();
    }

    public void Reset(ThemeKind kind)
    {
        _themeKind = kind;
        _theme = ThemeCatalog.Get(kind);
        _particles.Clear();
        ResetSurprises();
        _trails.Clear();
        _texts.Clear();
        _hasTextSpawnTick = false;
        _needsFill = true;
        _hasLastCursor = false;
        _petActive = false;
        _fireworkTimer = 0;
        _rippleTimer = 0;
        _stormTimer = 0;
        _time = 0;
        _cursor = default;
        _hasPrevCursor = false;
        _cursorVX = 0;
        _cursorVY = 0;
        _cursorDeltaX = 0;
        _cursorDeltaY = 0;
        _hasRippleCursor = false;
        _rippleCursorCooldown = 0;
        _neonBeat = 0;
        _neonBeatPulse = false;
        _neonSparkTimer = Rand(0.6, 1.8);
        _dandelionSwipeCooldown = 0;
        _galaxyMeteorTimer = Rand(3.0, 8.0);
        _galaxyClickStars = 0;
        _meteorDensity = -1;
        _lensDensity = -1;
        _matrixDensity = -1;
        _showcaseDensity = -1;
        _showcaseTime = 0;
        _poeticDensity = -1;
        _poeticTime = 0;
        _artDensity = -1;
        _artTime = 0;
        _gardenDensity = -1;
        _pondRippleTimer = 0;
        _meteorSpawnTimer = 0.4;
        _rainRippleTimer = 0.05;
        _vortexBoost = 0;
        _bassLevel = 0;
        _trebleLevel = 0;
        _rayFlash = 0;
        _auroraClickStars = 0;
        _nebulaClickStars = 0;
    }

    /// <summary>
    /// 设置当前音频频谱能量(0..1):低音驱动粒子放大、提亮并加速;高频带来细碎闪烁。
    /// </summary>
    public void SetSpectrum(double bass, double treble)
    {
        _bassLevel = Math.Clamp(bass, 0.0, 1.0);
        _trebleLevel = Math.Clamp(treble, 0.0, 1.0);
    }

    public void Update(double dt, AppSettings settings, double width, double height, CursorInfo cursor)
    {
        if (width <= 1 || height <= 1) return;

        if (Math.Abs(width - _lastWidth) > 1 || Math.Abs(height - _lastHeight) > 1)
        {
            _lastWidth = width;
            _lastHeight = height;
            _needsFill = true;
        }

        _time += dt;
        if (_cursorLayout != settings.Layout) { _hasPrevCursor = false; _cursorLayout = settings.Layout; }
        UpdateCursorTracking(dt, Glimmer.Rendering.ThemeLayoutProjection.Unproject(settings.Layout, cursor, width, height));
        if (_neonBeat > 0.001)
        {
            _neonBeat *= (double)Math.Exp(-dt * 3.2);
        }
        else
        {
            _neonBeat = 0;
        }

        if (_vortexBoost > 0.001)
        {
            _vortexBoost *= (double)Math.Exp(-dt * 1.5);
        }
        else
        {
            _vortexBoost = 0;
        }

        if (_rayFlash > 0.001)
        {
            _rayFlash *= (double)Math.Exp(-dt * 2.6);
        }
        else
        {
            _rayFlash = 0;
        }

        // 主开关只控制飘落粒子;鼠标轨迹由 TrailEnabled 独立控制
        if (settings.Enabled)
        {
            if ((_themeKind == ThemeKind.Meteor || _themeKind == ThemeKind.MeteorShower) && (!settings.UseCustomParticles || _sprites.Count == 0))
            {
                if (_needsFill)
                {
                    FillMeteorField(settings, width, height);
                    _needsFill = false;
                }
                UpdateMeteorField(dt, settings, width, height);
            }
            else if (_themeKind == ThemeKind.MatrixRain && (!settings.UseCustomParticles || _sprites.Count == 0))
            {
                if (_needsFill)
                {
                    FillMatrixField(settings, width, height);
                    _needsFill = false;
                }
                UpdateMatrixField(dt, settings, width, height);
            }
            else if ((_themeKind == ThemeKind.Bokeh || _themeKind == ThemeKind.Rainbow) && (!settings.UseCustomParticles || _sprites.Count == 0))
            {
                if (_needsFill)
                {
                    FillLensField(settings, width, height);
                    _needsFill = false;
                }
                UpdateLensField(dt, settings, width, height);
            }
            else if (_themeKind == ThemeKind.WaterDrop && (!settings.UseCustomParticles || _sprites.Count == 0))
            {
                if (_needsFill) { FillWindowRain(settings, width, height); _needsFill = false; }
                UpdateWindowRain(dt, settings, width, height);
            }
            else if (_themeKind == ThemeKind.FrostWindow && (!settings.UseCustomParticles || _sprites.Count == 0))
            {
                if (_needsFill) { FillFrostWindow(settings, width, height); _needsFill = false; }
                UpdateFrostWindow(dt, settings, width, height);
            }
            else if (_themeKind == ThemeKind.LotusPond && (!settings.UseCustomParticles || _sprites.Count == 0))
            {
                if (_needsFill) { FillLotusPond(settings, width, height); _needsFill = false; }
                UpdateLotusPond(dt, settings, width, height);
            }
            else if (UsesShowcaseScene(settings))
            {
                if (_needsFill) { FillShowcaseScene(settings, width, height); _needsFill = false; }
                UpdateShowcaseScene(dt, settings, width, height);
            }
            else if (UsesPoeticScene(settings))
            {
                if (_needsFill) { FillPoeticScene(settings, width, height); _needsFill = false; }
                UpdatePoeticScene(dt, settings, width, height);
            }
            else if (UsesArtScene(settings))
            {
                if (_needsFill) { FillArtScene(settings, width, height); _needsFill = false; }
                UpdateArtScene(dt, settings, width, height);
            }
            else if (_theme.Bursty)
            {
                _needsFill = false;
                UpdateFireworks(dt, settings, width, height);
            }
            else if (_theme.Ripple)
            {
                _needsFill = false;
                UpdateRipples(dt, settings, width, height);
            }
            else if (_theme.RayField)
            {
                if (_needsFill)
                {
                    FillRayField(settings, width, height);
                    _needsFill = false;
                }

                UpdateRayField(dt, settings, width, height);
            }
            else if (_theme.NebulaField)
            {
                if (_needsFill)
                {
                    FillNebulaField(settings, width, height);
                    _needsFill = false;
                }

                UpdateNebulaField(dt, settings, width, height);
            }
            else if (_theme.AuroraField)
            {
                if (_needsFill)
                {
                    FillAuroraField(settings, width, height);
                    _needsFill = false;
                }

                UpdateAuroraField(dt, settings, width, height);
            }
            else if (_theme.GalaxyField)
            {
                if (_needsFill)
                {
                    FillGalaxyField(settings, width, height);
                    _needsFill = false;
                }

                UpdateGalaxyField(dt, settings, width, height);
            }
            else
            {
                if (_needsFill)
                {
                    FillInitial(settings, width, height);
                    _needsFill = false;
                }

                EnsurePopulation(dt, settings, width, height);
                UpdateAmbient(dt, settings, width, height);

                if (_theme.Storm)
                {
                    UpdateStorm(dt, width, height);
                }
            }
        }
        else
        {
            if (_particles.Count > 0) _particles.Clear();
            _needsFill = true;
        }

        UpdateTrails(dt);
        UpdateTexts(dt);
        EmitTrail(dt, settings, cursor);
        UpdatePet(dt, settings, cursor);
        ApplySpectrumModulation();
        UpdateSurprises(dt, settings, width, height);
    }

    /// <summary>
    /// 全主题频谱律动:按低音/高频能量调整每个粒子的渲染缩放与亮度,
    /// 不修改粒子的基础尺寸,音乐停止后自动回到原样。
    /// </summary>
    private void ApplySpectrumModulation()
    {
        bool active = _bassLevel > 0.001 || _trebleLevel > 0.001;

        for (int i = 0; i < _particles.Count; i++)
        {
            Particle p = _particles[i];
            if (!active)
            {
                if (p.RenderScale != 1.0) p.RenderScale = 1.0;
                if (p.RenderAlpha != 1.0) p.RenderAlpha = 1.0;
                continue;
            }

            double shimmer = 0.5 + 0.5 * Math.Sin(_time * 11.0 + p.Phase * 3.0);
            p.RenderScale = 1.0 + _bassLevel * (0.16 + 0.20 * shimmer);
            p.RenderAlpha = 1.0 + _bassLevel * 0.26 + _trebleLevel * (0.10 + 0.26 * shimmer);
        }

        for (int i = 0; i < _trails.Count; i++)
        {
            Particle p = _trails[i];
            if (!active)
            {
                if (p.RenderScale != 1.0) p.RenderScale = 1.0;
                if (p.RenderAlpha != 1.0) p.RenderAlpha = 1.0;
                continue;
            }

            p.RenderScale = 1.0 + _bassLevel * 0.30;
            p.RenderAlpha = 1.0 + _bassLevel * 0.35 + _trebleLevel * 0.20;
        }
    }

    private void UpdateCursorTracking(double dt, CursorInfo cursor)
    {
        _cursor = cursor;
        if (!cursor.Valid)
        {
            _hasPrevCursor = false;
            _cursorVX = 0;
            _cursorVY = 0;
            _cursorDeltaX = 0;
            _cursorDeltaY = 0;
            return;
        }

        if (_hasPrevCursor && dt > 0.0001)
        {
            double dx = cursor.X - _prevCursorX;
            double dy = cursor.Y - _prevCursorY;
            double vx = dx / dt;
            double vy = dy / dt;
            double mag = Math.Sqrt(vx * vx + vy * vy);
            if (mag > 1600.0)
            {
                double k = 1600.0 / mag;
                vx *= k;
                vy *= k;
            }

            double smooth = Math.Clamp(dt * 14.0, 0.0, 1.0);
            _cursorVX += (vx - _cursorVX) * smooth;
            _cursorVY += (vy - _cursorVY) * smooth;
            _cursorDeltaX = dx;
            _cursorDeltaY = dy;
        }
        else
        {
            _cursorVX = 0;
            _cursorVY = 0;
            _cursorDeltaX = 0;
            _cursorDeltaY = 0;
        }

        _prevCursorX = cursor.X;
        _prevCursorY = cursor.Y;
        _hasPrevCursor = true;
    }

    private void UpdateTexts(double dt)
    {
        for (int i = _texts.Count - 1; i >= 0; i--)
        {
            Particle p = _texts[i];
            p.Life -= dt;
            if (p.Life <= 0)
            {
                _texts.RemoveAt(i);
                continue;
            }

            double progress = 1.0 - p.Life / p.MaxLife;
            double fadeIn = Math.Min(1.0, progress * 8.0);
            double fadeOut = Math.Min(1.0, p.Life / Math.Max(0.001, p.MaxLife) * 2.5);
            p.Alpha = p.BaseAlpha * Math.Min(fadeIn, fadeOut);
            p.X += p.VX * dt;
            p.Y += p.VY * dt;
            p.Rotation += p.RotationSpeed * dt;
        }
    }

    private void UpdatePet(double dt, AppSettings settings, CursorInfo cursor)
    {
        if (!settings.PetEnabled || !cursor.Valid)
        {
            _petActive = false;
            return;
        }

        if (!_petActive)
        {
            _petActive = true;
            _pet.X = cursor.X;
            _pet.Y = cursor.Y;
            _pet.VX = 0;
            _pet.VY = 0;
            _pet.Shape = ShapeKind.Glow;
            _pet.Color = _theme.TrailColors.Length > 0 ? _theme.TrailColors[0] : _theme.Colors[0];
            _pet.BaseAlpha = 1.0;
        }

        double dx = cursor.X - _pet.X;
        double dy = cursor.Y - _pet.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);

        if (distance > 700)
        {
            // 光标瞬移(切屏/锁屏恢复)时直接跟上
            _pet.X = cursor.X;
            _pet.Y = cursor.Y;
            _pet.VX = 0;
            _pet.VY = 0;
        }
        else
        {
            double followScale = Math.Clamp(settings.PetFollowSpeed, 0.3, 3.0);
            double stiffness = 90.0 * followScale;
            double damping = 14.0 * followScale;
            _pet.VX += (dx * stiffness - _pet.VX * damping) * dt;
            _pet.VY += (dy * stiffness - _pet.VY * damping) * dt;
            _pet.X += _pet.VX * dt;
            _pet.Y += _pet.VY * dt;
        }

        double opacity = Math.Clamp(settings.PetOpacity, 0.1, 1.0);
        _pet.Size = Math.Max(3.0, settings.PetSize * 0.45);
        _pet.Alpha = (0.75 + 0.25 * Math.Sin(_time * 5.0)) * opacity;
        _pet.Rotation += dt * 1.5;

        double speed = Math.Sqrt(_pet.VX * _pet.VX + _pet.VY * _pet.VY);
        double trailChance = 0.35 * Math.Clamp(settings.PetTrailAmount, 0.2, 3.0);
        if (speed > 80 && _rng.NextDouble() < Math.Min(1.0, trailChance))
        {
            SpawnPetTrail(opacity);
        }
    }

    private void SpawnPetTrail(double opacity)
    {
        if (_trails.Count > 850) return;

        double life = Rand(0.3, 0.6);
        _trails.Add(new Particle
        {
            X = _pet.X + Rand(-2, 2),
            Y = _pet.Y + Rand(-2, 2),
            VX = Rand(-12, 12),
            VY = Rand(-12, 12),
            Size = Math.Max(1.2, _pet.Size * 0.4),
            Color = _pet.Color,
            Shape = _theme.TrailShape,
            BaseAlpha = 0.6 * opacity,
            Alpha = 0.6 * opacity,
            Life = life,
            MaxLife = life,
            IsTrail = true,
            Phase = Rand(0, Math.PI * 2),
            PhaseSpeed = Rand(1, 3),
            Rotation = Rand(0, Math.PI * 2),
            RotationSpeed = Rand(-3, 3),
        });
    }

    private double EffectiveDensity(AppSettings settings) =>
        Math.Clamp((DensityOverride ?? settings.Density) * Math.Clamp(DensityScale, 0, 2), 0, 400);

    private void FillRayField(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        _rayDensity = EffectiveDensity(settings);
        LightSpriteSet light = BuiltInSpriteLibrary.GetLight(_brightBackdrop);
        if (_rayDensity <= 0 || (light.Beams.Count == 0 && light.Glow == null)) return;
        double density = _rayDensity;
        int beamCount = Math.Clamp((int)Math.Round(density * 0.043), 3, 11);
        double sourceY = -height * 0.12;

        // A diffuse opening above the upper-right edge, rather than a visible spotlight.
        if (light.Glow != null)
        {
            AddRayGlow(light.Glow, width * 0.74, sourceY, width * 0.48, 0.22, 2.4, 0.045);
            AddRayGlow(light.Glow, width * 0.76, sourceY, height * 0.24, 0.33, 0.9, 0.065);
        }
        if (light.Beams.Count > 0)
        {
            for (int i = 0; i < beamCount; i++)
            {
                double f = beamCount <= 1 ? 0.5 : i / (double)(beamCount - 1);
                double angle = (129 - 24 * f + Rand(-1.2, 1.2)) * Math.PI / 180;
                bool narrow = i % 3 == 1 && light.Streak != null;
                SpriteData sprite = narrow ? light.Streak! : light.Beams[i % light.Beams.Count];
                double length = height * Rand(1.5, 1.85) / Math.Sin(angle);
                double alpha = narrow ? Rand(0.40, 0.52) : Rand(0.27, 0.39);
                AddRayBeam(sprite, width * (0.48 + 0.40 * f), sourceY, length * 0.5, alpha,
                    angle, 0.001, 0.004, 0.025, 0.065);
            }
        }
        // Faint cloud rims frame the light opening without covering the desktop.
        IReadOnlyList<SpriteData> clouds = BuiltInSpriteLibrary.GetMist(_brightBackdrop);
        if (clouds.Count > 1)
        {
            AddRayGlow(clouds[0], width * 0.37, -height * 0.035, width * 0.30, 0.14, 1, 0.035);
            AddRayGlow(clouds[1], width * 0.94, -height * 0.035, width * 0.27, 0.12, 3, 0.04);
        }
        int dustCount = Math.Clamp((int)Math.Round(density * 0.18), 8, 50);
        uint[] dustColors = { 0xFFFFF7E5, 0xFFFFEDC9, 0xFFFCFAEF };
        for (int i = 0; i < dustCount; i++)
        {
            _particles.Add(new Particle
            {
                X = Rand(width * 0.08, width * 0.90), Y = Rand(0, height),
                Size = Rand(0.55, 1.3), Color = dustColors[_rng.Next(dustColors.Length)],
                Shape = ShapeKind.Glow, BaseSpeed = Rand(2.5, 7),
                BaseRotation = Rand(105, 129) * Math.PI / 180,
                WobbleAmp = Rand(0.6, 2), Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(0.18, 0.5), BaseAlpha = Rand(0.24, 0.60), Alpha = 0.35,
                Life = double.PositiveInfinity, MaxLife = double.PositiveInfinity,
            });
        }
    }

    private void AddRayBeam(SpriteData sprite, double x, double y, double size, double alpha,
        double angle, double swayMin, double swayMax, double freqMin, double freqMax)
    {
        double baseRot = angle - Math.PI / 2.0;
        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = size,
            Color = 0xFFFFF2D2,
            Shape = ShapeKind.SpriteSoft,
            Sprite = sprite,
            BaseSpeed = 0,
            BaseRotation = baseRot,
            Rotation = baseRot,
            RotationSpeed = 0,
            WobbleAmp = Rand(swayMin, swayMax),
            Phase = Rand(0, Math.PI * 2),
            PhaseSpeed = Rand(freqMin, freqMax),
            BaseAlpha = alpha,
            Alpha = alpha,
            PivotX = 0.5,
            PivotY = 0.0,
            Life = double.PositiveInfinity,
            MaxLife = double.PositiveInfinity,
        });
    }

    private void AddRayGlow(SpriteData sprite, double x, double y, double size,
        double alpha, double phase, double phaseSpeed)
    {
        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = size,
            Color = 0xFFFFF3D6,
            Shape = ShapeKind.SpriteSoft,
            Sprite = sprite,
            BaseSpeed = 0,
            Phase = phase,
            PhaseSpeed = phaseSpeed,
            Rotation = 0,
            RotationSpeed = 0,
            BaseAlpha = alpha,
            Alpha = alpha,
            PivotX = 0.5,
            PivotY = 0.5,
            Life = double.PositiveInfinity,
            MaxLife = double.PositiveInfinity,
        });
    }

    private void UpdateRayField(double dt, AppSettings settings, double width, double height)
    {
        if (Math.Abs(EffectiveDensity(settings) - _rayDensity) > 0.5)
        {
            FillRayField(settings, width, height);
            return;
        }

        double speedMul = Math.Clamp(settings.Speed, 0.05, 5.0);
        const double margin = 24;

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];

            if (!double.IsPositiveInfinity(p.Life))
            {
                // 点击时的暖光闪光
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                p.Alpha = p.BaseAlpha * (p.Life / p.MaxLife);
                continue;
            }

            if (p.Shape == ShapeKind.Glow)
            {
                // 微尘:沿光线方向缓慢漂浮 + 横向轻摆 + 闪烁
                double drift = p.BaseSpeed * speedMul;
                double sway = Math.Sin(_time * p.PhaseSpeed * 0.9 + p.Phase) * p.WobbleAmp;
                double ca = Math.Cos(p.BaseRotation);
                double sa = Math.Sin(p.BaseRotation);
                p.X += (ca * drift - sa * sway) * dt;
                p.Y += (sa * drift + ca * sway) * dt;

                if (p.X < -margin) p.X += width + margin * 2;
                else if (p.X > width + margin) p.X -= width + margin * 2;
                if (p.Y < -margin) p.Y += height + margin * 2;
                else if (p.Y > height + margin) p.Y -= height + margin * 2;

                double twinkle = 0.5 + 0.5 * Math.Sin(_time * p.PhaseSpeed * 1.8 + p.Phase * 2.1);
                p.Alpha = Math.Min(1.0, p.BaseAlpha * (0.18 + 0.82 * twinkle * twinkle) * (1.0 + 0.35 * _rayFlash));
                continue;
            }

            if (p.PivotY < 0.5)
            {
                // 光束:绕光源轻微摆动 + 缓慢呼吸明暗;点击时整体闪亮
                double wave = Math.Sin(_time * p.PhaseSpeed * speedMul + p.Phase);
                p.Rotation = p.BaseRotation + wave * p.WobbleAmp;
                p.Alpha = Math.Min(1.0, p.BaseAlpha * (0.86 + 0.14 * Math.Sin(_time * p.PhaseSpeed * 0.85 * speedMul + p.Phase * 1.7 + 0.6)) * (1.0 + 0.75 * _rayFlash));
            }
            else
            {
                // 光源泛光:缓慢呼吸
                p.Alpha = Math.Min(1.0, p.BaseAlpha * (0.86 + 0.14 * Math.Sin(_time * p.PhaseSpeed * speedMul + p.Phase)) * (1.0 + 0.55 * _rayFlash));
            }
        }
    }

    private void FillNebulaField(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        _nebulaDensity = settings.Density;
        _nebulaClickStars = 0;

        IReadOnlyList<SpriteData> clouds = BuiltInSpriteLibrary.GetNebula(_brightBackdrop);
        double density = Math.Clamp(settings.Density, 10, 400);

        // 星云气团
        int cloudCount = clouds.Count > 0 ? Math.Clamp((int)Math.Round(density * 0.06), 3, 16) : 0;
        for (int i = 0; i < cloudCount; i++)
        {
            _particles.Add(new Particle
            {
                X = Rand(0, width),
                Y = Rand(0, height),
                Size = Rand(_theme.MinSize, _theme.MaxSize),
                Color = _theme.Colors[_rng.Next(_theme.Colors.Length)],
                Shape = ShapeKind.SpriteSoft,
                Sprite = clouds[_rng.Next(clouds.Count)],
                BaseSpeed = Rand(_theme.MinSpeed, _theme.MaxSpeed),
                WobbleAmp = Rand(_theme.WobbleMin, _theme.WobbleMax),
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(_theme.WobbleFreqMin, _theme.WobbleFreqMax),
                Rotation = Rand(0, Math.PI * 2),
                RotationSpeed = Rand(-_theme.RotationSpeed, _theme.RotationSpeed),
                BaseAlpha = Rand(_theme.AlphaMin, _theme.AlphaMax),
                Alpha = 1,
                Life = double.PositiveInfinity,
                MaxLife = double.PositiveInfinity,
            });
        }

        // 闪烁的星星
        int starCount = Math.Clamp((int)Math.Round(density * 0.8), 24, 160);
        uint[] starColors = { 0xFFFFFFFF, 0xFFD8E4FF, 0xFFFFE9C4, 0xFFFFD0EC, 0xFFBFD4FF };
        for (int i = 0; i < starCount; i++)
        {
            _particles.Add(new Particle
            {
                X = Rand(0, width),
                Y = Rand(0, height),
                Size = Rand(1.0, 2.8),
                Color = starColors[_rng.Next(starColors.Length)],
                Shape = ShapeKind.Glow,
                BaseSpeed = Rand(1, 4),
                WobbleAmp = Rand(1, 3),
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(0.25, 1.6),
                Rotation = 0,
                RotationSpeed = 0,
                BaseAlpha = Rand(0.5, 1.0),
                Alpha = 1,
                Life = double.PositiveInfinity,
                MaxLife = double.PositiveInfinity,
            });
        }
    }

    private void UpdateNebulaField(double dt, AppSettings settings, double width, double height)
    {
        if (Math.Abs(settings.Density - _nebulaDensity) > 0.5)
        {
            FillNebulaField(settings, width, height);
            return;
        }

        double speedMul = Math.Clamp(settings.Speed, 0.05, 5.0);
        double angle = settings.WindAngle * Math.PI / 180.0;
        double dirX = Math.Sin(angle);
        double dirY = Math.Cos(angle);
        double windSign = dirX >= 0 ? 1.0 : -1.0;
        double sizeScale = Math.Clamp(settings.SizeScale, 0.1, 4.0);
        const double margin = 20;

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];

            if (!double.IsPositiveInfinity(p.Life))
            {
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                p.Alpha = p.BaseAlpha * (p.Life / p.MaxLife);
                continue;
            }

            if (p.Shape == ShapeKind.Glow)
            {
                // 星星:缓缓漂移 + 闪烁
                double drift = p.BaseSpeed * speedMul;
                double sway = Math.Sin(_time * p.PhaseSpeed * 0.5 + p.Phase) * p.WobbleAmp;
                p.X += windSign * drift * dt;
                p.Y += (sway + dirY * 0.4) * dt;

                if (p.X < -margin) p.X += width + margin * 2;
                else if (p.X > width + margin) p.X -= width + margin * 2;
                if (p.Y < -margin) p.Y += height + margin * 2;
                else if (p.Y > height + margin) p.Y -= height + margin * 2;

                double twinkle = 0.5 + 0.5 * Math.Sin(_time * p.PhaseSpeed * 1.6 + p.Phase * 1.9);
                p.Alpha = p.BaseAlpha * (0.22 + 0.78 * twinkle * twinkle);
                continue;
            }

            // 星云气团:缓慢漂移 + 上下起伏 + 极慢旋转,出屏后无缝回绕
            double speed = p.BaseSpeed * speedMul * (1.0 + 0.25 * _bassLevel);
            double gust = 0.85 + 0.15 * Math.Sin(_time * p.PhaseSpeed * 0.7 + p.Phase * 1.5);
            p.VX = windSign * speed * gust;
            p.VY = Math.Sin(_time * p.PhaseSpeed + p.Phase) * p.WobbleAmp + dirY * 1.2;
            p.X += p.VX * dt;
            p.Y += p.VY * dt;
            p.Rotation += p.RotationSpeed * dt;
            p.Alpha = p.BaseAlpha;

            double halfW = Math.Max(4.0, p.Size * sizeScale * 1.3);
            double halfH = halfW;
            double minX = -halfW;
            double maxX = width + halfW;
            double minY = -halfH;
            double maxY = height + halfH;
            double spanX = maxX - minX;
            double spanY = maxY - minY;
            if (p.X < minX) p.X += spanX;
            else if (p.X > maxX) p.X -= spanX;
            if (p.Y < minY) p.Y += spanY;
            else if (p.Y > maxY) p.Y -= spanY;
        }
    }

    private void FillAuroraField(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        _auroraDensity = settings.Density;
        _auroraClickStars = 0;

        IReadOnlyList<SpriteData> curtains = BuiltInSpriteLibrary.GetAurora(_brightBackdrop);
        double density = Math.Clamp(settings.Density, 10, 400);

        // 极光帷幕:大幅横向铺展在画面上半部
        int curtainCount = curtains.Count > 0 ? Math.Clamp((int)Math.Round(density * 0.03), 2, 6) : 0;
        for (int i = 0; i < curtainCount; i++)
        {
            double tie = Rand(-0.06, 0.06);
            _particles.Add(new Particle
            {
                X = width * Rand(0.28, 0.72),
                Y = height * Rand(0.30, 0.46),
                Size = Rand(_theme.MinSize, _theme.MaxSize),
                Color = _theme.Colors[_rng.Next(_theme.Colors.Length)],
                Shape = ShapeKind.SpriteSoft,
                Sprite = curtains[_rng.Next(curtains.Count)],
                BaseSpeed = Rand(_theme.MinSpeed, _theme.MaxSpeed),
                BaseRotation = tie,
                WobbleAmp = Rand(_theme.WobbleMin, _theme.WobbleMax),
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(_theme.WobbleFreqMin, _theme.WobbleFreqMax),
                Rotation = tie,
                RotationSpeed = 0,
                BaseAlpha = Rand(_theme.AlphaMin, _theme.AlphaMax),
                Alpha = 1,
                PivotX = 0.5,
                PivotY = 0.5,
                Life = double.PositiveInfinity,
                MaxLife = double.PositiveInfinity,
            });
        }

        // 夜空里的星星
        int starCount = Math.Clamp((int)Math.Round(density * 0.6), 24, 140);
        uint[] starColors = { 0xFFFFFFFF, 0xFFD8E4FF, 0xFFFFE9C4, 0xFFCFE0FF };
        for (int i = 0; i < starCount; i++)
        {
            _particles.Add(new Particle
            {
                X = Rand(0, width),
                Y = Rand(0, height),
                Size = Rand(1.0, 2.6),
                Color = starColors[_rng.Next(starColors.Length)],
                Shape = ShapeKind.Glow,
                BaseSpeed = Rand(1, 3),
                WobbleAmp = Rand(1, 3),
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(0.25, 1.5),
                Rotation = 0,
                RotationSpeed = 0,
                BaseAlpha = Rand(0.45, 1.0),
                Alpha = 1,
                Life = double.PositiveInfinity,
                MaxLife = double.PositiveInfinity,
            });
        }
    }

    private void UpdateAuroraField(double dt, AppSettings settings, double width, double height)
    {
        if (Math.Abs(settings.Density - _auroraDensity) > 0.5)
        {
            FillAuroraField(settings, width, height);
            return;
        }

        double speedMul = Math.Clamp(settings.Speed, 0.05, 5.0);
        double angle = settings.WindAngle * Math.PI / 180.0;
        double dirX = Math.Sin(angle);
        double windSign = dirX >= 0 ? 1.0 : -1.0;
        double sizeScale = Math.Clamp(settings.SizeScale, 0.1, 4.0);
        const double margin = 20;

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];

            if (!double.IsPositiveInfinity(p.Life))
            {
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                p.Alpha = p.BaseAlpha * (p.Life / p.MaxLife);
                continue;
            }

            if (p.Shape == ShapeKind.Glow)
            {
                // 星星:缓缓漂移 + 闪烁
                double drift = p.BaseSpeed * speedMul;
                double sway = Math.Sin(_time * p.PhaseSpeed * 0.5 + p.Phase) * p.WobbleAmp;
                p.X += windSign * drift * dt;
                p.Y += sway * dt;

                if (p.X < -margin) p.X += width + margin * 2;
                else if (p.X > width + margin) p.X -= width + margin * 2;
                if (p.Y < -margin) p.Y += height + margin * 2;
                else if (p.Y > height + margin) p.Y -= height + margin * 2;

                double twinkle = 0.5 + 0.5 * Math.Sin(_time * p.PhaseSpeed * 1.6 + p.Phase * 1.9);
                p.Alpha = p.BaseAlpha * (0.22 + 0.78 * twinkle * twinkle);
                continue;
            }

            // 极光帷幕:横向缓慢漂移,上下起伏,轻微扭转,明暗呼吸
            double freq = p.PhaseSpeed * speedMul;
            double speed = p.BaseSpeed * speedMul * (1.0 + 0.25 * _bassLevel);
            double gust = 0.8 + 0.2 * Math.Sin(_time * freq * 0.6 + p.Phase * 1.3);
            p.VX = windSign * speed * gust;
            p.VY = Math.Cos(_time * freq + p.Phase) * p.WobbleAmp * freq;
            p.X += p.VX * dt;
            p.Y += p.VY * dt;
            p.Rotation = p.BaseRotation + Math.Sin(_time * freq * 0.8 + p.Phase * 1.7) * 0.018;
            p.Alpha = p.BaseAlpha * (0.72 + 0.28 * Math.Sin(_time * freq * 1.1 + p.Phase * 2.3 + 0.5));

            double halfW = Math.Max(4.0, p.Size * sizeScale * 1.12);
            double spanX = width + halfW * 2.0;
            if (p.X < -halfW) p.X += spanX;
            else if (p.X > width + halfW) p.X -= spanX;
        }
    }

    private void FillGalaxyField(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        _galaxyDensity = settings.Density;
        _galaxyMeteorTimer = Rand(3.0, 8.0);
        _galaxyClickStars = 0;

        IReadOnlyList<SpriteData> bands = BuiltInSpriteLibrary.GetGalaxy(_brightBackdrop);
        double density = Math.Clamp(settings.Density, 10, 400);
        double bandAngle = -0.46;
        double cx = width * 0.50;
        double cy = height * 0.52;
        double diag = Math.Sqrt(width * width + height * height);

        // 星河主体:两条倾斜的长带(主带 + 外层淡雾)
        if (bands.Count > 0)
        {
            _particles.Add(new Particle
            {
                X = cx,
                Y = cy,
                Size = diag * 0.57,
                Color = 0xFFFFFFFF,
                Shape = ShapeKind.SpriteSoft,
                Sprite = bands[0],
                BaseSpeed = 0,
                BaseRotation = bandAngle,
                Rotation = bandAngle,
                RotationSpeed = 0,
                WobbleAmp = 0.0035,
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(0.04, 0.07),
                BaseAlpha = 0.96,
                Alpha = 0.96,
                Life = double.PositiveInfinity,
                MaxLife = double.PositiveInfinity,
            });

            if (bands.Count > 1)
            {
                _particles.Add(new Particle
                {
                    X = cx,
                    Y = cy,
                    Size = diag * 0.64,
                    Color = 0xFFFFFFFF,
                    Shape = ShapeKind.SpriteSoft,
                    Sprite = bands[1],
                    BaseSpeed = 0,
                    BaseRotation = bandAngle,
                    Rotation = bandAngle,
                    RotationSpeed = 0,
                    WobbleAmp = 0.004,
                    Phase = Rand(0, Math.PI * 2),
                    PhaseSpeed = Rand(0.03, 0.06),
                    BaseAlpha = 0.40,
                    Alpha = 0.40,
                    Life = double.PositiveInfinity,
                    MaxLife = double.PositiveInfinity,
                });
            }
        }

        if (bands.Count > 1) _particles.Reverse(); // Halo behind the dust lane.

        // 星点:沿星河带密集分布,其余区域稀疏散落
        int starCount = Math.Clamp((int)Math.Round(density * 2.2), 100, 500);
        uint[] starColors = { 0xFFFFFFFF, 0xFFD8E4FF, 0xFFFFF1CE, 0xFFFFD9EC, 0xFFB9CCFF };
        double dirX = Math.Cos(bandAngle);
        double dirY = Math.Sin(bandAngle);
        double perpX = -dirY;
        double perpY = dirX;
        double sigma = height * 0.12;

        for (int i = 0; i < starCount; i++)
        {
            double sx = 0, sy = 0;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                sx = Rand(-10, width + 10);
                sy = Rand(-10, height + 10);
                double d = (sx - cx) * perpX + (sy - cy) * perpY;
                double prob = 0.16 + 0.84 * Math.Exp(-(d * d) / (2 * sigma * sigma));
                if (_rng.NextDouble() < prob) break;
            }

            bool bright = _rng.NextDouble() < 0.12;
            _particles.Add(new Particle
            {
                X = sx,
                Y = sy,
                Size = bright ? Rand(1.3, 2.2) : Rand(0.45, 1.25),
                Color = starColors[_rng.Next(starColors.Length)],
                Shape = bright ? ShapeKind.Sparkle : ShapeKind.Glow,
                BaseSpeed = Rand(0.4, 1.6),
                WobbleAmp = Rand(1, 3),
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(0.3, 1.6),
                Rotation = 0,
                RotationSpeed = 0,
                BaseAlpha = bright ? Rand(0.8, 1.0) : Rand(0.45, 0.95),
                Alpha = 1,
                Life = double.PositiveInfinity,
                MaxLife = double.PositiveInfinity,
            });
        }
    }

    private void SpawnGalaxyMeteor(double width, double height)
    {
        IReadOnlyList<SpriteData> meteors = BuiltInSpriteLibrary.GetGalaxyMeteor(_brightBackdrop);
        if (meteors.Count == 0) return;

        bool toLeft = _rng.NextDouble() < 0.5;
        double angle = toLeft ? Math.PI - 0.55 : 0.55;
        angle += Rand(-0.14, 0.14);
        double speed = Rand(520, 780);
        double size = Rand(58, 98);
        double life = Rand(1.4, 2.2);

        double startX;
        double startY;
        if (toLeft)
        {
            startX = width * Rand(0.74, 1.02);
            startY = height * Rand(0.02, 0.18);
        }
        else
        {
            startX = width * Rand(-0.02, 0.26);
            startY = height * Rand(0.02, 0.18);
        }

        _particles.Add(new Particle
        {
            X = startX,
            Y = startY,
            VX = Math.Cos(angle) * speed,
            VY = Math.Sin(angle) * speed,
            Size = size,
            Color = 0xFFFFFFFF,
            Shape = ShapeKind.SpriteSoft,
            Sprite = meteors[_rng.Next(meteors.Count)],
            BaseSpeed = speed,
            BaseRotation = angle,
            Rotation = angle,
            RotationSpeed = 0,
            PivotX = 0.86,
            PivotY = 0.5,
            BaseAlpha = 0.95,
            Alpha = 0.95,
            Life = life,
            MaxLife = life,
        });
    }

    private void LightGalaxyStarAt(double x, double y)
    {
        if (_galaxyClickStars >= 80) return;
        _galaxyClickStars++;

        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = Rand(1.8, 2.8),
            Color = 0xFFFFFFFF,
            Shape = ShapeKind.Glow,
            BaseSpeed = 0.4,
            WobbleAmp = Rand(1, 2),
            Phase = Rand(0, Math.PI * 2),
            PhaseSpeed = Rand(0.4, 1.2),
            BaseAlpha = 1.0,
            Alpha = 1.0,
            Life = double.PositiveInfinity,
            MaxLife = double.PositiveInfinity,
        });

        // 点亮瞬间的闪光
        const double flashLife = 0.9;
        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = Rand(5.0, 7.5),
            Color = 0xFFDCE8FF,
            Shape = ShapeKind.Glow,
            BaseAlpha = 0.85,
            Alpha = 0.85,
            Life = flashLife,
            MaxLife = flashLife,
        });
    }

    private void UpdateGalaxyField(double dt, AppSettings settings, double width, double height)
    {
        if (Math.Abs(settings.Density - _galaxyDensity) > 0.5)
        {
            FillGalaxyField(settings, width, height);
            return;
        }

        double speedMul = Math.Clamp(settings.Speed, 0.05, 5.0);
        double angle = settings.WindAngle * Math.PI / 180.0;
        double windSign = Math.Sin(angle) >= 0 ? 1.0 : -1.0;
        const double margin = 24;

        _galaxyMeteorTimer -= dt;
        if (_galaxyMeteorTimer <= 0)
        {
            _galaxyMeteorTimer = Rand(7.0, 16.0);
            SpawnGalaxyMeteor(width, height);
        }

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];

            if (!double.IsPositiveInfinity(p.Life))
            {
                // 流星与点亮星光后的闪光
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                p.X += p.VX * dt;
                p.Y += p.VY * dt;
                double lifeT = p.Life / p.MaxLife;
                if (p.Shape == ShapeKind.SpriteSoft)
                {
                    double fadeIn = Math.Min(1.0, (1.0 - lifeT) * 10.0);
                    p.Alpha = p.BaseAlpha * fadeIn * Math.Min(1.0, lifeT * 1.6);
                }
                else
                {
                    p.Alpha = p.BaseAlpha * lifeT;
                }

                continue;
            }

            if (p.Shape == ShapeKind.Glow || p.Shape == ShapeKind.Sparkle)
            {
                // 星点:极慢漂移 + 闪烁
                double drift = p.BaseSpeed * speedMul * 0.25;
                double sway = Math.Sin(_time * p.PhaseSpeed * 0.5 + p.Phase) * p.WobbleAmp * 0.5;
                p.X += windSign * drift * dt;
                p.Y += sway * dt;

                if (p.X < -margin) p.X += width + margin * 2;
                else if (p.X > width + margin) p.X -= width + margin * 2;
                if (p.Y < -margin) p.Y += height + margin * 2;
                else if (p.Y > height + margin) p.Y -= height + margin * 2;

                double twinkle = 0.5 + 0.5 * Math.Sin(_time * p.PhaseSpeed * 1.6 + p.Phase * 1.9);
                p.Alpha = p.BaseAlpha * (0.55 + 0.45 * twinkle * twinkle);
                continue;
            }

            // 星河带:几乎静止,只有极轻微的倾斜摆动与明暗呼吸
            double freq = p.PhaseSpeed * speedMul;
            p.Rotation = p.BaseRotation + Math.Sin(_time * freq + p.Phase) * p.WobbleAmp;
            p.Alpha = p.BaseAlpha * (0.9 + 0.1 * Math.Sin(_time * freq * 1.3 + p.Phase * 1.7));
        }
    }

    private void FillMeteorField(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        _meteorDensity = EffectiveDensity(settings);
        _meteorSpawnTimer = Rand(0.65, 1.3);
        int stars = Math.Clamp((int)Math.Round(_meteorDensity * (_themeKind == ThemeKind.MeteorShower ? 0.6 : 0.4)), 0, 160);
        for (int i = 0; i < stars; i++)
        {
            _particles.Add(new Particle
            {
                X = Rand(0, width), Y = Rand(0, height), Size = Rand(0.40, 1.1),
                Color = i % 4 == 0 ? 0xFFFFE8CA : 0xFFD8E7FF, Shape = ShapeKind.Glow,
                Phase = Rand(0, Math.PI * 2), PhaseSpeed = Rand(0.25, 0.7),
                BaseAlpha = Rand(0.24, 0.65), Alpha = 0.4,
                Life = double.PositiveInfinity, MaxLife = double.PositiveInfinity,
            });
        }
        if (_meteorDensity > 0)
        {
            int initialCount = _themeKind == ThemeKind.MeteorShower ? 4 : 1;
            for (int i = 0; i < initialCount; i++) SpawnMeteorStreak(settings, width, height, true);
        }
    }

    private void SpawnMeteorStreak(AppSettings settings, double width, double height, bool initial = false)
    {
        bool shower = _themeKind == ThemeKind.MeteorShower;
        IReadOnlyList<SpriteData> meteors = shower ? BuiltInSpriteLibrary.GetMeteorShower(_brightBackdrop) : BuiltInSpriteLibrary.GetGalaxyMeteor(_brightBackdrop);
        if (meteors.Count == 0) return;
        int active = 0;
        foreach (Particle p in _particles) if (p.Shape == ShapeKind.SpriteSoft) active++;
        if (active >= (shower ? 16 : 6)) return;
        double screenScale = Math.Clamp(Math.Sqrt(width * width + height * height) / 1600, 0.65, 1.8);
        double angle = Math.Clamp(42 - settings.WindAngle * 0.18, 18, 65) * Math.PI / 180 + Rand(-0.05, 0.05);
        double speed = (shower ? Rand(620, 980) : Rand(540, 820)) * screenScale;
        bool fromLeft = _rng.NextDouble() < 0.35;
        double x = initial ? Rand(width * 0.05, width * (shower ? 0.78 : 0.52)) : (fromLeft ? -20 : Rand(0, width * 0.80));
        double y = initial ? Rand(height * 0.03, height * (shower ? 0.48 : 0.28)) : (fromLeft ? Rand(0, height * 0.45) : -20);
        double life = Rand(1.8, 2.8);
        _particles.Add(new Particle
        {
            X = x, Y = y, VX = Math.Cos(angle) * speed, VY = Math.Sin(angle) * speed,
            Size = (shower ? Rand(75, 175) : Rand(110, 200)) * screenScale,
            Color = 0xFFFFFFFF, Shape = ShapeKind.SpriteSoft, Sprite = meteors[shower && meteors.Count > 1 && _rng.NextDouble() < 0.30 ? 1 : 0],
            Rotation = angle, BaseRotation = angle, PivotX = 0.86, PivotY = 0.5,
            BaseAlpha = Rand(0.85, 1), Alpha = 0,
            Life = life, MaxLife = life,
        });
    }

    private void UpdateMeteorField(double dt, AppSettings settings, double width, double height)
    {
        if (Math.Abs(EffectiveDensity(settings) - _meteorDensity) > 0.5)
        {
            FillMeteorField(settings, width, height);
            return;
        }
        double speed = Math.Clamp(settings.Speed, 0.05, 5);
        _meteorSpawnTimer -= dt * Math.Sqrt(speed);
        if (_meteorSpawnTimer <= 0 && _meteorDensity > 0)
        {
            bool shower = _themeKind == ThemeKind.MeteorShower;
            int batch = shower && _rng.NextDouble() < 0.35 ? 2 : 1;
            for (int i = 0; i < batch; i++) SpawnMeteorStreak(settings, width, height);
            _meteorSpawnTimer = (shower ? Rand(0.18, 0.42) : Rand(0.85, 1.8)) / Math.Clamp(_meteorDensity / 140, 0.35, 2);
            if (_rng.NextDouble() < (shower ? 0.32 : 0.18)) _meteorSpawnTimer = shower ? Rand(0.06, 0.14) : Rand(0.13, 0.28);
        }
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            if (double.IsPositiveInfinity(p.Life))
            {
                double twinkle = 0.5 + 0.5 * Math.Sin(_time * p.PhaseSpeed + p.Phase);
                p.Alpha = p.BaseAlpha * (0.52 + 0.48 * twinkle * twinkle);
                continue;
            }
            p.Life -= dt * speed;
            p.X += p.VX * dt * speed;
            p.Y += p.VY * dt * speed;
            if (p.Life <= 0 || p.X > width + 600 || p.Y > height + 300)
            {
                _particles.RemoveAt(i);
                continue;
            }
            double age = p.MaxLife - p.Life;
            double fadeIn = Math.Clamp(age / 0.14, 0, 1);
            double fadeOut = Math.Clamp(p.Life / 0.38, 0, 1);
            p.Alpha = p.BaseAlpha * fadeIn * fadeOut;
        }
    }

    private void FillLensField(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        _lensDensity = EffectiveDensity(settings);
        if (_lensDensity <= 0) return;
        bool rainbow = _themeKind == ThemeKind.Rainbow;
        IReadOnlyList<SpriteData> sprites = rainbow ? BuiltInSpriteLibrary.GetRainbow(_brightBackdrop) : BuiltInSpriteLibrary.GetBokeh(_brightBackdrop);
        if (sprites.Count == 0) return;
        double screenScale = Math.Clamp(Math.Min(width, height) / 800, 0.65, 1.8);
        if (rainbow)
        {
            double span = Math.Min(width * 1.08, height * 1.95);
            // Secondary reversed-color arc remains faint and sits outside the primary bow.
            if (sprites.Count > 1) AddRainbowArc(sprites[1], width, height, span * 0.59, 0.72, 2.6);
            AddRainbowArc(sprites[0], width, height, span * 0.5, 0.94, 0);
            int sparkles = Math.Clamp((int)Math.Round(_lensDensity * 0.11), 4, 36);
            for (int i = 0; i < sparkles; i++)
            {
                double angle = Rand(0.15, Math.PI - 0.15);
                double drawHeight = span * sprites[0].Height / sprites[0].Width;
                double x = width * 0.5 + Math.Cos(angle) * span * 0.421;
                double y = height * 0.48 + drawHeight * 0.58 - Math.Sin(angle) * drawHeight * 0.903;
                _particles.Add(new Particle
                {
                    X = x, Y = y, VX = x / width, VY = y / height,
                    Size = Rand(0.7, 1.5) * screenScale, Shape = ShapeKind.Sparkle,
                    Color = _theme.Colors[_rng.Next(_theme.Colors.Length)],
                    Phase = Rand(0, Math.PI * 2), PhaseSpeed = Rand(0.25, 0.65),
                    BaseAlpha = Rand(0.35, 0.65), Alpha = 0.5,
                    Life = double.PositiveInfinity, MaxLife = double.PositiveInfinity,
                });
            }
        }
        else
        {
            int count = Math.Clamp((int)Math.Round(_lensDensity * 0.19), 8, 60);
            for (int i = 0; i < count; i++)
            {
                double depth = i / (double)Math.Max(1, count - 1);
                double size = (18 + depth * 57) * screenScale * Rand(0.85, 1.12);
                _particles.Add(new Particle
                {
                    X = Rand(0, width), Y = Rand(0, height), VX = Rand(0.02, 0.98), VY = Rand(0.02, 0.98),
                    Size = size, Shape = ShapeKind.SpriteSoft, Sprite = sprites[i % sprites.Count], Color = 0xFFFFFFFF,
                    Phase = Rand(0, Math.PI * 2), PhaseSpeed = 0.035 + (1 - depth) * 0.045,
                    BaseAlpha = 0.35 + depth * 0.55, Alpha = 0.6,
                    Life = double.PositiveInfinity, MaxLife = double.PositiveInfinity,
                });
            }
        }
    }

    private void AddRainbowArc(SpriteData sprite, double width, double height, double size, double alpha, double phase)
    {
        _particles.Add(new Particle
        {
            X = width * 0.5, Y = height * 0.48, VX = 0.5, VY = 0.48,
            Size = size, Shape = ShapeKind.SpriteSoft, Sprite = sprite, Color = 0xFFFFFFFF,
            BaseAlpha = alpha, Alpha = alpha, Phase = phase, PhaseSpeed = 0.045,
            Life = double.PositiveInfinity, MaxLife = double.PositiveInfinity,
        });
    }

    private void UpdateLensField(double dt, AppSettings settings, double width, double height)
    {
        if (Math.Abs(EffectiveDensity(settings) - _lensDensity) > 0.5)
        {
            FillLensField(settings, width, height);
            return;
        }
        double speed = Math.Clamp(settings.Speed, 0.05, 5);
        bool rainbow = _themeKind == ThemeKind.Rainbow;
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            if (!double.IsPositiveInfinity(p.Life))
            {
                p.Life -= dt;
                if (p.Life <= 0) { _particles.RemoveAt(i); continue; }
                p.X += p.VX * dt; p.Y += p.VY * dt;
                p.Rotation += p.RotationSpeed * dt;
                p.Alpha = p.BaseAlpha * p.Life / p.MaxLife;
                continue;
            }
            double time = _time * p.PhaseSpeed * speed;
            if (rainbow)
            {
                p.X = width * p.VX + Math.Sin(_time * 0.045 * speed) * width * 0.007;
                p.Y = height * p.VY + Math.Sin(_time * 0.032 * speed) * height * 0.008;
                double wave = 0.5 + 0.5 * Math.Sin(time + p.Phase);
                p.Alpha = p.BaseAlpha * (p.Sprite != null ? 0.91 + 0.09 * wave : 0.25 + 0.75 * wave * wave);
            }
            else
            {
                p.X = width * (p.VX + Math.Sin(time + p.Phase) * 0.035);
                p.Y = height * (p.VY + Math.Cos(time * 0.75 + p.Phase) * 0.045);
                p.Alpha = p.BaseAlpha * (0.86 + 0.14 * Math.Sin(time * 1.4 + p.Phase));
            }
        }
    }

    private void FillMatrixField(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        _matrixDensity = EffectiveDensity(settings);
        if (_matrixDensity <= 0) return;
        IReadOnlyList<SpriteData> glyphs = BuiltInSpriteLibrary.GetMatrix(_brightBackdrop);
        if (glyphs.Count == 0) return;
        int maxColumns = Math.Max(6, Math.Min(96, (int)(width / 24)));
        int count = Math.Clamp((int)Math.Round(_matrixDensity * 0.28), 6, maxColumns);
        double screenScale = Math.Clamp(Math.Min(width, height) / 800, 0.65, 1.8);
        for (int i = 0; i < count; i++)
        {
            _particles.Add(new Particle
            {
                X = width * (i + 0.5) / count, Y = Rand(-height * 0.35, height * 1.35),
                Size = Rand(150, 245) * screenScale, Shape = ShapeKind.SpriteSoft,
                Sprite = glyphs[i % glyphs.Count], Color = 0xFFFFFFFF,
                BaseSpeed = Rand(65, 155) * screenScale,
                Phase = Rand(0, glyphs.Count), PhaseSpeed = Rand(1.5, 2.5),
                BaseAlpha = Rand(0.55, 0.95), Alpha = 0.8, PivotX = 0.5, PivotY = 1,
                Life = double.PositiveInfinity, MaxLife = double.PositiveInfinity,
            });
        }
    }

    private void UpdateMatrixField(double dt, AppSettings settings, double width, double height)
    {
        if (Math.Abs(EffectiveDensity(settings) - _matrixDensity) > 0.5)
        {
            FillMatrixField(settings, width, height);
            return;
        }
        IReadOnlyList<SpriteData> glyphs = BuiltInSpriteLibrary.GetMatrix(_brightBackdrop);
        double speed = Math.Clamp(settings.Speed, 0.05, 5);
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            if (!double.IsPositiveInfinity(p.Life))
            {
                p.Life -= dt;
                if (p.Life <= 0) { _particles.RemoveAt(i); continue; }
                p.X += p.VX * dt; p.Y += p.VY * dt;
                p.Alpha = p.BaseAlpha * p.Life / p.MaxLife;
                continue;
            }
            p.Y += p.BaseSpeed * dt * speed;
            if (p.Y - p.Size * 2 > height)
            {
                p.Y = Rand(-height * 0.4, -20);
                p.BaseSpeed = Rand(65, 155) * Math.Clamp(Math.Min(width, height) / 800, 0.65, 1.8);
            }
            if (glyphs.Count > 0) p.Sprite = glyphs[(int)Math.Floor(_time * p.PhaseSpeed + p.Phase) % glyphs.Count];
            p.Alpha = p.BaseAlpha * (0.94 + 0.06 * Math.Sin(_time * 0.8 + p.Phase));
        }
    }

    private void FillInitial(AppSettings settings, double width, double height)
    {
        _particles.Clear();
        if (UsesInkLandscape(settings))
        {
            FillInkLandscape(width, height);
            return;
        }
        if (UsesCloudSea(settings))
        {
            FillCloudSea(width, height);
            return;
        }
        int count = TargetCount(settings);
        for (int i = 0; i < count; i++)
        {
            _particles.Add(CreateParticle(settings, width, height, initial: true));
        }
    }

    private bool UsesCloudSea(AppSettings settings) =>
        _themeKind == ThemeKind.CloudSea && (!settings.UseCustomParticles || _sprites.Count == 0);

    private void FillCloudSea(double width, double height)
    {
        IReadOnlyList<SpriteData> sprites = BuiltInSpriteLibrary.GetMist(_brightBackdrop);
        if (sprites.Count == 0) return;
        double[] heights = { 0.43, 0.64, 0.86 };
        double[] opacity = { 0.38, 0.58, 0.78 };
        // Two overlapping cloud banks per depth layer; shared textures stay cached on the GPU.
        for (int layer = 0; layer < 3; layer++)
        for (int side = 0; side < 2; side++)
        {
            _particles.Add(new Particle
            {
                X = width * (side == 0 ? 0.22 : 0.78),
                Y = height * heights[layer],
                Size = width * (0.43 + layer * 0.035),
                Shape = ShapeKind.SpriteSoft,
                Sprite = sprites[(layer * 2 + side) % sprites.Count],
                Color = 0xFFF2F5FA,
                BaseRotation = side == 0 ? 0.22 : 0.78,
                WobbleAmp = heights[layer] + (side == 0 ? -0.02 : 0.02),
                BaseSpeed = 0.43 + layer * 0.035,
                Phase = layer * 1.7 + side * 2.4,
                PhaseSpeed = 0.035 + layer * 0.018,
                BaseAlpha = opacity[layer],
                Alpha = opacity[layer],
                Life = double.PositiveInfinity,
                MaxLife = double.PositiveInfinity,
            });
        }
    }

    private bool UsesInkLandscape(AppSettings settings) =>
        _themeKind == ThemeKind.Ink && (!settings.UseCustomParticles || _sprites.Count == 0);

    // Three panoramic washes: distant pale mountains, middle ridge and near ink.
    // Store normalized anchors so resize and multi-monitor layouts remain stable.
    private void FillInkLandscape(double width, double height)
    {
        IReadOnlyList<SpriteData> sprites = BuiltInSpriteLibrary.GetInk(_lightBackdrop);
        double[] heights = { 0.63, 0.77, 0.91 };
        double[] alphas = { 0.72, 0.88, 1.0 };
        for (int i = 0; i < Math.Min(3, sprites.Count); i++)
        {
            _particles.Add(new Particle
            {
                X = width * 0.5,
                Y = height * heights[i],
                Size = width * 0.56,
                Shape = ShapeKind.SpriteSoft,
                Sprite = sprites[i],
                Color = 0xFF30372F,
                BaseRotation = 0.5 + (i - 1) * 0.025,
                WobbleAmp = heights[i],
                Phase = i * 2.1,
                PhaseSpeed = 0.025 + i * 0.008,
                BaseAlpha = alphas[i],
                Alpha = alphas[i],
                Life = double.PositiveInfinity,
                MaxLife = double.PositiveInfinity,
            });
        }
    }

    private int TargetCount(AppSettings settings)
    {
        int baseDensity = DensityOverride ?? settings.Density;
        double scaled = baseDensity * _theme.DensityMultiplier * Math.Clamp(DensityScale, 0.1, 2.0);
        return Math.Clamp((int)Math.Round(scaled), 0, 1200);
    }

    private Particle CreateParticle(AppSettings settings, double width, double height, bool initial)
    {
        var theme = _theme;

        double x;
        double y;
        if (initial)
        {
            x = Rand(-20, width + 20);
            y = Rand(-20, height + 20);
        }
        else
        {
            SpawnEdge(settings, width, height, theme, out x, out y);
        }

        bool useSprite = settings.UseCustomParticles && _sprites.Count > 0;
        SpriteData? sprite = useSprite ? _sprites[_rng.Next(_sprites.Count)] : null;
        bool softSprite = false;
        double size;
        if (useSprite)
        {
            size = settings.SpriteSize * 0.5 * Rand(0.8, 1.2);
        }
        else
        {
            IReadOnlyList<SpriteData>? builtIn = theme.BuiltInSprites switch
            {
                BuiltInSpriteSet.Mist => BuiltInSpriteLibrary.GetMist(_brightBackdrop),
                BuiltInSpriteSet.Ink => BuiltInSpriteLibrary.GetInk(_lightBackdrop),
                BuiltInSpriteSet.CyberNeon => BuiltInSpriteLibrary.GetCyberNeon(_brightBackdrop),
                BuiltInSpriteSet.Bubble => BuiltInSpriteLibrary.GetBubble(_brightBackdrop),
                BuiltInSpriteSet.Dandelion => BuiltInSpriteLibrary.GetDandelion(_brightBackdrop),
                BuiltInSpriteSet.Jellyfish => BuiltInSpriteLibrary.GetJellyfish(_brightBackdrop),
                BuiltInSpriteSet.Confetti => BuiltInSpriteLibrary.GetConfetti(_brightBackdrop),
                BuiltInSpriteSet.Streamers => BuiltInSpriteLibrary.GetRibbons(_brightBackdrop),
                BuiltInSpriteSet.NeonRain => BuiltInSpriteLibrary.GetNeonRain(_brightBackdrop),
                BuiltInSpriteSet.Fireworks => BuiltInSpriteLibrary.GetFireworks(_brightBackdrop),
                BuiltInSpriteSet.Feather => BuiltInSpriteLibrary.GetFeathers(_brightBackdrop),
                BuiltInSpriteSet.Snowflakes => BuiltInSpriteLibrary.GetSnowflakes(_brightBackdrop),
                BuiltInSpriteSet.WaterDrop => BuiltInSpriteLibrary.GetWaterDrops(_brightBackdrop),
                BuiltInSpriteSet.IceCrystal => BuiltInSpriteLibrary.GetIceCrystal(_brightBackdrop),
                _ => null,
            };
            if (builtIn != null && builtIn.Count > 0)
            {
                useSprite = true;
                softSprite = true;
                sprite = builtIn[_rng.Next(builtIn.Count)];
                size = Rand(theme.MinSize, theme.MaxSize);
            }
            else
            {
                size = Rand(theme.MinSize, theme.MaxSize);
            }
        }
        ShapeKind shape = useSprite ? (softSprite ? ShapeKind.SpriteSoft : ShapeKind.Sprite) : theme.Shape;

        return new Particle
        {
            X = x,
            Y = y,
            Size = size,
            Color = theme.Colors[_rng.Next(theme.Colors.Length)],
            Shape = shape,
            Sprite = sprite,
            PulseSprite = _themeKind == ThemeKind.Jellyfish && softSprite,
            StableSprite = _themeKind == ThemeKind.IceCrystal && softSprite,
            BaseSpeed = Rand(theme.MinSpeed, theme.MaxSpeed),
            WobbleAmp = Rand(theme.WobbleMin, theme.WobbleMax),
            Phase = Rand(0, Math.PI * 2),
            PhaseSpeed = Rand(theme.WobbleFreqMin, theme.WobbleFreqMax),
            Rotation = theme.FixedRotation ?? Rand(0, Math.PI * 2),
            RotationSpeed = Rand(-theme.RotationSpeed, theme.RotationSpeed),
            BaseAlpha = Rand(theme.AlphaMin, theme.AlphaMax),
            Alpha = 1,
            Life = double.PositiveInfinity,
            MaxLife = double.PositiveInfinity,
        };
    }

    private void SpawnEdge(AppSettings settings, double width, double height, ThemeDefinition theme,
        out double x, out double y)
    {
        const double margin = 40;
        if (_themeKind == ThemeKind.WaterDrop)
        {
            x = Rand(0, width);
            y = -80;
            return;
        }


        if (theme.Motion == MotionMode.Drift || theme.Motion == MotionMode.Vortex ||
            theme.Motion == MotionMode.Mist)
        {
            x = Rand(0, width);
            y = Rand(0, height);
            return;
        }

        double angle = settings.WindAngle * Math.PI / 180.0;
        double dx = Math.Sin(angle);
        double dy = Math.Cos(angle);

        if (theme.Motion == MotionMode.Rise)
        {
            dx = -dx;
            dy = -dy;
        }

        double horizontal = Math.Abs(dx);
        double vertical = Math.Abs(dy);

        // 按两侧的"进入通量"分配出生边:
        // 只要存在水平风,就有一部分粒子从迎风侧进入,避免斜风时
        // 下风侧的底部/顶部角落长期没有粒子(例如 15° 风时左下角没雨)。
        double horizontalFlux = horizontal * height;
        double verticalFlux = vertical * width;
        double sideProbability = horizontalFlux + verticalFlux > 0
            ? horizontalFlux / (horizontalFlux + verticalFlux)
            : 0;

        if (_rng.NextDouble() < sideProbability)
        {
            x = dx > 0 ? -margin : width + margin;
            y = Rand(0, height);
        }
        else
        {
            x = Rand(0, width);
            y = dy >= 0 ? -margin : height + margin;
        }
    }

    private void EnsurePopulation(double dt, AppSettings settings, double width, double height)
    {
        if (UsesInkLandscape(settings) || UsesCloudSea(settings)) return;
        int target = TargetCount(settings);
        int deficit = target - _particles.Count;
        if (deficit <= 0) return;

        // 每帧最多补一批,避免卡顿;初始填充由 FillInitial 完成。
        // 蒲公英被吹散后放慢补充速度,让新种子慢慢飘回来。
        double refillRate = _themeKind == ThemeKind.Dandelion ? 0.4 : 2.0;
        int burst = Math.Max(1, (int)Math.Ceiling(target * refillRate * dt));
        int spawn = Math.Min(deficit, burst);
        for (int i = 0; i < spawn; i++)
        {
            _particles.Add(CreateParticle(settings, width, height, initial: false));
        }
    }

    private void UpdateAmbient(double dt, AppSettings settings, double width, double height)
    {
        double angle = settings.WindAngle * Math.PI / 180.0;
        double dirX = Math.Sin(angle);
        double dirY = Math.Cos(angle);
        double speedMul = Math.Clamp(settings.Speed, 0.05, 5.0);
        const double margin = 120;

        double sizeScaleSetting = Math.Max(0.1, settings.SizeScale);
        bool swirlTheme = _themeKind == ThemeKind.Snow || _themeKind == ThemeKind.Snowflakes || _themeKind == ThemeKind.Leaf ||
                          _themeKind == ThemeKind.Sakura;

        // 细雨:光标附近随机落下雨点,荡起小涟漪
        if ((_themeKind == ThemeKind.Rain || _themeKind == ThemeKind.NeonRain) && _cursor.Valid)
        {
            _rainRippleTimer -= dt;
            if (_rainRippleTimer <= 0)
            {
                _rainRippleTimer = Rand(0.22, 0.55);
                double ringAngle = Rand(0, Math.PI * 2);
                double ringDist = Rand(6, 82);
                SpawnWaterRippleAt(
                    _cursor.X + Math.Cos(ringAngle) * ringDist,
                    _cursor.Y + Math.Sin(ringAngle) * ringDist,
                    Rand(11, 26), Rand(0.65, 1.0), Rand(0.55, 0.8));
            }
        }

        // 赛博霓虹:节拍触发时切换灯管颜色,并偶尔跳出电火花
        if (_themeKind == ThemeKind.CyberNeon)
        {
            if (_neonBeatPulse)
            {
                _neonBeatPulse = false;
                IReadOnlyList<SpriteData> neonSprites = BuiltInSpriteLibrary.GetCyberNeon(_brightBackdrop);
                if (neonSprites.Count > 1)
                {
                    for (int i = 0; i < _particles.Count; i++)
                    {
                        Particle p = _particles[i];
                        if (p.Shape != ShapeKind.SpriteSoft || p.Sprite == null) continue;
                        if (_rng.NextDouble() > 0.65) continue;
                        int idx = -1;
                        for (int k = 0; k < neonSprites.Count; k++)
                        {
                            if (ReferenceEquals(neonSprites[k], p.Sprite))
                            {
                                idx = k;
                                break;
                            }
                        }

                        if (idx >= 0)
                        {
                            int step = 1 + _rng.Next(0, Math.Max(1, neonSprites.Count - 1));
                            p.Sprite = neonSprites[(idx + step) % neonSprites.Count];
                        }
                    }
                }
            }

            _neonSparkTimer -= dt;
            if (_neonSparkTimer <= 0)
            {
                _neonSparkTimer = Rand(0.6, 2.0);
                int tubeCount = 0;
                for (int i = 0; i < _particles.Count; i++)
                {
                    if (_particles[i].Shape == ShapeKind.SpriteSoft && _particles[i].Sprite != null) tubeCount++;
                }

                if (tubeCount > 0)
                {
                    int pick = _rng.Next(tubeCount);
                    Particle tube = _particles[0];
                    for (int i = 0; i < _particles.Count; i++)
                    {
                        Particle c = _particles[i];
                        if (c.Shape != ShapeKind.SpriteSoft || c.Sprite == null) continue;
                        if (pick-- == 0)
                        {
                            tube = c;
                            break;
                        }
                    }

                    double sparkLife = Rand(0.12, 0.24);
                    _particles.Add(new Particle
                    {
                        X = tube.X + Rand(-0.75, 0.75) * tube.Size * sizeScaleSetting,
                        Y = tube.Y + Rand(-0.25, 0.25) * tube.Size * sizeScaleSetting * 0.35,
                        Size = Rand(2.2, 4.6),
                        Color = 0xFFFFFFFF,
                        Shape = ShapeKind.Glow,
                        BaseAlpha = 0.9,
                        Alpha = 0.9,
                        Life = sparkLife,
                        MaxLife = sparkLife,
                        Rotation = 0,
                        RotationSpeed = 0,
                    });
                }
            }
        }

        // 蒲公英:鼠标快速划过时带起一阵风
        bool dandelionSwipe = false;
        if (_themeKind == ThemeKind.Dandelion && _cursor.Valid && _dandelionSwipeCooldown <= 0)
        {
            double cs2 = _cursorVX * _cursorVX + _cursorVY * _cursorVY;
            if (cs2 > 620.0 * 620.0)
            {
                dandelionSwipe = true;
                _dandelionSwipeCooldown = 0.10;
            }
        }

        if (_dandelionSwipeCooldown > 0)
        {
            _dandelionSwipeCooldown -= dt;
        }

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];

            // 闪电/闪光/水滴等限时粒子:原地淡出,不做常规运动
            if (!double.IsPositiveInfinity(p.Life))
            {
                p.Life -= dt;
                if (p.Life <= 0)
                {
                    _particles.RemoveAt(i);
                    continue;
                }

                double progress = 1.0 - p.Life / p.MaxLife;
                p.Rotation += p.RotationSpeed * dt;

                // 水墨滴落:先快速晕开,随后缓慢扩散并淡去
                if (_themeKind == ThemeKind.Ink && p.Shape == ShapeKind.SpriteSoft)
                {
                    double eased = 1.0 - Math.Pow(1.0 - progress, 2.4);
                    p.Size = 2.0 + (p.BaseSpeed - 2.0) * eased;
                    double fadeIn = Math.Min(1.0, progress * 14.0);
                    double fadeOut = Math.Pow(1.0 - progress, 0.85);
                    p.Alpha = p.BaseAlpha * fadeIn * fadeOut;
                    continue;
                }

                p.Alpha = p.BaseAlpha * (p.Life / p.MaxLife);

                if ((p.Shape == ShapeKind.Ring || p.Shape == ShapeKind.SpriteSoft) && p.BaseSpeed > 0)
                {
                    p.Size = 2.0 + (p.BaseSpeed - 2.0) * progress;
                }

                continue;
            }

            if (UsesCloudSea(settings) && p.Shape == ShapeKind.SpriteSoft)
            {
                double cloudTime = _time * p.PhaseSpeed * speedMul;
                p.X = width * p.BaseRotation + Math.Sin(cloudTime + p.Phase) * width * 0.045;
                p.Y = height * p.WobbleAmp + Math.Sin(cloudTime * 1.3 + p.Phase) * height * 0.012;
                p.Size = width * p.BaseSpeed;
                p.Alpha = Math.Clamp(p.BaseAlpha * (0.93 + 0.07 * Math.Sin(cloudTime * 0.8 + p.Phase)) * Math.Clamp((DensityOverride ?? settings.Density) * DensityScale / 140.0, 0, 1.5), 0, 1);
                continue;
            }

            if (UsesInkLandscape(settings) && p.Shape == ShapeKind.SpriteSoft)
            {
                double inkTime = _time * p.PhaseSpeed * speedMul;
                // Restrained parallax keeps the landscape composed, with no wrapping blobs.
                p.X = width * p.BaseRotation + Math.Sin(inkTime + p.Phase) * width * 0.012;
                p.Y = height * p.WobbleAmp + Math.Sin(inkTime * 0.73 + p.Phase) * height * 0.004;
                p.Size = width * 0.56;
                p.Alpha = Math.Clamp(p.BaseAlpha * (0.95 + 0.05 * Math.Sin(inkTime + p.Phase)) * Math.Clamp((DensityOverride ?? settings.Density) * DensityScale / 140.0, 0.0, 1.5), 0, 1);
                continue;
            }

            double speed = p.BaseSpeed * speedMul * (1.0 + 0.30 * _bassLevel);
            double wobble = Math.Sin(_time * p.PhaseSpeed + p.Phase) * p.WobbleAmp * speedMul;
            double perpX = -dirY;
            double perpY = dirX;

            switch (_theme.Motion)
            {
                case MotionMode.Rise:
                    p.VX = -dirX * speed + perpX * wobble;
                    p.VY = -dirY * speed + perpY * wobble;
                    if (p.PulseSprite) p.VY *= 0.85 - 0.35 * Math.Sin(_time * 0.9 + p.Phase);
                    break;

                case MotionMode.Drift:
                    double wanderAngle = _time * p.PhaseSpeed * 0.6 + p.Phase;
                    p.VX = Math.Cos(wanderAngle) * speed + dirX * 6.0;
                    p.VY = Math.Sin(wanderAngle) * speed + dirY * 6.0;
                    if (_themeKind == ThemeKind.Dandelion && p.Shape == ShapeKind.SpriteSoft)
                    {
                        p.VX = dirX * speed * 0.8 + Math.Sin(_time * 0.2 + p.Phase) * p.WobbleAmp;
                        p.VY = speed * 0.28 + Math.Cos(_time * 0.25 + p.Phase) * 1.4;
                    }
                    break;

                case MotionMode.Mist:
                    // 顺着风向一致地缓慢水平漂移,叠加轻微的上下起伏,像薄雾缓缓流过桌面
                    double windSign = dirX >= 0 ? 1.0 : -1.0;
                    double gust = 0.85 + 0.15 * Math.Sin(_time * p.PhaseSpeed * 0.7 + p.Phase * 1.7);
                    p.VX = windSign * speed * gust * (1.0 + 0.25 * _bassLevel);
                    p.VY = Math.Sin(_time * p.PhaseSpeed + p.Phase) * p.WobbleAmp + dirY * 1.5;
                    break;

                case MotionMode.Vortex:
                    double orbitX = p.X - width * 0.5;
                    double orbitY = p.Y - height * 0.5;
                    double orbitDistance = Math.Sqrt(orbitX * orbitX + orbitY * orbitY);
                    double vortexSpeed = speed * (1.0 + 2.6 * _vortexBoost) * (1.0 + 0.9 * _bassLevel);
                    if (orbitDistance < 1.0)
                    {
                        p.VX = vortexSpeed;
                        p.VY = 0;
                    }
                    else
                    {
                        double nx = orbitX / orbitDistance;
                        double ny = orbitY / orbitDistance;
                        double radial = (p.WobbleAmp - orbitDistance) * 1.2;
                        p.VX = -ny * vortexSpeed + nx * radial;
                        p.VY = nx * vortexSpeed + ny * radial;
                    }

                    break;

                default:
                    p.VX = dirX * speed + perpX * wobble;
                    p.VY = dirY * speed + perpY * wobble;
                    break;
            }

            if (_themeKind == ThemeKind.WaterDrop)
            {
                // Round water beads glide continuously with gentle acceleration.
                // Keep gravity vertical regardless of the wind direction.
                double slip = 0.5 + 0.5 * Math.Sin(_time * 0.65 + p.Phase);
                p.VX = Math.Sin(_time * p.PhaseSpeed + p.Phase) * p.WobbleAmp * speedMul * (0.5 + 0.5 * slip);
                p.VY = speed * (0.72 + 0.56 * slip);
                p.Rotation = 0;
            }

            if (_cursor.Valid)
            {
                double cvx = _cursorVX;
                double cvy = _cursorVY;

                // 飘雪 / 落叶 / 樱花:按住左键拖拽时卷起小旋风
                if (swirlTheme && CursorDown)
                {
                    double sdx = p.X - _cursor.X;
                    double sdy = p.Y - _cursor.Y;
                    const double swirlRadius = 155.0;
                    double sd2 = sdx * sdx + sdy * sdy;
                    if (sd2 < swirlRadius * swirlRadius)
                    {
                        double sd = Math.Sqrt(sd2) + 0.01;
                        double sf = 1.0 - sd / swirlRadius;
                        sf *= sf;
                        double tx = -sdy / sd;
                        double ty = sdx / sd;
                        double swirlSpeed = 340.0 * sf;
                        double pull = 70.0 * sf;
                        p.VX += tx * swirlSpeed - sdx / sd * pull + cvx * sf * 0.55;
                        p.VY += ty * swirlSpeed - sdy / sd * pull + cvy * sf * 0.55;
                    }
                }

                // 蒲公英:快速划过时把附近绒毛吹散
                if (dandelionSwipe)
                {
                    double sdx = p.X - _cursor.X;
                    double sdy = p.Y - _cursor.Y;
                    const double swipeRadius = 115.0;
                    double sd2 = sdx * sdx + sdy * sdy;
                    if (sd2 < swipeRadius * swipeRadius)
                    {
                        double sd = Math.Sqrt(sd2) + 0.01;
                        double sf = 1.0 - sd / swipeRadius;
                        sf *= sf;
                        p.ImpulseX += _cursorVX * sf * 0.32 + sdx / sd * sf * 150.0;
                        p.ImpulseY += _cursorVY * sf * 0.32 + sdy / sd * sf * 150.0;
                    }
                }

                // 气泡:拖拽时绕开光标
            }

            // 蒲公英被吹散后的冲量:逐渐衰减,粒子慢慢飘回
            if (p.ImpulseX != 0 || p.ImpulseY != 0)
            {
                p.VX += p.ImpulseX;
                p.VY += p.ImpulseY;
                double impulseDecay = Math.Exp(-dt * 1.15);
                p.ImpulseX *= impulseDecay;
                p.ImpulseY *= impulseDecay;
                if (Math.Abs(p.ImpulseX) < 1.0) p.ImpulseX = 0;
                if (Math.Abs(p.ImpulseY) < 1.0) p.ImpulseY = 0;
            }

            p.X += p.VX * dt;
            p.Y += p.VY * dt;
            p.Rotation += p.RotationSpeed * dt;
            p.Flap = 0.25 + 0.75 * Math.Abs(Math.Sin(_time * 7.0 + p.Phase));
            if (p.PulseSprite)
            {
                p.Flap = 0.90 + 0.10 * Math.Sin(_time * 0.9 + p.Phase);
                p.Rotation = Math.Sin(_time * 0.35 + p.Phase) * 0.07;
            }
            else if (_themeKind == ThemeKind.Dandelion && p.Shape == ShapeKind.SpriteSoft)
            {
                p.Rotation = Math.Sin(_time * 0.35 + p.Phase) * 0.20 + Math.Clamp(p.ImpulseX * 0.0008, -0.35, 0.35);
            }
            else if (_themeKind == ThemeKind.Feather && p.Shape == ShapeKind.SpriteSoft)
            {
                p.Rotation = -0.15 + Math.Sin(_time * 0.4 + p.Phase) * 0.48;
            }
            else if (_themeKind == ThemeKind.NeonRain && p.Shape == ShapeKind.SpriteSoft)
            {
                p.Rotation = Math.Atan2(p.VY, p.VX) - Math.PI / 2;
            }

            // 按住左键拖拽:把大团雾气/水墨拨开
            if (p.Shape == ShapeKind.Butterfly && Math.Abs(p.VX) + Math.Abs(p.VY) > 0.1)
            {
                p.Rotation = Math.Atan2(p.VY, p.VX) - Math.PI / 2.0;
            }

            if (_theme.Blink)
            {
                double blink = 0.5 + 0.5 * Math.Sin(_time * p.PhaseSpeed * 1.8 + p.Phase);
                p.Alpha = p.BaseAlpha * (0.18 + 0.82 * blink);
            }
            else
            {
                p.Alpha = p.BaseAlpha;
            }

            if (_themeKind == ThemeKind.CyberNeon)
            {
                // 灯管偶尔轻微闪烁;音乐节拍时整体提亮
                double gate = Math.Sin(_time * 0.62 + p.Phase * 3.1) + Math.Sin(_time * 1.83 + p.Phase * 7.7);
                double flicker = 1.0;
                if (gate > 1.52)
                {
                    flicker = 0.35 + 0.45 * (0.5 + 0.5 * Math.Sin(_time * 43.0 + p.Phase * 11.0));
                }

                p.Alpha *= flicker * (1.0 + 0.45 * _neonBeat);
                if (p.Alpha > 1.0) p.Alpha = 1.0;
            }

            if (_theme.Motion == MotionMode.Mist)
            {
                // 大尺寸贴图(雾/水墨)在屏幕外回绕:贴图四边透明,回绕点完全不可见
                double halfW = Math.Max(4.0, p.Size * Math.Clamp(settings.SizeScale, 0.1, 4.0) * 1.3);
                double halfH = halfW;
                double minX = -halfW;
                double maxX = width + halfW;
                double minY = -halfH;
                double maxY = height + halfH;
                double spanX = maxX - minX;
                double spanY = maxY - minY;
                if (p.X < minX) p.X += spanX;
                else if (p.X > maxX) p.X -= spanX;
                if (p.Y < minY) p.Y += spanY;
                else if (p.Y > maxY) p.Y -= spanY;
            }
            else if (p.X < -margin || p.X > width + margin || p.Y < -margin || p.Y > height + margin)
            {
                if (p.StableSprite)
                {
                    // Keep each ice crystal in its visual slot. Removing one would
                    // rebind all subsequent GPU visuals, even though their textures are unchanged.
                    SpawnEdge(settings, width, height, _theme, out double spawnX, out double spawnY);
                    p.X = spawnX; p.Y = spawnY;
                }
                else _particles.RemoveAt(i);
            }
        }
    }

    private void UpdateFireworks(double dt, AppSettings settings, double width, double height)
    {
        dt *= Math.Clamp(settings.Speed, .2, 3);
        double drag = Math.Pow(0.35, dt);

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.Life -= dt;

            if (p.Life <= 0)
            {
                _particles.RemoveAt(i);
                continue;
            }

            double lifeT = p.Life / p.MaxLife;
            bool spriteSpark = p.Shape == ShapeKind.SpriteSoft;
            p.Alpha = spriteSpark ? p.BaseAlpha * Math.Pow(lifeT, 1.2) : p.BaseAlpha * lifeT;

            // 花心的大闪光:原地轻微放大淡出,不受重力影响
            if (spriteSpark && p.Size > 20.0)
            {
                p.Rotation += 0.8 * dt;
                p.Size += 36.0 * dt;
                p.Flap = 1.0;
                continue;
            }

            p.VX *= drag;
            p.VY *= drag;
            p.VY += 90.0 * dt;
            p.X += p.VX * dt;
            p.Y += p.VY * dt;
            p.Rotation += p.RotationSpeed * dt;
            p.Flap = 1.0;

            if (p.X < -120 || p.X > width + 120 || p.Y < -120 || p.Y > height + 120)
            {
                _particles.RemoveAt(i);
            }
        }

        _fireworkTimer -= dt;
        if (_fireworkTimer <= 0)
        {
            SpawnFirework(settings, width, height);
            _fireworkTimer = Rand(0.65, 1.5);
        }
    }

    private void UpdateStorm(double dt, double width, double height)
    {
        _stormTimer -= dt;
        if (_stormTimer > 0) return;

        _stormTimer = Rand(2.2, 4.5);

        double x = Rand(width * 0.12, width * 0.88);
        double length = Rand(height * 0.55, height * 0.9);
        const double boltLife = 0.32;

        _particles.Add(new Particle
        {
            X = x,
            Y = -20,
            Size = length,
            Color = 0xFFF2F7FF,
            Shape = ShapeKind.Bolt,
            BaseAlpha = 1,
            Alpha = 1,
            Life = boltLife,
            MaxLife = boltLife,
            Phase = Rand(0, Math.PI * 2),
            RotationSpeed = 0,
            Flap = 1,
        });

        const double flashLife = 0.16;
        _particles.Add(new Particle
        {
            X = x,
            Y = Rand(height * 0.25, height * 0.55),
            Size = 120,
            Color = 0xFFFFFFFF,
            Shape = ShapeKind.Glow,
            BaseAlpha = 0.5,
            Alpha = 1,
            Life = flashLife,
            MaxLife = flashLife,
            Phase = 0,
            Flap = 1,
        });
    }

    private void UpdateRipples(double dt, AppSettings settings, double width, double height)
    {
        dt *= Math.Clamp(settings.Speed, .2, 3);
        _rippleTimer -= dt;
        if (_rippleTimer <= 0)
        {
            int count = 1 + Math.Clamp(TargetCount(settings) / 280, 0, 1);
            for (int i = 0; i < count; i++)
            {
                SpawnRipple(width, height);
            }

            _rippleTimer = Rand(0.65, 1.15);
        }

        // 光标划过水面时,在光标处荡开较小的水波
        _rippleCursorCooldown -= dt;
        if (_cursor.Valid)
        {
            if (!_hasRippleCursor)
            {
                _rippleCursorX = _cursor.X;
                _rippleCursorY = _cursor.Y;
                _hasRippleCursor = true;
            }
            else
            {
                double cdx = _cursor.X - _rippleCursorX;
                double cdy = _cursor.Y - _rippleCursorY;
                if (cdx * cdx + cdy * cdy > 40.0 * 40.0 && _rippleCursorCooldown <= 0)
                {
                    double cursorRadius = Rand(_theme.MinSize * 0.5, _theme.MaxSize * 0.68);
                    SpawnRippleAt(_cursor.X, _cursor.Y, cursorRadius, Rand(1.8, 2.5), Rand(0.55, 0.85));
                    _rippleCursorX = _cursor.X;
                    _rippleCursorY = _cursor.Y;
                    _rippleCursorCooldown = 0.13;
                }
            }
        }
        else
        {
            _hasRippleCursor = false;
        }

        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.Life -= dt;

            if (p.Life <= 0)
            {
                _particles.RemoveAt(i);
                continue;
            }

            double progress = 1 - p.Life / p.MaxLife;
            p.Rotation = 0;

            if (p.Shape == ShapeKind.SpriteSoft)
            {
                // 水波贴图:先快后慢向外扩散,淡入后缓缓淡出
                double eased = 1 - Math.Pow(1 - progress, 1.45);
                p.Size = 8.0 + (p.BaseSpeed - 8.0) * eased;
                double fadeIn = Math.Clamp(progress / 0.16, 0.0, 1.0);
                fadeIn = fadeIn * fadeIn * (3 - 2 * fadeIn);
                double fadeOut = Math.Pow(1 - progress, 1.15);
                p.Alpha = p.BaseAlpha * fadeIn * fadeOut;
            }
            else
            {
                p.Size = 1.5 + (p.BaseSpeed - 1.5) * progress;
                p.Alpha = p.BaseAlpha * (1 - progress) * (1 - progress);
            }
        }
    }

    private void SpawnRipple(double width, double height)
    {
        SpawnRippleAt(
            Rand(width * 0.05, width * 0.95),
            Rand(height * 0.05, height * 0.95),
            Rand(_theme.MinSize, _theme.MaxSize),
            Rand(2.7, 4.0),
            Rand(_theme.AlphaMin, _theme.AlphaMax));
    }

    private void SpawnRippleAt(double x, double y, double maxRadius, double life, double baseAlpha)
    {
        uint color = _theme.Colors[_rng.Next(_theme.Colors.Length)];

        IReadOnlyList<SpriteData> sprites = BuiltInSpriteLibrary.GetWaterRipples(_brightBackdrop);
        if (sprites.Count > 0)
        {
            // 贴图外圈亮环位于半径的 80%,换算到目标可见半径
            _particles.Add(new Particle
            {
                X = x,
                Y = y,
                Size = 8.0,
                BaseSpeed = maxRadius / 0.8,
                Color = color,
                Shape = ShapeKind.SpriteSoft,
                Sprite = sprites[_rng.Next(sprites.Count)],
                BaseAlpha = baseAlpha,
                Alpha = 1,
                Life = life,
                MaxLife = life,
                Rotation = 0,
            });
            return;
        }

        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = 1.5,
            BaseSpeed = maxRadius,
            Color = color,
            Shape = ShapeKind.Ring,
            BaseAlpha = baseAlpha,
            Alpha = 1,
            Life = life,
            MaxLife = life,
            Rotation = 0,
        });
    }

    private void SpawnFirework(AppSettings settings, double width, double height)
    {
        double centerX = Rand(width * 0.15, width * 0.85);
        double centerY = Rand(height * 0.15, height * 0.55);
        SpawnFireworkAt(centerX, centerY, settings);
    }

    private void SpawnFireworkAt(double centerX, double centerY, AppSettings settings)
    {
        const int maxActiveSparks = 144;
        const int maxActiveFlashes = 2;
        const int minimumBurstSparks = 12;

        int activeFlashes = 0;
        foreach (Particle particle in _particles)
        {
            if (particle.Shape == ShapeKind.SpriteSoft && particle.Size > 20)
                activeFlashes++;
        }

        int requestedSparks = Math.Clamp(TargetCount(settings) / 3, 16, 80);
        int availableSparks = maxActiveSparks - (_particles.Count - activeFlashes);
        // Keep existing bursts alive. Under load, spread fewer new sparks evenly around the circle.
        int count = Math.Min(requestedSparks, availableSparks);
        if (count < minimumBurstSparks) return;

        int colorCount = _theme.Colors.Length;
        int primaryIndex = _rng.Next(colorCount);
        int secondaryIndex = _rng.Next(colorCount);
        uint primary = _theme.Colors[primaryIndex];
        uint secondary = _theme.Colors[secondaryIndex];

        IReadOnlyList<SpriteData> sprites = BuiltInSpriteLibrary.GetFireworks(_brightBackdrop);
        bool useSprites = sprites.Count > 0;

        // 花心的大闪光占用较多像素，限制同一时刻叠加的闪光数。
        if (useSprites && activeFlashes < maxActiveFlashes)
        {
            const double flashLife = 0.45;
            _particles.Add(new Particle
            {
                X = centerX,
                Y = centerY,
                Size = Rand(46, 70),
                Color = primary,
                Shape = ShapeKind.SpriteSoft,
                Sprite = sprites[primaryIndex % sprites.Count],
                BaseAlpha = 0.88,
                Alpha = 1,
                Life = flashLife,
                MaxLife = flashLife,
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = 2,
                Rotation = Rand(0, Math.PI * 2),
                RotationSpeed = 0,
                Flap = 1,
            });
        }

        for (int i = 0; i < count; i++)
        {
            double angle = i * Math.PI * 2.0 / count + Rand(-0.06, 0.06);
            double speed = Rand(60, 240);
            double life = Rand(1.0, 2.0);
            int colorIndex = _rng.NextDouble() < 0.75 ? primaryIndex : secondaryIndex;
            uint color = colorIndex == primaryIndex ? primary : secondary;
            double size = useSprites ? Rand(_theme.MinSize, _theme.MaxSize) : Rand(1.2, 3.0);

            _particles.Add(new Particle
            {
                X = centerX,
                Y = centerY,
                VX = Math.Cos(angle) * speed,
                VY = Math.Sin(angle) * speed,
                Size = size,
                Color = color,
                Shape = useSprites ? ShapeKind.SpriteSoft : _theme.Shape,
                Sprite = useSprites ? sprites[colorIndex % sprites.Count] : null,
                BaseAlpha = 1,
                Alpha = 1,
                Life = life,
                MaxLife = life,
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(1, 3),
                Rotation = Rand(0, Math.PI * 2),
                RotationSpeed = useSprites ? Rand(-3.2, 3.2) : Rand(-6, 6),
                Flap = 1,
            });
        }
    }

    /// <summary>
    /// 主题专属点击互动:气泡戳破、蒲公英吹散、星河点亮、烟花直放。
    /// 独立于通用点击特效开关。
    /// </summary>
    public void HandleThemeClick(CursorInfo cursor, AppSettings settings)
    {
        cursor = Glimmer.Rendering.ThemeLayoutProjection.Unproject(settings.Layout, cursor, _lastWidth, _lastHeight);
        if (!cursor.Valid) return;

        switch (_themeKind)
        {
            case ThemeKind.Bubble:
                PopBubblesAt(cursor.X, cursor.Y, settings);
                break;
            case ThemeKind.Dandelion:
                BlowDandelionsAt(cursor.X, cursor.Y, settings);
                break;
            case ThemeKind.Galaxy:
                LightGalaxyStarAt(cursor.X, cursor.Y);
                break;
            case ThemeKind.Fireworks:
                SpawnFireworkAt(cursor.X, cursor.Y, settings);
                break;
            case ThemeKind.Ink:
                SpawnInkDropAt(cursor.X, cursor.Y, settings);
                break;
            case ThemeKind.Thunderstorm:
                SpawnLightningAt(cursor.X, cursor.Y);
                break;
            case ThemeKind.Snow:
            case ThemeKind.Snowflakes:
            case ThemeKind.Leaf:
            case ThemeKind.Sakura:
                BurstParticlesAt(cursor.X, cursor.Y);
                break;
            case ThemeKind.Vortex:
            case ThemeKind.StarTrails:
                TriggerVortexBoost(cursor.X, cursor.Y);
                break;
            case ThemeKind.Aurora:
                LightFieldStarAt(cursor.X, cursor.Y, nebula: false);
                break;
            case ThemeKind.Nebula:
                LightFieldStarAt(cursor.X, cursor.Y, nebula: true);
                break;
            case ThemeKind.GodRays:
                TriggerRayFlash(cursor.X, cursor.Y);
                break;
        }
    }

    private void SpawnWaterRippleAt(double x, double y, double maxRadius, double life, double baseAlpha)
    {
        IReadOnlyList<SpriteData> sprites = BuiltInSpriteLibrary.GetRipples(_brightBackdrop);
        if (sprites.Count > 0)
        {
            _particles.Add(new Particle
            {
                X = x,
                Y = y,
                Size = 2.0,
                BaseSpeed = maxRadius / 0.8,
                Color = 0xFFD8F2FF,
                Shape = ShapeKind.SpriteSoft,
                Sprite = sprites[_rng.Next(sprites.Count)],
                BaseAlpha = baseAlpha,
                Alpha = baseAlpha,
                Life = life,
                MaxLife = life,
                Rotation = 0,
            });
            return;
        }

        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = 2.0,
            BaseSpeed = maxRadius,
            Color = 0xFFD8F2FF,
            Shape = ShapeKind.Ring,
            BaseAlpha = baseAlpha,
            Alpha = baseAlpha,
            Life = life,
            MaxLife = life,
            Rotation = 0,
        });
    }

    private void SpawnInkDropAt(double x, double y, AppSettings settings)
    {
        IReadOnlyList<SpriteData> inks = BuiltInSpriteLibrary.GetInk(_lightBackdrop);
        if (inks.Count == 0) return;

        double targetSize = Rand(58, 108);
        double life = Rand(4.0, 6.0);
        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = 2.0,
            BaseSpeed = targetSize,
            Color = 0xFF202228,
            Shape = ShapeKind.SpriteSoft,
            Sprite = inks[inks.Count > 3 ? _rng.Next(3, inks.Count) : _rng.Next(inks.Count)],
            BaseAlpha = Rand(0.8, 1.0),
            Alpha = 1.0,
            Life = life,
            MaxLife = life,
            Rotation = 0,
            RotationSpeed = 0,
        });
    }

    private void SpawnLightningAt(double x, double clickY)
    {
        double screenHeight = Math.Max(160.0, _lastHeight);
        double topY = -20.0;
        double length = Math.Max(180.0, Math.Min(screenHeight * 0.95, clickY - topY + 30.0));

        const double boltLife = 0.34;
        _particles.Add(new Particle
        {
            X = x,
            Y = topY,
            Size = length,
            Color = 0xFFF2F7FF,
            Shape = ShapeKind.Bolt,
            BaseAlpha = 1,
            Alpha = 1,
            Life = boltLife,
            MaxLife = boltLife,
            Phase = Rand(0, Math.PI * 2),
            RotationSpeed = 0,
            Flap = 1,
        });

        // 落点闪光
        const double flashLife = 0.24;
        _particles.Add(new Particle
        {
            X = x,
            Y = Math.Min(clickY + 20.0, screenHeight - 10.0),
            Size = 95,
            Color = 0xFFFFFFFF,
            Shape = ShapeKind.Glow,
            BaseAlpha = 0.65,
            Alpha = 0.65,
            Life = flashLife,
            MaxLife = flashLife,
        });

        // 落点溅起的火花
        for (int i = 0; i < 8; i++)
        {
            double angle = Rand(0, Math.PI * 2);
            double speed = Rand(60, 170);
            double sparkLife = Rand(0.25, 0.5);
            _trails.Add(new Particle
            {
                X = x,
                Y = clickY,
                VX = Math.Cos(angle) * speed,
                VY = Math.Sin(angle) * speed - 30,
                Size = Rand(1.2, 2.6),
                Color = 0xFFDCEBFF,
                Shape = ShapeKind.Glow,
                BaseAlpha = Rand(0.6, 0.9),
                Alpha = 1,
                Life = sparkLife,
                MaxLife = sparkLife,
                IsTrail = true,
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(1, 3),
            });
        }

        if (_trails.Count > 900)
        {
            _trails.RemoveRange(0, _trails.Count - 900);
        }
    }

    private void BurstParticlesAt(double x, double y)
    {
        const double radius = 210.0;
        for (int i = 0; i < _particles.Count; i++)
        {
            Particle p = _particles[i];
            if (!double.IsPositiveInfinity(p.Life)) continue;

            double dx = p.X - x;
            double dy = p.Y - y;
            double d2 = dx * dx + dy * dy;
            if (d2 > radius * radius) continue;

            double d = Math.Sqrt(d2) + 0.01;
            double f = 1.0 - d / radius;
            f *= f;
            double angle = Math.Atan2(dy, dx) + Rand(-0.4, 0.4);
            double power = Rand(280, 460) * f;
            p.ImpulseX += Math.Cos(angle) * power;
            p.ImpulseY += Math.Sin(angle) * power - Rand(30, 90) * f;
            p.RotationSpeed += Rand(-5, 5) * f;
        }

        // 向四周散开的轻光点
        for (int k = 0; k < 8; k++)
        {
            double angle = k * Math.PI * 2.0 / 8 + Rand(-0.2, 0.2);
            double speed = Rand(90, 190);
            double life = Rand(0.4, 0.7);
            uint color = _theme.Colors[_rng.Next(_theme.Colors.Length)];
            _trails.Add(new Particle
            {
                X = x,
                Y = y,
                VX = Math.Cos(angle) * speed,
                VY = Math.Sin(angle) * speed,
                Size = Rand(1.5, 3.2),
                Color = color,
                Shape = ShapeKind.Glow,
                BaseAlpha = Rand(0.5, 0.85),
                Alpha = 1,
                Life = life,
                MaxLife = life,
                IsTrail = true,
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(1, 3),
            });
        }

        if (_trails.Count > 900)
        {
            _trails.RemoveRange(0, _trails.Count - 900);
        }
    }

    private void TriggerVortexBoost(double x, double y)
    {
        _vortexBoost = Math.Min(1.6, _vortexBoost + 1.0);
        const double life = 0.55;
        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = Rand(18, 26),
            Color = 0xFFDCE8FF,
            Shape = ShapeKind.Glow,
            BaseAlpha = 0.55,
            Alpha = 0.55,
            Life = life,
            MaxLife = life,
            Rotation = 0,
        });
    }

    private void LightFieldStarAt(double x, double y, bool nebula)
    {
        if (nebula)
        {
            if (_nebulaClickStars >= 60) return;
            _nebulaClickStars++;
        }
        else
        {
            if (_auroraClickStars >= 60) return;
            _auroraClickStars++;
        }

        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = Rand(1.8, 2.8),
            Color = 0xFFFFFFFF,
            Shape = ShapeKind.Glow,
            BaseSpeed = 0.4,
            WobbleAmp = Rand(1, 2),
            Phase = Rand(0, Math.PI * 2),
            PhaseSpeed = Rand(0.4, 1.2),
            BaseAlpha = 1.0,
            Alpha = 1.0,
            Life = double.PositiveInfinity,
            MaxLife = double.PositiveInfinity,
        });

        const double flashLife = 0.85;
        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = Rand(5.0, 7.5),
            Color = 0xFFE8EEFF,
            Shape = ShapeKind.Glow,
            BaseAlpha = 0.85,
            Alpha = 0.85,
            Life = flashLife,
            MaxLife = flashLife,
        });
    }

    private void TriggerRayFlash(double x, double y)
    {
        _rayFlash = Math.Min(1.3, _rayFlash + 1.0);
        const double life = 0.6;
        _particles.Add(new Particle
        {
            X = x,
            Y = y,
            Size = Rand(22, 30),
            Color = 0xFFFFE9B8,
            Shape = ShapeKind.Glow,
            BaseAlpha = 0.65,
            Alpha = 0.65,
            Life = life,
            MaxLife = life,
        });
    }

    private void PopBubblesAt(double x, double y, AppSettings settings)
    {
        double sizeScale = Math.Max(0.1, settings.SizeScale);
        int popped = 0;

        for (int i = _particles.Count - 1; i >= 0 && popped < 6; i--)
        {
            Particle p = _particles[i];
            if (p.Shape != ShapeKind.SpriteSoft || p.Sprite == null) continue;

            double radius = Math.Max(30.0, p.Size * sizeScale * 1.2);
            double dx = x - p.X;
            double dy = y - p.Y;
            if (dx * dx + dy * dy > radius * radius) continue;

            double bubbleRadius = Math.Max(8.0, p.Size * sizeScale);
            int drops = 7;
            for (int k = 0; k < drops; k++)
            {
                double angle = Rand(0, Math.PI * 2);
                double speed = Rand(45, 135);
                double dropLife = Rand(0.35, 0.65);
                _trails.Add(new Particle
                {
                    X = p.X + Math.Cos(angle) * bubbleRadius * 0.45,
                    Y = p.Y + Math.Sin(angle) * bubbleRadius * 0.45,
                    VX = Math.Cos(angle) * speed,
                    VY = Math.Sin(angle) * speed - 20,
                    Size = Rand(1.2, 2.8),
                    Color = 0xCCE6F6FF,
                    Shape = ShapeKind.Glow,
                    BaseAlpha = Rand(0.55, 0.9),
                    Alpha = 1,
                    Life = dropLife,
                    MaxLife = dropLife,
                    IsTrail = true,
                    Phase = Rand(0, Math.PI * 2),
                    PhaseSpeed = Rand(1, 3),
                });
            }

            // 气泡破裂时的小水环
            IReadOnlyList<SpriteData> ripples = BuiltInSpriteLibrary.GetRipples(_brightBackdrop);
            double ringLife = 0.42;
            if (ripples.Count > 0)
            {
                _particles.Add(new Particle
                {
                    X = p.X,
                    Y = p.Y,
                    Size = 2,
                    BaseSpeed = bubbleRadius * 1.25 / 0.8,
                    Color = 0xCCD8F2FF,
                    Shape = ShapeKind.SpriteSoft,
                    Sprite = ripples[_rng.Next(ripples.Count)],
                    BaseAlpha = 0.6,
                    Alpha = 0.6,
                    Life = ringLife,
                    MaxLife = ringLife,
                    Rotation = 0,
                });
            }
            else
            {
                _particles.Add(new Particle
                {
                    X = p.X,
                    Y = p.Y,
                    Size = 2,
                    BaseSpeed = bubbleRadius * 1.15,
                    Color = 0xCCD8F2FF,
                    Shape = ShapeKind.Ring,
                    BaseAlpha = 0.55,
                    Alpha = 1,
                    Life = ringLife,
                    MaxLife = ringLife,
                });
            }

            _particles.RemoveAt(i);
            popped++;
        }

        if (popped == 0)
        {
            double ringLife = 0.5;
            _particles.Add(new Particle
            {
                X = x,
                Y = y,
                Size = 2,
                BaseSpeed = 42,
                Color = 0x99D8F2FF,
                Shape = ShapeKind.Ring,
                BaseAlpha = 0.4,
                Alpha = 1,
                Life = ringLife,
                MaxLife = ringLife,
            });
        }

        if (_trails.Count > 900)
        {
            _trails.RemoveRange(0, _trails.Count - 900);
        }
    }

    private void BlowDandelionsAt(double x, double y, AppSettings settings)
    {
        const double radius = 175.0;
        int affected = 0;

        for (int i = 0; i < _particles.Count; i++)
        {
            Particle p = _particles[i];
            if (p.Shape != ShapeKind.SpriteSoft || p.Sprite == null) continue;

            double dx = p.X - x;
            double dy = p.Y - y;
            double d2 = dx * dx + dy * dy;
            if (d2 > radius * radius) continue;

            double d = Math.Sqrt(d2) + 0.01;
            double f = 1.0 - d / radius;
            f *= f;

            double angle = Math.Atan2(dy, dx) + Rand(-0.45, 0.45);
            double power = Rand(260, 460) * f;
            p.ImpulseX += Math.Cos(angle) * power;
            p.ImpulseY += Math.Sin(angle) * power - Rand(20, 70) * f;
            p.RotationSpeed += Rand(-1.6, 1.6) * f;
            affected++;
        }

        // 吹散瞬间飞舞的白色绒絮
        int puffs = affected > 0 ? Math.Min(14, 4 + affected * 2) : 5;
        for (int k = 0; k < puffs; k++)
        {
            double angle = Rand(0, Math.PI * 2);
            double speed = Rand(50, 160);
            double puffLife = Rand(0.45, 0.9);
            _trails.Add(new Particle
            {
                X = x + Math.Cos(angle) * Rand(4, 24),
                Y = y + Math.Sin(angle) * Rand(4, 24),
                VX = Math.Cos(angle) * speed,
                VY = Math.Sin(angle) * speed - 25,
                Size = Rand(1.0, 2.4),
                Color = 0xCCFFFFFF,
                Shape = ShapeKind.Glow,
                BaseAlpha = Rand(0.5, 0.85),
                Alpha = 1,
                Life = puffLife,
                MaxLife = puffLife,
                IsTrail = true,
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(1, 3),
            });
        }

        if (_trails.Count > 900)
        {
            _trails.RemoveRange(0, _trails.Count - 900);
        }
    }

    private void EmitTrail(double dt, AppSettings settings, CursorInfo cursor)
    {
        if (!settings.TrailEnabled || !cursor.Valid)
        {
            _hasLastCursor = false;
            return;
        }

        if (!_hasLastCursor)
        {
            _lastCursorX = cursor.X;
            _lastCursorY = cursor.Y;
            _trailSampleRemainder = 0;
            _hasLastCursor = true;
            return;
        }

        double startX = _lastCursorX;
        double startY = _lastCursorY;
        double dx = cursor.X - startX;
        double dy = cursor.Y - startY;
        _lastCursorX = cursor.X;
        _lastCursorY = cursor.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        if (distance < 0.001) return;

        double density = Math.Clamp(settings.TrailDensity, 0.2, 3.0) * (TrailBoost ? 2.0 : 1.0);
        if (LowSpecMode) density *= 0.6;
        double spacing = Math.Max(3.5 / density, distance / 40);
        // Carry the distance across frames so slow moves and uneven frame times still produce evenly spaced particles.
        double next = spacing - Math.Min(_trailSampleRemainder, spacing);
        double speed = Math.Min(distance / Math.Max(dt, 0.001), 1200);
        for (; next <= distance; next += spacing)
        {
            double fraction = next / distance;
            SpawnTrailParticle(settings, startX + dx * fraction, startY + dy * fraction,
                dx / distance * speed, dy / distance * speed);
        }
        _trailSampleRemainder = Math.Clamp(distance - next + spacing, 0, spacing);
    }

    /// <summary>
    /// 交互特效(拖尾/点击/音乐)使用的基础尺寸。内置贴图主题(薄雾)的粒子尺寸非常大,
    /// 特效改用固定的小尺寸光晕,避免拖尾和点击炸开出现巨大的光团。
    /// </summary>
    private double EffectBaseSize(ThemeDefinition theme) =>
        theme.BuiltInSprites != BuiltInSpriteSet.None
            ? Rand(6.0, 13.0)
            : Rand(theme.MinSize, theme.MaxSize);

    private void SpawnTrailParticle(AppSettings settings, double x, double y, double vx, double vy)
    {
        if (_trails.Count > 800) _trails.RemoveAt(0);

        var theme = _theme;
        double life = Rand(0.35, 0.75) * Math.Clamp(settings.TrailLife, 0.3, 2.0);
        double opacity = Math.Clamp(settings.TrailOpacity, 0.1, 1.0);
        double baseSize = EffectBaseSize(theme);
        // Large sprites keep their silhouette but overlap less along the pointer path.
        if (baseSize > 4) baseSize = 4 + (baseSize - 4) * 0.35;
        double size = baseSize * 0.9 * Math.Clamp(settings.TrailSize, 0.2, 3.0);
        double alpha = Rand(0.65, 1.0) * opacity;
        uint color = theme.TrailColors.Length > 0
            ? theme.TrailColors[_rng.Next(theme.TrailColors.Length)]
            : theme.Colors[0];

        _trails.Add(new Particle
        {
            X = x + Rand(-0.55, 0.55),
            Y = y + Rand(-0.55, 0.55),
            VX = vx * 0.02 + Rand(-3, 3),
            VY = vy * 0.02 + Rand(-3, 3),
            Size = size,
            Color = color,
            Shape = theme.TrailShape,
            BaseAlpha = alpha,
            Alpha = alpha,
            Life = life,
            MaxLife = life,
            IsTrail = true,
            Phase = Rand(0, Math.PI * 2),
            PhaseSpeed = Rand(1, 3),
            Rotation = Rand(0, Math.PI * 2),
            RotationSpeed = Rand(-0.9, 0.9),
        });
    }

    private void UpdateTrails(double dt)
    {
        for (int i = _trails.Count - 1; i >= 0; i--)
        {
            var p = _trails[i];
            p.Life -= dt;
            if (p.Life <= 0)
            {
                _trails.RemoveAt(i);
                continue;
            }

            double drag = Math.Pow(0.02, dt);
            p.VX *= drag;
            p.VY *= drag;
            p.VY += 30 * dt;

            p.X += p.VX * dt;
            p.Y += p.VY * dt;
            p.Rotation += p.RotationSpeed * dt;
            p.Alpha = p.BaseAlpha * (p.Life / p.MaxLife);
        }
    }

    /// <summary>鼠标按下时的粒子爆发。</summary>
    public void SpawnClickBurst(CursorInfo cursor, double strength, AppSettings settings)
    {
        if (!cursor.Valid) return;

        var theme = _theme;
        double countScale = Math.Clamp(settings.ClickBurstCount, 0.2, 3.0);
        double sizeScale = Math.Clamp(settings.ClickBurstSize, 0.3, 3.0);
        double speedScale = Math.Clamp(settings.ClickBurstSpeed, 0.3, 3.0);
        double lifeScale = Math.Clamp(settings.ClickBurstLife, 0.3, 2.0);
        int count = Math.Clamp((int)Math.Round(26 * strength * countScale), 4, 240);
        if (LowSpecMode) count = Math.Max(4, (int)Math.Round(count * 0.6));

        for (int i = 0; i < count; i++)
        {
            double angle = i * Math.PI * 2.0 / count + Rand(-0.18, 0.18);
            double speed = Rand(80, 260) * Math.Clamp(strength, 0.6, 2.0) * speedScale;
            double life = Rand(0.45, 0.95) * lifeScale;
            double size = EffectBaseSize(theme) * 1.05 * sizeScale;
            uint color = theme.TrailColors.Length > 0
                ? theme.TrailColors[_rng.Next(theme.TrailColors.Length)]
                : theme.Colors[0];

            _trails.Add(new Particle
            {
                X = cursor.X + Rand(-2, 2),
                Y = cursor.Y + Rand(-2, 2),
                VX = Math.Cos(angle) * speed,
                VY = Math.Sin(angle) * speed,
                Size = size,
                Color = color,
                Shape = theme.TrailShape,
                BaseAlpha = Rand(0.7, 1.0),
                Alpha = 1,
                Life = life,
                MaxLife = life,
                IsTrail = true,
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(1, 3),
                Rotation = Rand(0, Math.PI * 2),
                RotationSpeed = Rand(-4, 4),
            });
        }

        if (_trails.Count > 900)
        {
            _trails.RemoveRange(0, _trails.Count - 900);
        }
    }

    /// <summary>双击桌面:在光标处放出一发大烟花。</summary>
    public void SpawnDoubleClickBurst(CursorInfo cursor, AppSettings settings)
    {
        if (!cursor.Valid) return;

        var theme = _theme;
        int count = Math.Clamp(
            (int)Math.Round(110 * Math.Clamp(settings.ClickBurstCount, 0.2, 3.0)), 40, 280);
        if (LowSpecMode) count = Math.Max(16, (int)Math.Round(count * 0.6));
        double speedScale = Math.Clamp(settings.ClickBurstSpeed, 0.3, 3.0);
        double sizeScale = Math.Clamp(settings.ClickBurstSize, 0.3, 3.0);
        double lifeScale = Math.Clamp(settings.ClickBurstLife, 0.3, 2.0);

        for (int i = 0; i < count; i++)
        {
            double angle = i * Math.PI * 2.0 / count + Rand(-0.08, 0.08);
            double speed = Rand(120, 340) * speedScale;
            double life = Rand(0.8, 1.6) * lifeScale;
            double size = EffectBaseSize(theme) * 1.5 * sizeScale;
            uint color = theme.Colors[_rng.Next(theme.Colors.Length)];

            _trails.Add(new Particle
            {
                X = cursor.X + Rand(-3, 3),
                Y = cursor.Y + Rand(-3, 3),
                VX = Math.Cos(angle) * speed,
                VY = Math.Sin(angle) * speed,
                Size = size,
                Color = color,
                Shape = theme.TrailShape,
                BaseAlpha = Rand(0.75, 1.0),
                Alpha = 1,
                Life = life,
                MaxLife = life,
                IsTrail = true,
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(1, 3),
                Rotation = Rand(0, Math.PI * 2),
                RotationSpeed = Rand(-5, 5),
            });
        }

        if (_trails.Count > 900)
        {
            _trails.RemoveRange(0, _trails.Count - 900);
        }
    }

    /// <summary>右键点击:在光标处扩散几圈涟漪。</summary>
    public void SpawnRightClickRipple(CursorInfo cursor, AppSettings settings)
    {
        if (!cursor.Valid) return;

        double sizeScale = Math.Clamp(settings.ClickBurstSize, 0.3, 3.0);
        double lifeScale = Math.Clamp(settings.ClickBurstLife, 0.3, 2.0);

        for (int i = 0; i < 3; i++)
        {
            double life = Rand(0.9, 1.4) * lifeScale;
            uint color = _theme.TrailColors.Length > 0
                ? _theme.TrailColors[_rng.Next(_theme.TrailColors.Length)]
                : _theme.Colors[0];

            _particles.Add(new Particle
            {
                X = cursor.X,
                Y = cursor.Y,
                Size = 2,
                BaseSpeed = Rand(90, 200) * sizeScale,
                Color = color,
                Shape = ShapeKind.Ring,
                BaseAlpha = 0.75,
                Alpha = 1,
                Life = life,
                MaxLife = life,
            });
        }
    }

    /// <summary>用粒子在桌面中央拼出文字,约 3-4 秒后消散。</summary>
    public void SpawnText(string text, AppSettings settings, double width, double height)
    {
        if (string.IsNullOrWhiteSpace(text) || width < 40 || height < 40) return;
        long now = Environment.TickCount64;
        if (_hasTextSpawnTick && now - _lastTextSpawnTick < 350) return;
        _lastTextSpawnTick = now;
        _hasTextSpawnTick = true;

        text = text.Trim();
        if (text.Length > 30) text = text[..30];

        try
        {
            int bmpW = Math.Clamp((int)Math.Round(width * 0.8), 64, 1200);
            int bmpH = Math.Clamp((int)Math.Round(height * 0.35), 64, 480);

            using var bmp = new Drawing.Bitmap(bmpW, bmpH);
            float fontSize = Math.Min(bmpH * 0.6f, 120f);
            Drawing.SizeF measured;

            using (var g = Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(Drawing.Color.Transparent);
                g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                Drawing.Font font;
                while (true)
                {
                    font = new Drawing.Font("Microsoft YaHei UI", fontSize,
                        Drawing.FontStyle.Bold, Drawing.GraphicsUnit.Pixel);
                    measured = g.MeasureString(text, font);
                    if (measured.Width <= bmpW * 0.92f || fontSize <= 14f) break;
                    font.Dispose();
                    fontSize *= 0.85f;
                }

                using (font)
                using (var brush = new Drawing.SolidBrush(Drawing.Color.White))
                {
                    g.DrawString(text, font, brush,
                        (bmpW - measured.Width) / 2f, (bmpH - measured.Height) / 2f);
                }
            }

            var data = bmp.LockBits(
                new Drawing.Rectangle(0, 0, bmpW, bmpH),
                Drawing.Imaging.ImageLockMode.ReadOnly,
                Drawing.Imaging.PixelFormat.Format32bppArgb);

            try
            {
                int stride = data.Stride / 4;
                var pixels = new int[stride * bmpH];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);

                var points = new List<(int X, int Y)>();
                const int step = 3;

                for (int y = 0; y < bmpH; y += step)
                {
                    int row = y * stride;
                    for (int x = 0; x < bmpW; x += step)
                    {
                        if (((pixels[row + x] >> 24) & 0xFF) > 96)
                        {
                            points.Add((x, y));
                        }
                    }
                }

                if (points.Count == 0) return;

                const int maxTextParticles = 2400;
                int skip = Math.Max(1, (points.Count + maxTextParticles - 1) / maxTextParticles);
                double originX = width / 2.0 - bmpW / 2.0;
                double originY = height / 2.0 - bmpH / 2.0;

                // A new message replaces the previous one instead of stacking dense text clouds.
                _texts.Clear();
                for (int i = 0; i < points.Count; i += skip)
                {
                    (int px, int py) = points[i];
                    double life = Rand(3.0, 3.8);

                    _texts.Add(new Particle
                    {
                        X = originX + px + Rand(-1.5, 1.5),
                        Y = originY + py + Rand(-1.5, 1.5),
                        VX = Rand(-5, 5),
                        VY = Rand(-8, 8),
                        Size = Rand(1.6, 2.8),
                        Color = _theme.Colors[_rng.Next(_theme.Colors.Length)],
                        Shape = ShapeKind.Dot,
                        BaseAlpha = 0.9,
                        Alpha = 0,
                        Life = life,
                        MaxLife = life,
                        RotationSpeed = Rand(-1.5, 1.5),
                    });
                }

            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }
        catch (Exception ex)
        {
            Log.Write(ex);
        }
    }

    /// <summary>键盘打字:在指定位置溅起一小簇当前主题配色的粒子。</summary>
    public void SpawnTypingParticles(double x, double y, AppSettings settings)
    {
        double sizeScale = Math.Clamp(settings.TypingParticleSize, 0.3, 4.0);
        var theme = _theme;
        int count = 3 + _rng.Next(0, 3);

        for (int i = 0; i < count; i++)
        {
            double life = Rand(0.35, 0.75);
            double angle = -Math.PI / 2 + Rand(-0.95, 0.95);
            double speed = Rand(40, 120) * sizeScale;
            double size = EffectBaseSize(theme) * 0.55 * sizeScale * Rand(0.8, 1.3);
            uint color = theme.TrailColors.Length > 0
                ? theme.TrailColors[_rng.Next(theme.TrailColors.Length)]
                : theme.Colors[_rng.Next(theme.Colors.Length)];

            _trails.Add(new Particle
            {
                X = x + Rand(-5, 5),
                Y = y + Rand(-2, 2),
                VX = Math.Cos(angle) * speed,
                VY = Math.Sin(angle) * speed,
                Size = size,
                Color = color,
                Shape = theme.TrailShape,
                BaseAlpha = Rand(0.6, 0.95),
                Alpha = 1,
                Life = life,
                MaxLife = life,
                IsTrail = true,
                Phase = Rand(0, Math.PI * 2),
                PhaseSpeed = Rand(1, 3),
                Rotation = Rand(0, Math.PI * 2),
                RotationSpeed = Rand(-4, 4),
            });
        }

        if (_trails.Count > 900)
        {
            _trails.RemoveRange(0, _trails.Count - 900);
        }
    }

    /// <summary>键盘打字:在当前屏幕任意位置溅起一簇粒子。</summary>
    public void SpawnTypingParticlesRandom(AppSettings settings)
    {
        double width = _lastWidth > 10 ? _lastWidth : 1920;
        double height = _lastHeight > 10 ? _lastHeight : 1080;
        double x = Rand(width * 0.06, width * 0.94);
        double y = Rand(height * 0.10, height * 0.90);
        SpawnTypingParticles(x, y, settings);
    }

    /// <summary>音乐节拍脉冲:在屏幕随机位置炸开粒子。</summary>
    public void Pulse(double strength, AppSettings settings)
    {
        if (_lastWidth < 2 || _lastHeight < 2) return;

        strength = Math.Clamp(strength, 0.3, 3.0);

        if (_themeKind == ThemeKind.CyberNeon)
        {
            _neonBeat = Math.Max(_neonBeat, strength);
            _neonBeatPulse = true;
        }

        int bursts = strength > 1.4 ? 3 : 2;

        double countScale = Math.Clamp(settings.MusicBurstCount, 0.2, 3.0);
        double sizeScale = Math.Clamp(settings.MusicBurstSize, 0.3, 3.0);
        double lifeScale = Math.Clamp(settings.MusicBurstLife, 0.3, 2.0);

        for (int burst = 0; burst < bursts; burst++)
        {
            double centerX = Rand(0, _lastWidth);
            double centerY = Rand(0, _lastHeight);
            int count = Math.Clamp((int)Math.Round(14 * strength * countScale), 4, 132);
            if (LowSpecMode) count = Math.Max(4, (int)Math.Round(count * 0.6));

            for (int i = 0; i < count; i++)
            {
                double angle = Rand(0, Math.PI * 2);
                double speed = Rand(40, 180) * strength;
                double life = Rand(0.5, 1.0) * lifeScale;
                double size = EffectBaseSize(_theme) * 1.1 * sizeScale;
                uint color = _theme.TrailColors.Length > 0
                    ? _theme.TrailColors[_rng.Next(_theme.TrailColors.Length)]
                    : _theme.Colors[0];

                _trails.Add(new Particle
                {
                    X = centerX + Rand(-4, 4),
                    Y = centerY + Rand(-4, 4),
                    VX = Math.Cos(angle) * speed,
                    VY = Math.Sin(angle) * speed,
                    Size = size,
                    Color = color,
                    Shape = _theme.TrailShape,
                    BaseAlpha = Rand(0.65, 1.0),
                    Alpha = 1,
                    Life = life,
                    MaxLife = life,
                    IsTrail = true,
                    Phase = Rand(0, Math.PI * 2),
                    PhaseSpeed = Rand(1, 3),
                    Rotation = Rand(0, Math.PI * 2),
                    RotationSpeed = Rand(-4, 4),
                });
            }
        }

        if (_trails.Count > 900)
        {
            _trails.RemoveRange(0, _trails.Count - 900);
        }
    }

    private double Rand(double min, double max) => min + _rng.NextDouble() * (max - min);
}
