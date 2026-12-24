using System;
using Glimmer.Engine;

namespace Glimmer.Rendering;

/// <summary>所有主题共用的壁纸明暗对比度适配。</summary>
public static class WallpaperContrast
{
    private const double MinimumLuminanceGap = 0.28;
    private const byte DarkR = 14, DarkG = 24, DarkB = 38;
    private const byte LightR = 242, LightG = 247, LightB = 255;

    public static double OpacityMultiplier(ThemeDefinition theme, double wallpaperLuminance)
    {
        double background = Math.Clamp(wallpaperLuminance, 0, 1);
        uint[] colors = theme.Colors;
        double paletteLuminance = 0.65;
        if (colors.Length > 0)
        {
            double sum = 0;
            foreach (uint color in colors) sum += Luminance(color);
            paletteLuminance = sum / colors.Length;
        }

        // 每个主题都有基础适配；原主题色与壁纸越接近，可见度补偿越大。
        double similarity = Math.Clamp(1.0 - Math.Abs(paletteLuminance - background) / 0.45, 0, 1);
        double brightBonus = Math.Max(0, background - 0.5) * 0.12;
        return Math.Clamp(1.05 + similarity * 0.24 + brightBonus, 1.05, 1.35);
    }

    public static uint AdaptColor(uint color, double wallpaperLuminance)
    {
        if (wallpaperLuminance < 0 || wallpaperLuminance > 1 || double.IsNaN(wallpaperLuminance))
            return color;

        double foreground = Luminance(color);
        double difference = foreground - wallpaperLuminance;
        if (Math.Abs(difference) >= MinimumLuminanceGap) return color;

        double darkLimit = Luminance(DarkR, DarkG, DarkB);
        double lightLimit = Luminance(LightR, LightG, LightB);
        bool towardLight = Math.Abs(difference) < 0.03
            ? wallpaperLuminance < 0.5
            : difference > 0;
        if (towardLight && lightLimit - wallpaperLuminance < MinimumLuminanceGap)
            towardLight = false;
        else if (!towardLight && wallpaperLuminance - darkLimit < MinimumLuminanceGap)
            towardLight = true;

        double targetLuminance = towardLight ? lightLimit : darkLimit;
        double desiredLuminance = wallpaperLuminance +
                                  (towardLight ? MinimumLuminanceGap : -MinimumLuminanceGap);
        double denominator = targetLuminance - foreground;
        if (Math.Abs(denominator) < 1e-6) return color;
        double mix = Math.Clamp((desiredLuminance - foreground) / denominator, 0, 1);

        byte targetR = towardLight ? LightR : DarkR;
        byte targetG = towardLight ? LightG : DarkG;
        byte targetB = towardLight ? LightB : DarkB;
        byte r = (byte)Math.Round(((color >> 16) & 0xFF) * (1 - mix) + targetR * mix);
        byte g = (byte)Math.Round(((color >> 8) & 0xFF) * (1 - mix) + targetG * mix);
        byte b = (byte)Math.Round((color & 0xFF) * (1 - mix) + targetB * mix);
        return (color & 0xFF000000) | ((uint)r << 16) | ((uint)g << 8) | b;
    }

    public static double Luminance(uint color) => Luminance(
        (byte)((color >> 16) & 0xFF), (byte)((color >> 8) & 0xFF), (byte)(color & 0xFF));

    private static double Luminance(byte r, byte g, byte b) =>
        (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
}
