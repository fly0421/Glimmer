using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Glimmer.Engine;

public sealed record ThemeColorVariant(string Name, uint Shadow, uint Midtone, uint Highlight)
{
    private readonly ConditionalWeakTable<SpriteData, SpriteData> _sprites = new();

    public uint Map(uint color)
    {
        double light = (((color >> 16) & 255) * .2126 + ((color >> 8) & 255) * .7152 + (color & 255) * .0722) / 255;
        uint from = light < .5 ? Shadow : Midtone, to = light < .5 ? Midtone : Highlight;
        double t = light < .5 ? light * 2 : light * 2 - 1;
        uint Channel(int shift) => (uint)Math.Clamp((int)Math.Round(((from >> shift) & 255) * (1 - t) + ((to >> shift) & 255) * t), 0, 255);
        return (color & 0xFF000000) | (Channel(16) << 16) | (Channel(8) << 8) | Channel(0);
    }

    public SpriteData MapSprite(SpriteData source) => _sprites.GetValue(source, sprite =>
    {
        var pixels = new uint[sprite.Pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            uint p = sprite.Pixels[i], a = p >> 24;
            if (a == 0) continue;
            uint straight = (a << 24) | (Math.Min(255u, ((p >> 16) & 255) * 255 / a) << 16)
                | (Math.Min(255u, ((p >> 8) & 255) * 255 / a) << 8) | Math.Min(255u, (p & 255) * 255 / a);
            uint mapped = Map(straight);
            pixels[i] = (a << 24) | ((((mapped >> 16) & 255) * a / 255) << 16)
                | ((((mapped >> 8) & 255) * a / 255) << 8) | ((mapped & 255) * a / 255);
        }
        return new SpriteData(sprite.Width, sprite.Height, pixels);
    });
}

public static class ThemeColorCatalog
{
    private static readonly ThemeColorVariant[] Weather = { new("冰川蓝", 0x163D73, 0x63C5ED, 0xEDF9FF), new("落日暖金", 0x713C69, 0xEEAC88, 0xFFF1C9) };
    private static readonly ThemeColorVariant[] Nature = { new("春日粉", 0x913B7F, 0xEE9EBF, 0xFFF0E6), new("翡翠绿", 0x165B57, 0x66CDA2, 0xE8FFD4) };
    private static readonly ThemeColorVariant[] Cosmos = { new("梦幻紫", 0x4B237F, 0xAC79EC, 0xF2DEFF), new("极地青", 0x12577C, 0x57DCCC, 0xE6FFFF) };
    private static readonly ThemeColorVariant[] Water = { new("深海蓝", 0x133B80, 0x4DA6E5, 0xD4F8FF), new("蜜桃粉", 0x873A86, 0xF19CC1, 0xFFF0DF) };
    private static readonly ThemeColorVariant[] Objects = { new("琥珀金", 0x733F25, 0xE9AB64, 0xFFF0CC), new("青瓷玉", 0x235F63, 0x83CABA, 0xEDFBE5) };
    private static readonly ThemeColorVariant[] Abstract = { new("糖果霓虹", 0x6435AD, 0xF37FC4, 0xFFE1A9), new("薄荷电光", 0x175F91, 0x43DAC6, 0xEAFFD2) };
    private static readonly ThemeColorVariant[] Jellyfish = { new("梦幻紫", 0x472979, 0xBB81F0, 0xF6E4FF), Water[1] };
    public static IReadOnlyList<ThemeColorVariant> Alternatives(ThemeKind kind) => kind == ThemeKind.Jellyfish ? Jellyfish : ThemeCategoryCatalog.CategoryFor(kind) switch
    {
        ThemeCategory.Weather => Weather, ThemeCategory.Nature => Nature,
        ThemeCategory.Cosmos => Cosmos, ThemeCategory.WaterLight => Water,
        ThemeCategory.Objects => Objects, _ => Abstract,
    };
    public static ThemeColorVariant? Get(ThemeKind kind, int index) => index is 1 or 2 ? Alternatives(kind)[index - 1] : null;
}
