using System;
using System.Collections.Generic;

namespace Glimmer.Engine;

internal static partial class BuiltInSpriteLibrary
{
    private static readonly Dictionary<(ThemeKind Kind, bool Bright), IReadOnlyList<SpriteData>> ArtSprites = new();

    public static IReadOnlyList<SpriteData> GetArtSprites(ThemeKind kind, bool bright)
    {
        var key = (kind, bright);
        if (ArtSprites.TryGetValue(key, out IReadOnlyList<SpriteData>? cached)) return cached;
        (string folder, string prefix, int count) = kind switch
        {
            ThemeKind.BlueTears => ("bluetears", "bluetears", 3),
            ThemeKind.Underwater => ("underwater", "underwater", 3),
            ThemeKind.GoldSand => ("goldsand", "goldsand", 3),
            ThemeKind.GlassLight => ("glasslight", "glasslight", 3),
            ThemeKind.DewWeb => ("dewweb", "dewweb", 3),
            ThemeKind.BambooShadow => ("bamboo", "bamboo", 3),
            ThemeKind.Lanterns => ("lanterns", "lantern", 3),
            ThemeKind.Bloom => ("bloom", "bloom", 4),
            ThemeKind.Koi => ("koi", "koi", 4),
            ThemeKind.Constellation => ("constellation", "constellation", 5),
            ThemeKind.MoonFlower => ("moonflower", "moonflower", 3),
            ThemeKind.WindChime => ("windchime", "windchime", 4),
            ThemeKind.MistyMountains => ("mistymountains", "mistymountains", 4),
            ThemeKind.SeaMoon => ("seamoon", "seamoon", 3),
            ThemeKind.TeaSmoke => ("teasmoke", "teasmoke", 3),
            ThemeKind.RoseStardust => ("rosestardust", "rosestardust", 3),
            ThemeKind.GlassMarbles => ("glassmarbles", "marble", 4),
            ThemeKind.PaperPlanes => ("paperplanes", "plane", 4),
            ThemeKind.RingPlanets => ("ringplanets", "planet", 4),
            ThemeKind.EclipseRing => ("eclipsering", "eclipse", 3),
            ThemeKind.CoralGarden => ("coralgarden", "coral", 3),
            ThemeKind.LavenderField => ("lavenderfield", "lavender", 3),
            ThemeKind.SnowLamp => ("snowlamp", "snowlamp", 4),
            ThemeKind.Clockwork => ("clockwork", "gear", 3),
            ThemeKind.Hourglass => ("hourglass", "hourglass", 27),
            ThemeKind.FoldingFan => ("foldingfan", "fan", 3),
            ThemeKind.VinylRecord => ("vinylrecord", "vinyl", 3),
            ThemeKind.PolarIce => ("polarice", "floe", 3),
            _ => ("", "", 0),
        };
        if (count == 0) return Array.Empty<SpriteData>();
        IReadOnlyList<SpriteData> sprites = LoadNumbered(folder, prefix + (bright ? "-light" : ""), count);
        ArtSprites[key] = sprites;
        return sprites;
    }
}
