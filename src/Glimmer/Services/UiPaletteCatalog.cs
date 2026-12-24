using System.Windows;
using System.Windows.Media;
using Glimmer.Models;

namespace Glimmer.Services;

internal sealed record UiPalette(
        string WindowBg, string Text, string SubText, string Accent,
        string Card, string Line, string Chip, string ChipLine,
        string NavBg, string NavHover, string NavSelected,
        string ChipHover, string ChipSelected, string Track, string Knob,
        string ButtonHover, string ButtonPressed, string Row, bool IsDark);

internal static class UiPaletteCatalog
{
    public static ResourceDictionary MenuResources { get; } = new();


    private static readonly UiPalette DarkPalette = new(
        "#0F1115", "#E8ECF4", "#8B93A7", "#6EA8FE",
        "#171A21", "#262B36", "#1D212B", "#2A3040",
        "#12151C", "#1B1F29", "#22345A",
        "#232833", "#22345A", "#2A3040", "#8B93A7",
        "#252A36", "#2E3544", "#14171F", true);

    private static readonly UiPalette LightPalette = new(
        "#F4F6FB", "#1A1F2B", "#667085", "#3B82F6",
        "#FFFFFF", "#E3E7F0", "#F0F2F8", "#D9DEEA",
        "#ECEFF7", "#E3E8F4", "#DCE8FF",
        "#E8ECF5", "#DCE8FF", "#D5DBE8", "#98A2B3",
        "#E9EDF5", "#DDE3EE", "#F7F8FC", false);

    private static readonly UiPalette GreenPalette = new(
        "#EEF3EC", "#1D2B22", "#5E7367", "#2E9E62",
        "#FFFFFF", "#DCE5DA", "#E7EFE5", "#D3E0D1",
        "#E6EEE3", "#DDE8DA", "#CDE8D8",
        "#E1EBDF", "#CDE8D8", "#CFDCCB", "#8AA396",
        "#E3EDE0", "#D8E5D4", "#F4F8F2", false);

    private static readonly UiPalette SunsetPalette = new(
        "#1A1412", "#F4E8DE", "#B9A79A", "#FF9F5A",
        "#241C18", "#3A2E27", "#2B211C", "#44362E",
        "#211914", "#2A201A", "#4A2E1E",
        "#33271F", "#4A2E1E", "#44362E", "#B9A79A",
        "#33261E", "#3D2E24", "#1F1815", true);

    private static readonly UiPalette OceanPalette = new(
        "#0B1420", "#E4F1FF", "#8FA8C0", "#4FC3F7",
        "#121F2E", "#22344A", "#172636", "#273C54",
        "#0E1A28", "#162637", "#173F5C",
        "#1D3042", "#173F5C", "#273C54", "#8FA8C0",
        "#1B2D3F", "#233A50", "#0F1B29", true);

    private static readonly UiPalette LavenderPalette = new(
        "#F5F1FA", "#251E33", "#6E6185", "#8B5CF6",
        "#FFFFFF", "#E6DDF4", "#F0EAF8", "#DFD3F0",
        "#EFE8F7", "#E7DDF4", "#E2D5FB",
        "#ECE3F6", "#E2D5FB", "#DDD2EE", "#9A8BB5",
        "#EEE6F7", "#E4D9F2", "#F9F6FD", false);

    private static readonly UiPalette MidnightPalette = new(
        "#0B0F1A", "#E6ECFF", "#8B96B8", "#7C9EFF",
        "#121829", "#232C45", "#182036", "#2A3452",
        "#0E1424", "#172038", "#223262",
        "#1D2742", "#223262", "#2A3452", "#8B96B8",
        "#1D2740", "#263252", "#101625", true);

    private static readonly UiPalette SakuraPalette = new(
        "#FDF4F7", "#3A2230", "#8C6A7B", "#E85D9E",
        "#FFFFFF", "#F2DCE5", "#FAE8EF", "#F0D2DF",
        "#FBEFF4", "#F7E3EC", "#F9D7E6",
        "#F7E5EE", "#F9D7E6", "#EFD5E0", "#A98A99",
        "#F9E9F0", "#F2DAE5", "#FEF7FA", false);

    private static readonly UiPalette ForestPalette = new(
        "#0E1512", "#E3EFE7", "#93A99C", "#4ADE80",
        "#14201A", "#24352C", "#18271F", "#2A4034",
        "#101A15", "#18271F", "#1C4632",
        "#1D3026", "#1C4632", "#2A4034", "#93A99C",
        "#1C2E24", "#253B2F", "#111C16", true);

    private static readonly UiPalette CoffeePalette = new(
        "#F6F1EA", "#2E241C", "#7D6A58", "#B07D46",
        "#FFFDF9", "#E8DED2", "#F1E9DF", "#E2D4C4",
        "#F2ECE3", "#EBE2D6", "#EBD9C2",
        "#EEE5D9", "#EBD9C2", "#E0D2C1", "#9C8772",
        "#F1E9DE", "#E7DCCB", "#FAF6F0", false);

    private static readonly UiPalette CyberPalette = new(
        "#0A0A12", "#F0E9FF", "#9A8FB8", "#FF3DCB",
        "#131120", "#2A2340", "#1A1629", "#332A50",
        "#0E0C18", "#1A162C", "#3A1856",
        "#221B38", "#3A1856", "#332A50", "#9A8FB8",
        "#211A38", "#2C224A", "#100E1B", true);

    private static readonly UiPalette AuroraPalette = new(
        "#07161A", "#DFF7F4", "#82AFAE", "#2EE6C5",
        "#0D2126", "#17363B", "#102B30", "#1C4449",
        "#091D22", "#112A2F", "#0F4A4A",
        "#143338", "#0F4A4A", "#1C4449", "#82AFAE",
        "#123034", "#1A4145", "#0A1C21", true);

    private static readonly UiPalette MintPalette = new(
        "#F0FAF6", "#173E35", "#51796E", "#147D68", "#FFFFFF", "#D6EAE2", "#E6F5EF", "#C6E2D7", "#E5F3EC", "#D8EEE4", "#C5E8DC", "#DCEFE6", "#C5E8DC", "#C6DFD4", "#7FA99A", "#DBEEE5", "#CAE4D8", "#F7FCF9", false);

    private static readonly UiPalette PeachPalette = new(
        "#FFF4EE", "#4D3029", "#89675E", "#B84F36", "#FFFCFA", "#F0DCD0", "#FBE9DF", "#EBCBBC", "#FBEAE1", "#F4DDD0", "#F6D3C1", "#F7E0D3", "#F6D3C1", "#E9CFC1", "#B38C7A", "#F7E2D6", "#EFD2C2", "#FFF8F4", false);

    private static readonly UiPalette RoseGoldPalette = new(
        "#21171D", "#F8E9E9", "#C0A0AC", "#EAB89D", "#2D2029", "#513744", "#372630", "#634552", "#281C24", "#3D2B36", "#5B3945", "#45303C", "#5B3945", "#614552", "#B69AA7", "#45303B", "#573C48", "#261A22", true);

    private static readonly UiPalette IceBluePalette = new(
        "#EFF8FF", "#203B52", "#56758D", "#176BA1", "#FFFFFF", "#D4E5F2", "#E4F1FA", "#C4DCEB", "#E3F0F9", "#D4E7F5", "#BBDCF2", "#DCECF8", "#BBDCF2", "#C2D9E9", "#83A6BE", "#D8EAF7", "#C8E0F1", "#F7FBFF", false);

    private static readonly UiPalette GrapePalette = new(
        "#1B1329", "#F1E8FF", "#B2A0C8", "#C4A0FF", "#271C39", "#443255", "#302245", "#574066", "#21182F", "#342547", "#503362", "#3D2B50", "#503362", "#574066", "#B09BC7", "#3C2A50", "#4C3661", "#21182F", true);

    private static readonly UiPalette SandPalette = new(
        "#FBF7EB", "#403824", "#807353", "#96702C", "#FFFEF8", "#E8DFC5", "#F4EDD9", "#DFD2AF", "#F3EDD9", "#EAE0C5", "#E8D9AC", "#EEE4CB", "#E8D9AC", "#DFD2AF", "#AA9A70", "#EFE5CB", "#E5D7B6", "#FDFAF1", false);

    private static readonly UiPalette SlatePalette = new(
        "#17191D", "#EBEDF1", "#A1A7B3", "#B5C5E0", "#22252B", "#393E48", "#2B2F37", "#464D59", "#1D2025", "#30343D", "#414D62", "#363B45", "#414D62", "#464D59", "#9EA8B9", "#353B46", "#454D5B", "#1D2026", true);

    private static readonly UiPalette CrimsonPalette = new(
        "#200F16", "#FFE8EE", "#C39AA9", "#FF809D", "#2D1721", "#512B3B", "#381D2A", "#65384B", "#27131D", "#3C202E", "#612B40", "#472534", "#612B40", "#65384B", "#BD8E9F", "#462331", "#582C3E", "#27131C", true);

    public static UiPalette Get(UiTheme theme)
    {
        return theme switch
        {
            UiTheme.Light => LightPalette,
            UiTheme.Green => GreenPalette,
            UiTheme.Sunset => SunsetPalette,
            UiTheme.Ocean => OceanPalette,
            UiTheme.Lavender => LavenderPalette,
            UiTheme.Midnight => MidnightPalette,
            UiTheme.Sakura => SakuraPalette,
            UiTheme.Forest => ForestPalette,
            UiTheme.Coffee => CoffeePalette,
            UiTheme.Cyber => CyberPalette,
            UiTheme.Aurora => AuroraPalette,
            UiTheme.Mint => MintPalette,
            UiTheme.Peach => PeachPalette,
            UiTheme.RoseGold => RoseGoldPalette,
            UiTheme.IceBlue => IceBluePalette,
            UiTheme.Grape => GrapePalette,
            UiTheme.Sand => SandPalette,
            UiTheme.Slate => SlatePalette,
            UiTheme.Crimson => CrimsonPalette,
            _ => DarkPalette,
        };

    }

    public static void ApplyMenuResources(UiTheme theme)
    {
        var resources = MenuResources;
        UiPalette p = Get(theme);
        void Set(string key, string color)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
            brush.Freeze();
            resources[key] = brush;
        }
        Set("MenuSurface", p.Card);
        Set("MenuBorder", p.ChipLine);
        Set("MenuText", p.Text);
        Set("MenuMuted", p.SubText);
        Set("MenuAccent", p.Accent);
        Set("MenuHover", p.ChipHover);
        Set("MenuLine", p.Line);
    }
}
