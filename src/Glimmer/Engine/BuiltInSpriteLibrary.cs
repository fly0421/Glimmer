using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Glimmer.Engine;

/// <summary>
/// 程序内置的 PNG 粒子贴图(作为 WPF 资源打包)。加载失败时返回空列表,调用方回退到程序化形状。
/// </summary>
internal sealed class LightSpriteSet
{
    public SpriteData? Glow { get; init; }
    public SpriteData? Streak { get; init; }
    public IReadOnlyList<SpriteData> Beams { get; init; } = Array.Empty<SpriteData>();
}

internal static partial class BuiltInSpriteLibrary
{
    private static List<SpriteData>? _bokeh;
    private static List<SpriteData>? _bokehBright;
    private static List<SpriteData>? _rainbow;
    private static List<SpriteData>? _rainbowBright;
    private static List<SpriteData>? _showerMeteors;
    private static List<SpriteData>? _showerMeteorsBright;
    private static List<SpriteData>? _jellyfish;
    private static List<SpriteData>? _jellyfishBright;
    private static List<SpriteData>? _matrix;
    private static List<SpriteData>? _matrixBright;
    private static List<SpriteData>? _ribbons;
    private static List<SpriteData>? _ribbonsBright;
    private static List<SpriteData>? _confetti;
    private static List<SpriteData>? _confettiBright;
    private static List<SpriteData>? _neonRain;
    private static List<SpriteData>? _neonRainBright;
    private static List<SpriteData>? _mist;
    private static List<SpriteData>? _mistBright;
    private static List<SpriteData>? _ink;
    private static List<SpriteData>? _inkLight;
    private static List<SpriteData>? _nebula;
    private static List<SpriteData>? _nebulaBright;
    private static List<SpriteData>? _aurora;
    private static List<SpriteData>? _auroraBright;
    private static List<SpriteData>? _ripples;
    private static List<SpriteData>? _ripplesBright;
    private static List<SpriteData>? _neon;
    private static List<SpriteData>? _neonBright;
    private static List<SpriteData>? _galaxy;
    private static List<SpriteData>? _galaxyBright;
    private static List<SpriteData>? _meteor;
    private static List<SpriteData>? _meteorBright;
    private static List<SpriteData>? _bubble;
    private static List<SpriteData>? _bubbleBright;
    private static List<SpriteData>? _dandelion;
    private static List<SpriteData>? _dandelionBright;
    private static List<SpriteData>? _fireworks;
    private static List<SpriteData>? _fireworksBright;
    private static List<SpriteData>? _snow;
    private static List<SpriteData>? _snowBright;
    private static List<SpriteData>? _ice;
    private static List<SpriteData>? _iceBright;
    private static LightSpriteSet? _light;
    private static LightSpriteSet? _lightBright;

    private static List<SpriteData>? _snowflakes, _snowflakesBright;
    private static List<SpriteData>? _waterDrops, _waterDropsBright;
    public static IReadOnlyList<SpriteData> GetSnowflakes(bool bright) => bright
        ? (_snowflakesBright ??= LoadNumbered("snowflakes", "snowflake-light", 3))
        : (_snowflakes ??= LoadNumbered("snowflakes", "snowflake", 3));
    public static IReadOnlyList<SpriteData> GetWaterDrops(bool bright) => bright
        ? (_waterDropsBright ??= LoadNumbered("waterdrops", "waterdrop-light", 3))
        : (_waterDrops ??= LoadNumbered("waterdrops", "waterdrop", 3));

    private static List<SpriteData>? _feathers, _feathersBright, _frost, _frostBright, _pond, _pondBright, _windowTraces, _windowTracesBright;
    public static IReadOnlyList<SpriteData> GetFeathers(bool bright) => bright
        ? (_feathersBright ??= LoadNumbered("feathers", "feather-light", 3))
        : (_feathers ??= LoadNumbered("feathers", "feather", 3));
    public static IReadOnlyList<SpriteData> GetFrostWindow(bool bright) => bright
        ? (_frostBright ??= LoadNumbered("frostwindow", "frost-light", 3))
        : (_frost ??= LoadNumbered("frostwindow", "frost", 3));
    public static IReadOnlyList<SpriteData> GetLotusPond(bool bright) => bright
        ? (_pondBright ??= LoadNumbered("lotuspond", "pond-light", 3))
        : (_pond ??= LoadNumbered("lotuspond", "pond", 3));
    public static IReadOnlyList<SpriteData> GetWindowTraces(bool bright) => bright
        ? (_windowTracesBright ??= LoadNumbered("waterdrops", "trace-light", 1))
        : (_windowTraces ??= LoadNumbered("waterdrops", "trace", 1));

    private const double BrightBoost = 1.35;

    public static IReadOnlyList<SpriteData> GetBokeh(bool bright)
    {
        List<SpriteData> list = _bokeh ??= LoadNumbered("bokeh", "bokeh", 6);
        return bright ? (_bokehBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetRainbow(bool bright)
    {
        List<SpriteData> list = _rainbow ??= LoadNumbered("rainbow", "rainbow", 2);
        return bright ? (_rainbowBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetMeteorShower(bool bright)
    {
        if (_showerMeteors == null)
        {
            _showerMeteors = new List<SpriteData>(GetGalaxyMeteor(false));
            SpriteData? warm = LoadResource("pack://application:,,,/data/galaxy/meteor-warm.png");
            if (warm != null) _showerMeteors.Add(warm);
        }
        return bright ? (_showerMeteorsBright ??= BoostList(_showerMeteors, BrightBoost)) : _showerMeteors;
    }

    public static IReadOnlyList<SpriteData> GetRibbons(bool bright)
    {
        List<SpriteData> list = _ribbons ??= LoadNumbered("ribbons", "ribbon", 6);
        return bright ? (_ribbonsBright ??= RecolorOnBright(list, 1)) : list;
    }

    public static IReadOnlyList<SpriteData> GetConfetti(bool bright)
    {
        List<SpriteData> list = _confetti ??= LoadNumbered("confetti", "confetti", 6);
        return bright ? (_confettiBright ??= RecolorOnBright(list, 1)) : list;
    }

    public static IReadOnlyList<SpriteData> GetNeonRain(bool bright)
    {
        List<SpriteData> list = _neonRain ??= LoadNumbered("neonrain", "neonrain", 6);
        return bright ? (_neonRainBright ??= RecolorOnBright(list, 1)) : list;
    }

    public static IReadOnlyList<SpriteData> GetJellyfish(bool bright)
    {
        List<SpriteData> list = _jellyfish ??= LoadNumbered("jellyfish", "jellyfish", 3);
        return bright ? (_jellyfishBright ??= RecolorOnBright(list, 1)) : list;
    }

    public static IReadOnlyList<SpriteData> GetMatrix(bool bright)
    {
        List<SpriteData> list = _matrix ??= LoadNumbered("matrix", "matrix", 8);
        return bright ? (_matrixBright ??= RecolorOnBright(list, 2)) : list;
    }

    private static List<SpriteData> RecolorOnBright(IReadOnlyList<SpriteData> sprites, int style)
    {
        var result = new List<SpriteData>(sprites.Count);
        foreach (SpriteData sprite in sprites)
        {
            var pixels = new uint[sprite.Pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                uint source = sprite.Pixels[i];
                double a = source >> 24;
                if (a == 0) continue;
                double r = ((source >> 16) & 255) * 255 / a;
                double g = ((source >> 8) & 255) * 255 / a;
                double b = (source & 255) * 255 / a;
                double lum = (r * 0.299 + g * 0.587 + b * 0.114) / 255;
                if (style == 0 && lum > 0.62) { r = 129; g = 142; b = 120; }
                else if (style == 1) { r *= 0.64; g *= 0.66; b *= 0.72; }
                else if (style == 2) { r = 4; g = 93 + lum * 58; b = 49 + lum * 39; }
                uint alpha = (uint)Math.Min(255, Math.Round(a * 1.12));
                uint red = (uint)Math.Clamp(Math.Round(r * alpha / 255), 0, alpha);
                uint green = (uint)Math.Clamp(Math.Round(g * alpha / 255), 0, alpha);
                uint blue = (uint)Math.Clamp(Math.Round(b * alpha / 255), 0, alpha);
                pixels[i] = (alpha << 24) | (red << 16) | (green << 8) | blue;
            }
            result.Add(new SpriteData(sprite.Width, sprite.Height, pixels));
        }
        return result;
    }

    public static IReadOnlyList<SpriteData> GetMist(bool bright)
    {
        List<SpriteData> list = _mist ??= LoadNumbered("mist", "mist", 4);
        return bright ? (_mistBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetNebula(bool bright)
    {
        List<SpriteData> list = _nebula ??= LoadNumbered("nebula", "nebula", 4);
        return bright ? (_nebulaBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetAurora(bool bright)
    {
        List<SpriteData> list = _aurora ??= LoadNumbered("aurora", "aurora", 3);
        return bright ? (_auroraBright ??= BoostList(list, BrightBoost)) : list;
    }

    private static List<SpriteData>? _water;
    private static List<SpriteData>? _waterBright;
    public static IReadOnlyList<SpriteData> GetWaterRipples(bool bright)
    {
        return bright ? (_waterBright ??= LoadNumbered("waterripples", "water-light", 3))
            : (_water ??= LoadNumbered("waterripples", "water", 3));
    }

    public static IReadOnlyList<SpriteData> GetRipples(bool bright)
    {
        List<SpriteData> list = _ripples ??= LoadNumbered("ripples", "ripple", 1);
        return bright ? (_ripplesBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetCyberNeon(bool bright)
    {
        List<SpriteData> list = _neon ??= LoadNumbered("neon", "neon", 5);
        return bright ? (_neonBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetGalaxy(bool bright)
    {
        List<SpriteData> list = _galaxy ??= LoadNumbered("galaxy", "galaxy", 2);
        return bright ? (_galaxyBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetGalaxyMeteor(bool bright)
    {
        if (_meteor == null)
        {
            _meteor = new List<SpriteData>();
            SpriteData? sprite = LoadResource("pack://application:,,,/data/galaxy/meteor.png");
            if (sprite != null) _meteor.Add(sprite);
        }

        if (!bright) return _meteor;
        return _meteorBright ??= BoostList(_meteor, BrightBoost);
    }

    public static IReadOnlyList<SpriteData> GetBubble(bool bright)
    {
        List<SpriteData> list = _bubble ??= LoadNumbered("bubble", "bubble", 3);
        return bright ? (_bubbleBright ??= LoadNumbered("bubble", "bubble-light", 3)) : list;
    }

    public static IReadOnlyList<SpriteData> GetDandelion(bool bright)
    {
        List<SpriteData> list = _dandelion ??= LoadNumbered("dandelion", "dandelion", 3);
        return bright ? (_dandelionBright ??= RecolorOnBright(list, 0)) : list;
    }

    public static IReadOnlyList<SpriteData> GetFireworks(bool bright)
    {
        List<SpriteData> list = _fireworks ??= LoadNumbered("fireworks", "fireworks", 5);
        return bright ? (_fireworksBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetSnow(bool bright)
    {
        List<SpriteData> list = _snow ??= LoadNumbered("snow", "snow", 3);
        return bright ? (_snowBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetIceCrystal(bool bright)
    {
        List<SpriteData> list = _ice ??= LoadNumbered("ice", "ice", 3);
        return bright ? (_iceBright ??= BoostList(list, BrightBoost)) : list;
    }

    public static IReadOnlyList<SpriteData> GetInk(bool lightBackdrop)
    {
        List<SpriteData> dark = _ink ??= BoostList(LoadNumbered("ink", "ink", 5), 1.35);
        if (!lightBackdrop) return dark;
        if (_inkLight != null) return _inkLight;

        var light = new List<SpriteData>(dark.Count);
        foreach (SpriteData sprite in dark) light.Add(RecolorLightInk(sprite));
        _inkLight = light;
        return light;
    }

    public static LightSpriteSet GetLight(bool bright)
    {
        LightSpriteSet normal = _light ??= LoadLight();
        if (!bright) return normal;
        if (_lightBright != null) return _lightBright;

        var beams = new List<SpriteData>(normal.Beams.Count);
        foreach (SpriteData sprite in normal.Beams) beams.Add(Boost(sprite, BrightBoost));
        _lightBright = new LightSpriteSet
        {
            Glow = normal.Glow != null ? Boost(normal.Glow, BrightBoost) : null,
            Streak = normal.Streak != null ? Boost(normal.Streak, BrightBoost) : null,
            Beams = beams,
        };
        return _lightBright;
    }

    private static SpriteData Boost(SpriteData sprite, double factor)
    {
        uint[] src = sprite.Pixels;
        uint[] dst = new uint[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            uint px = src[i];
            if (px == 0) continue;
            uint a = (uint)Math.Min(255.0, Math.Round(((px >> 24) & 0xFF) * factor));
            uint r = (uint)Math.Min(255.0, Math.Round(((px >> 16) & 0xFF) * factor));
            uint g = (uint)Math.Min(255.0, Math.Round(((px >> 8) & 0xFF) * factor));
            uint b = (uint)Math.Min(255.0, Math.Round((px & 0xFF) * factor));
            dst[i] = (a << 24) | (r << 16) | (g << 8) | b;
        }

        return new SpriteData(sprite.Width, sprite.Height, dst);
    }

    private static List<SpriteData> BoostList(List<SpriteData> list, double factor)
    {
        var result = new List<SpriteData>(list.Count);
        foreach (SpriteData sprite in list) result.Add(Boost(sprite, factor));
        return result;
    }

    /// <summary>深色壁纸下把浓墨重彩的墨色反相为浅墨(白墨),保证水墨主题在深色壁纸上依然清晰。</summary>
    private static SpriteData RecolorLightInk(SpriteData sprite)
    {
        uint[] src = sprite.Pixels;
        uint[] dst = new uint[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            uint px = src[i];
            uint alpha = px >> 24;
            if (alpha == 0) continue;

            double r = ((px >> 16) & 0xFF) * 255.0 / alpha;
            double g = ((px >> 8) & 0xFF) * 255.0 / alpha;
            double b = (px & 0xFF) * 255.0 / alpha;
            double lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
            double density = Math.Clamp((0.34 - lum) / 0.26, 0.0, 1.0);

            double lr = 206.0 + 36.0 * density;
            double lg = 211.0 + 30.0 * density;
            double lb = 207.0 + 28.0 * density;

            uint outR = (uint)Math.Min(255.0, alpha * lr / 255.0 + 0.5);
            uint outG = (uint)Math.Min(255.0, alpha * lg / 255.0 + 0.5);
            uint outB = (uint)Math.Min(255.0, alpha * lb / 255.0 + 0.5);
            dst[i] = (alpha << 24) | (outR << 16) | (outG << 8) | outB;
        }

        return new SpriteData(sprite.Width, sprite.Height, dst);
    }

    private static LightSpriteSet LoadLight()
    {
        var beams = new List<SpriteData>();
        for (int i = 1; i <= 3; i++)
        {
            SpriteData? beam = LoadResource($"pack://application:,,,/data/light/beam{i}.png");
            if (beam != null) beams.Add(beam);
        }

        return new LightSpriteSet
        {
            Glow = LoadResource("pack://application:,,,/data/light/glow.png"),
            Streak = LoadResource("pack://application:,,,/data/light/streak.png"),
            Beams = beams,
        };
    }

    public static IReadOnlyList<SpriteData> Mist => _mist ??= LoadMist();

    private static List<SpriteData> LoadMist() => LoadNumbered("mist", "mist", 4);

    private static List<SpriteData> LoadNumbered(string folder, string prefix, int count)
    {
        var list = new List<SpriteData>();
        for (int i = 1; i <= count; i++)
        {
            SpriteData? sprite = LoadResource($"pack://application:,,,/data/{folder}/{prefix}{i}.png");
            if (sprite != null) list.Add(sprite);
        }

        return list;
    }

    private static SpriteData? LoadResource(string uri)
    {
        try
        {
            var info = Application.GetResourceStream(new Uri(uri, UriKind.Absolute));
            if (info == null) return null;

            using Stream stream = info.Stream;
            BitmapDecoder decoder = BitmapDecoder.Create(stream,
                BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            if (decoder.Frames.Count == 0) return null;

            BitmapSource frame = decoder.Frames[0];
            BitmapSource source = frame.Format == PixelFormats.Bgra32
                ? frame
                : new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);

            int width = source.PixelWidth;
            int height = source.PixelHeight;
            if (width <= 0 || height <= 0) return null;

            var pixels = new uint[width * height];
            source.CopyPixels(pixels, width * 4, 0);

            // 资源 PNG 使用直通 alpha,渲染器按预乘 alpha 混合,这里做一次预乘。
            for (int i = 0; i < pixels.Length; i++)
            {
                uint pixel = pixels[i];
                uint alpha = pixel >> 24;
                if (alpha == 255) continue;
                if (alpha == 0)
                {
                    pixels[i] = 0;
                    continue;
                }

                uint red = (((pixel >> 16) & 0xFF) * alpha + 127) / 255;
                uint green = (((pixel >> 8) & 0xFF) * alpha + 127) / 255;
                uint blue = ((pixel & 0xFF) * alpha + 127) / 255;
                pixels[i] = (alpha << 24) | (red << 16) | (green << 8) | blue;
            }

            return new SpriteData(width, height, pixels);
        }
        catch
        {
            return null;
        }
    }
}
