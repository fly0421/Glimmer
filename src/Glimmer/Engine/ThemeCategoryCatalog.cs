using System;
using System.Collections.Generic;
using System.Linq;

namespace Glimmer.Engine;

public enum ThemeCategory { Weather, Nature, Cosmos, WaterLight, Objects, Abstract }
public sealed record ThemeCategoryInfo(ThemeCategory Id, string Name, string Description, string Symbol);

public static class ThemeCategoryCatalog
{
    public static readonly IReadOnlyList<ThemeCategoryInfo> Groups = new[]
    {
        new ThemeCategoryInfo(ThemeCategory.Weather, "天气四季", "雪雨、云雾与清冷的季节氛围", "❄"),
        new ThemeCategoryInfo(ThemeCategory.Nature, "花草生灵", "花叶舒展，微小生命轻盈流动", "✿"),
        new ThemeCategoryInfo(ThemeCategory.Cosmos, "星空宇宙", "星河、天象与遥远的宇宙", "✦"),
        new ThemeCategoryInfo(ThemeCategory.WaterLight, "水境光影", "水波、游鱼与通透柔光", "≈"),
        new ThemeCategoryInfo(ThemeCategory.Objects, "器物雅趣", "日常小物与有节奏的机械之美", "◷"),
        new ThemeCategoryInfo(ThemeCategory.Abstract, "抽象流光", "色彩、粒子与自由流动的线条", "◇"),
    };

    public static ThemeCategory CategoryFor(ThemeKind kind) => kind switch
    {
        ThemeKind.Snow or ThemeKind.Rain or ThemeKind.IceCrystal or ThemeKind.Thunderstorm or
        ThemeKind.CloudSea or ThemeKind.Snowflakes or ThemeKind.WaterDrop or ThemeKind.FrostWindow or
        ThemeKind.MistyMountains or ThemeKind.SnowLamp or ThemeKind.PolarIce => ThemeCategory.Weather,

        ThemeKind.Sakura or ThemeKind.Leaf or ThemeKind.Firefly or ThemeKind.Dandelion or ThemeKind.Ginkgo or
        ThemeKind.Butterfly or ThemeKind.FireflyGrove or ThemeKind.PetalTornado or ThemeKind.Feather or
        ThemeKind.LotusPond or ThemeKind.DewWeb or ThemeKind.BambooShadow or ThemeKind.Bloom or
        ThemeKind.MoonFlower or ThemeKind.RoseStardust or ThemeKind.LavenderField => ThemeCategory.Nature,

        ThemeKind.Starlight or ThemeKind.Meteor or ThemeKind.Stardust or ThemeKind.Aurora or ThemeKind.Galaxy or
        ThemeKind.Vortex or ThemeKind.Nebula or ThemeKind.MeteorShower or ThemeKind.StarTrails or
        ThemeKind.Constellation or ThemeKind.RingPlanets or ThemeKind.EclipseRing => ThemeCategory.Cosmos,

        ThemeKind.Bubble or ThemeKind.Bokeh or ThemeKind.Rainbow or ThemeKind.Jellyfish or ThemeKind.Ripples or
        ThemeKind.GodRays or ThemeKind.BlueTears or ThemeKind.Underwater or ThemeKind.GlassLight or
        ThemeKind.Koi or ThemeKind.SeaMoon or ThemeKind.CoralGarden => ThemeCategory.WaterLight,

        ThemeKind.Lanterns or ThemeKind.WindChime or ThemeKind.TeaSmoke or ThemeKind.GlassMarbles or
        ThemeKind.PaperPlanes or ThemeKind.Clockwork or ThemeKind.Hourglass or ThemeKind.FoldingFan or
        ThemeKind.VinylRecord => ThemeCategory.Objects,

        _ => ThemeCategory.Abstract,
    };

    public static ThemeCategoryInfo InfoFor(ThemeKind kind) => Groups.First(g => g.Id == CategoryFor(kind));
    public static IReadOnlyList<ThemeKind> ThemesIn(ThemeCategory category) =>
        ThemeCatalog.Order.Where(k => CategoryFor(k) == category).ToArray();

    public static IReadOnlyList<ThemeKind> Filter(ThemeCategory? category, string? query)
    {
        string[] words = (query ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return ThemeCatalog.Order.Where(kind =>
        {
            if (category.HasValue && CategoryFor(kind) != category.Value) return false;
            ThemeDefinition theme = ThemeCatalog.Get(kind);
            string text = theme.Name + " " + theme.Hint + " " + InfoFor(kind).Name + " " + kind;
            return words.All(word => text.Contains(word, StringComparison.CurrentCultureIgnoreCase));
        }).ToArray();
    }
}
