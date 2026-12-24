using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Glimmer.Interop;
using Glimmer.Models;
using Microsoft.Win32;

namespace Glimmer.Services;

/// <summary>用于 Windows 强调色的 RGB 颜色。</summary>
public readonly record struct AccentColor(byte R, byte G, byte B)
{
    public string Hex => $"#{R:X2}{G:X2}{B:X2}";
}

/// <summary>
/// 从当前壁纸提取主色调并应用到 Windows 强调色(任务栏/开始菜单/窗口配色)。
/// 修改前备份系统原值，关闭功能或退出程序时恢复。
/// </summary>
public sealed class WindowsAccentService
{
    private const string DwmKeyPath = @"Software\Microsoft\Windows\DWM";
    private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string AccentKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent";
    private const uint WmSettingChange = 0x001A;
    private const uint WmDwmColorizationColorChanged = 0x0320;
    private const int HwndBroadcast = 0xFFFF;
    private const uint SmtoAbortIfHung = 0x0002;

    private static string StatePath => Path.Combine(SettingsStore.Dir, "windows-accent-state.json");

    private readonly object _gate = new();
    private AccentState? _state;
    private AccentColor? _currentColor;
    private string _status = "未启用";

    public string Status
    {
        get { lock (_gate) return _status; }
    }

    public AccentColor? CurrentColor
    {
        get { lock (_gate) return _currentColor; }
    }

    public bool HasActiveBackup
    {
        get { lock (_gate) return _state?.HasBackup == true; }
    }

    public WindowsAccentService()
    {
        try
        {
            if (!File.Exists(StatePath)) return;
            AccentState? state = JsonSerializer.Deserialize<AccentState>(File.ReadAllText(StatePath));
            if (state?.HasBackup != true) return;
            _state = state;
            _currentColor = FromAbgr(state.AppliedAccentColor);
            _status = $"当前强调色 {_currentColor.Value.Hex}";
        }
        catch
        {
            _state = null;
            _currentColor = null;
        }
    }

    /// <summary>从指定壁纸文件提取主色并应用；壁纸无法读取时尝试纯色桌面背景。</summary>
    public bool ApplyFromWallpaper(string? wallpaperPath, bool enableTransparency)
    {
        if (!TryExtractAccent(wallpaperPath, out AccentColor color))
        {
            lock (_gate) _status = "无法读取壁纸颜色";
            return false;
        }

        return ApplyColor(color, enableTransparency);
    }

    /// <summary>应用指定强调色，首次修改前备份系统原值。</summary>
    public bool ApplyColor(AccentColor color, bool enableTransparency)
    {
        int notify;
        try
        {
            lock (_gate)
            {
                EnsureBackup();
                if (_state?.HasBackup != true)
                {
                    _status = "无法保存系统原色";
                    return false;
                }

                int abgr = PackAbgr(color);
                bool stillApplied = _state.AppliedAccentColor != 0 &&
                    ReadDword(DwmKeyPath, "AccentColor") == _state.AppliedAccentColor &&
                    ReadDword(PersonalizeKeyPath, "ColorPrevalence") == 1 &&
                    (!enableTransparency || ReadDword(PersonalizeKeyPath, "EnableTransparency") == 1) &&
                    (enableTransparency || !_state.TransparencyChanged);
                if (stillApplied)
                {
                    AccentColor applied = FromAbgr(_state.AppliedAccentColor);
                    bool exact = _state.AppliedAccentColor == abgr;
                    // 新壁纸主色与已应用颜色几乎一致时不再重写注册表和广播，避免任务栏重复重绘
                    bool close = Math.Abs(applied.R - color.R) <= 3 &&
                                 Math.Abs(applied.G - color.G) <= 3 &&
                                 Math.Abs(applied.B - color.B) <= 3;
                    if (exact || close)
                    {
                        if (exact)
                        {
                            _state.AppliedHex = color.Hex;
                            _state.AppliedTransparency = enableTransparency;
                            _currentColor = color;
                            _status = $"当前强调色 {color.Hex}";
                            SaveState();
                        }
                        return true;
                    }
                }

                _state.AppliedAccentColor = abgr;
                _state.AppliedHex = color.Hex;
                _state.AppliedTransparency = enableTransparency;
                _currentColor = color;
                _status = $"当前强调色 {color.Hex}";
                SaveState();
                WriteAccent(color);
                WritePersonalize(enableTransparency);
                SaveState();
                notify = PackArgb(0xC4, color);
            }
        }
        catch (Exception ex)
        {
            Log.Write(ex);
            lock (_gate) _status = "调整 Windows 颜色失败";
            return false;
        }

        // 广播放到锁外，避免界面读取状态时被阻塞
        Broadcast(notify);
        return true;
    }

    /// <summary>在同步开启期间切换透明效果选项，不改动当前强调色。</summary>
    public void SetTransparency(bool enabled)
    {
        int notify;
        try
        {
            lock (_gate)
            {
                if (_state?.HasBackup != true || _currentColor == null) return;
                if (_state.AppliedTransparency == enabled) return;
                WritePersonalize(enabled);
                _state.AppliedTransparency = enabled;
                SaveState();
                notify = PackArgb(0xC4, _currentColor.Value);
            }
        }
        catch (Exception ex)
        {
            Log.Write(ex);
            return;
        }

        Broadcast(notify);
    }

    /// <summary>恢复系统原来的强调色与透明设置。</summary>
    public void Restore(bool force = false)
    {
        int? notify = null;
        try
        {
            lock (_gate)
            {
                if (_state?.HasBackup != true)
                {
                    _state = null;
                    _currentColor = null;
                    _status = "未启用";
                    return;
                }

                AccentState state = _state;
                AccentColor applied = _currentColor ?? FromAbgr(state.AppliedAccentColor);
                bool accentStillOurs = force || ReadDword(DwmKeyPath, "AccentColor") == state.AppliedAccentColor;
                bool changed = false;
                if (accentStillOurs)
                {
                    RestoreValue(DwmKeyPath, "AccentColor", state.DwmAccentColor);
                    RestoreValue(DwmKeyPath, "ColorizationColor", state.ColorizationColor);
                    RestoreValue(DwmKeyPath, "ColorizationAfterglow", state.ColorizationAfterglow);
                    RestoreValue(AccentKeyPath, "AccentColorMenu", state.AccentColorMenu);
                    RestoreValue(AccentKeyPath, "StartColorMenu", state.StartColorMenu);
                    RestoreBinary(AccentKeyPath, "AccentPalette", state.AccentPalette);
                    RestoreValue(PersonalizeKeyPath, "ColorPrevalence", state.ColorPrevalence);
                    changed = true;
                }

                if (state.TransparencyChanged)
                {
                    RestoreValue(PersonalizeKeyPath, "EnableTransparency", state.EnableTransparency);
                    changed = true;
                }

                if (changed)
                {
                    notify = ReadDword(DwmKeyPath, "ColorizationColor")
                             ?? state.ColorizationColor
                             ?? PackArgb(0xC4, applied);
                }

                DeleteState();
                _status = "已恢复系统原色";
            }
        }
        catch (Exception ex)
        {
            Log.Write(ex);
            lock (_gate) _status = "恢复系统原色失败";
            return;
        }

        if (notify.HasValue) Broadcast(notify.Value);
    }

    private void EnsureBackup()
    {
        if (_state?.HasBackup == true) return;
        _state = new AccentState
        {
            HasBackup = true,
            DwmAccentColor = ReadDword(DwmKeyPath, "AccentColor"),
            ColorizationColor = ReadDword(DwmKeyPath, "ColorizationColor"),
            ColorizationAfterglow = ReadDword(DwmKeyPath, "ColorizationAfterglow"),
            ColorPrevalence = ReadDword(PersonalizeKeyPath, "ColorPrevalence"),
            EnableTransparency = ReadDword(PersonalizeKeyPath, "EnableTransparency"),
            AccentColorMenu = ReadDword(AccentKeyPath, "AccentColorMenu"),
            StartColorMenu = ReadDword(AccentKeyPath, "StartColorMenu"),
            AccentPalette = ReadBinary(AccentKeyPath, "AccentPalette"),
        };
    }

    private static void WriteAccent(AccentColor color)
    {
        int abgr = PackAbgr(color);
        int argb = PackArgb(0xC4, color);
        WriteDword(DwmKeyPath, "AccentColor", abgr);
        WriteDword(DwmKeyPath, "ColorizationColor", argb);
        WriteDword(DwmKeyPath, "ColorizationAfterglow", argb);
        WriteDword(AccentKeyPath, "AccentColorMenu", abgr);
        WriteDword(AccentKeyPath, "StartColorMenu", abgr);
        WriteBinary(AccentKeyPath, "AccentPalette", BuildAccentPalette(color));
        WriteDword(PersonalizeKeyPath, "ColorPrevalence", 1);
    }

    private void WritePersonalize(bool enableTransparency)
    {
        WriteDword(PersonalizeKeyPath, "ColorPrevalence", 1);
        if (_state == null) return;

        if (enableTransparency)
        {
            if (_state.EnableTransparency != 1)
            {
                WriteDword(PersonalizeKeyPath, "EnableTransparency", 1);
                _state.TransparencyChanged = true;
            }
            else
            {
                _state.TransparencyChanged = false;
            }
        }
        else if (_state.TransparencyChanged)
        {
            RestoreValue(PersonalizeKeyPath, "EnableTransparency", _state.EnableTransparency);
            _state.TransparencyChanged = false;
        }
    }

    private void SaveState()
    {
        try
        {
            if (_state?.HasBackup != true) return;
            Directory.CreateDirectory(SettingsStore.Dir);
            File.WriteAllText(StatePath, JsonSerializer.Serialize(_state));
        }
        catch
        {
            // 状态写入失败不影响当前会话
        }
    }

    private void DeleteState()
    {
        _state = null;
        _currentColor = null;
        try { File.Delete(StatePath); } catch { }
    }

    private static void Broadcast(int colorizationColor)
    {
        try
        {
            IntPtr text = Marshal.StringToHGlobalUni("ImmersiveColorSet");
            try
            {
                NativeMethods.SendMessageTimeout(new IntPtr(HwndBroadcast), WmSettingChange,
                    IntPtr.Zero, text, SmtoAbortIfHung, 150, out _);
            }
            finally
            {
                Marshal.FreeHGlobal(text);
            }

            NativeMethods.SendMessageTimeout(new IntPtr(HwndBroadcast), WmDwmColorizationColorChanged,
                new IntPtr(colorizationColor), IntPtr.Zero, SmtoAbortIfHung, 150, out _);
        }
        catch
        {
            // 广播失败时注册表仍已更新，资源管理器下次刷新会读取
        }
    }

    private static int? ReadDword(string path, string name)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(path);
            return key?.GetValue(name) switch
            {
                int value => value,
                long value => unchecked((int)value),
                _ => null,
            };
        }
        catch
        {
            return null;
        }
    }

    private static byte[]? ReadBinary(string path, string name)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(path);
            return key?.GetValue(name) as byte[];
        }
        catch
        {
            return null;
        }
    }

    private static void WriteDword(string path, string name, int value)
    {
        using RegistryKey? key = Registry.CurrentUser.CreateSubKey(path);
        key?.SetValue(name, value, RegistryValueKind.DWord);
    }

    private static void WriteBinary(string path, string name, byte[] value)
    {
        using RegistryKey? key = Registry.CurrentUser.CreateSubKey(path);
        key?.SetValue(name, value, RegistryValueKind.Binary);
    }

    private static void RestoreValue(string path, string name, int? value)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.CreateSubKey(path);
            if (key == null) return;
            if (value.HasValue) key.SetValue(name, value.Value, RegistryValueKind.DWord);
            else key.DeleteValue(name, throwOnMissingValue: false);
        }
        catch
        {
            // 忽略单个值恢复失败
        }
    }

    private static void RestoreBinary(string path, string name, byte[]? value)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.CreateSubKey(path);
            if (key == null) return;
            if (value != null) key.SetValue(name, value, RegistryValueKind.Binary);
            else key.DeleteValue(name, throwOnMissingValue: false);
        }
        catch
        {
            // 忽略单个值恢复失败
        }
    }

    private static int PackAbgr(AccentColor color) =>
        unchecked((int)(0xFF000000u | ((uint)color.B << 16) | ((uint)color.G << 8) | color.R));

    private static int PackArgb(byte alpha, AccentColor color) =>
        unchecked((int)(((uint)alpha << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B));

    private static AccentColor FromAbgr(int abgr) =>
        new((byte)(abgr & 0xFF), (byte)((abgr >> 8) & 0xFF), (byte)((abgr >> 16) & 0xFF));

    private static byte[] BuildAccentPalette(AccentColor color)
    {
        RgbToHsl(color.R / 255.0, color.G / 255.0, color.B / 255.0, out double h, out double s, out _);
        (double Lightness, double SatScale)[] steps =
        {
            (0.86, 0.55), (0.75, 0.68), (0.63, 0.82), (0.52, 0.95),
            (0.42, 1.0), (0.30, 1.0), (0.18, 1.0), (0.26, 1.0),
        };
        byte[] palette = new byte[steps.Length * 4];
        for (int i = 0; i < steps.Length; i++)
        {
            AccentColor shade = FromHsl(h, Math.Clamp(s * steps[i].SatScale, 0.0, 1.0), steps[i].Lightness);
            palette[i * 4] = shade.R;
            palette[i * 4 + 1] = shade.G;
            palette[i * 4 + 2] = shade.B;
            palette[i * 4 + 3] = 0;
        }

        return palette;
    }

    private static bool TryExtractAccent(string? wallpaperPath, out AccentColor color)
    {
        color = default;
        if (!string.IsNullOrWhiteSpace(wallpaperPath) && File.Exists(wallpaperPath) &&
            TryExtractFromFile(wallpaperPath, out color))
        {
            return true;
        }

        return TryExtractFromSolidColor(out color);
    }

    private static bool TryExtractFromFile(string path, out AccentColor color)
    {
        color = default;
        try
        {
            using FileStream stream = new(path, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            bitmap.DecodePixelWidth = 128;
            bitmap.StreamSource = stream;
            bitmap.EndInit();

            var bgra = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
            int width = bgra.PixelWidth;
            int height = bgra.PixelHeight;
            if (width <= 0 || height <= 0) return false;

            uint[] pixels = new uint[width * height];
            bgra.CopyPixels(pixels, width * 4, 0);
            return ExtractFromPixels(pixels, out color);
        }
        catch
        {
            return false;
        }
    }

    private static bool ExtractFromPixels(uint[] pixels, out AccentColor color)
    {
        color = default;
        const int hueBins = 24;
        double[] binWeight = new double[hueBins];
        double[] binR = new double[hueBins];
        double[] binG = new double[hueBins];
        double[] binB = new double[hueBins];
        double neutralWeight = 0;
        double neutralR = 0, neutralG = 0, neutralB = 0;
        int sampled = 0;

        foreach (uint px in pixels)
        {
            if ((px >> 24) < 128) continue;
            int b = (int)(px & 0xFF);
            int g = (int)((px >> 8) & 0xFF);
            int r = (int)((px >> 16) & 0xFF);
            sampled++;

            double rf = r / 255.0;
            double gf = g / 255.0;
            double bf = b / 255.0;
            double max = Math.Max(rf, Math.Max(gf, bf));
            double min = Math.Min(rf, Math.Min(gf, bf));
            double delta = max - min;
            double lum = 0.299 * rf + 0.587 * gf + 0.114 * bf;
            double sat = max > 1e-6 ? delta / max : 0;

            if (lum > 0.08 && lum < 0.92)
            {
                neutralWeight += 1;
                neutralR += r;
                neutralG += g;
                neutralB += b;
            }

            if (sat < 0.14 || lum < 0.07 || lum > 0.93) continue;
            double hue;
            if (delta < 1e-6) hue = 0;
            else if (max == rf) hue = 60 * (((gf - bf) / delta) % 6);
            else if (max == gf) hue = 60 * (((bf - rf) / delta) + 2);
            else hue = 60 * (((rf - gf) / delta) + 4);
            if (hue < 0) hue += 360;

            int bin = (int)(hue / (360.0 / hueBins)) % hueBins;
            double weight = Math.Pow(sat, 1.6) * (0.35 + lum * 0.9);
            binWeight[bin] += weight;
            binR[bin] += r * weight;
            binG[bin] += g * weight;
            binB[bin] += b * weight;
        }

        if (sampled == 0) return false;

        // 平滑相邻色相桶，避免主色被拆到两个桶
        int best = -1;
        double bestScore = 0;
        for (int i = 0; i < hueBins; i++)
        {
            double score = binWeight[i] + 0.45 * (binWeight[(i + hueBins - 1) % hueBins] +
                                                  binWeight[(i + 1) % hueBins]);
            if (score > bestScore)
            {
                bestScore = score;
                best = i;
            }
        }

        if (best < 0 || bestScore < 1e-4)
        {
            // 没有明显彩色区域：使用壁纸中性平均色
            if (neutralWeight < 1e-6) return false;
            RgbToHsl(neutralR / neutralWeight / 255.0, neutralG / neutralWeight / 255.0,
                neutralB / neutralWeight / 255.0, out double nh, out double ns, out double nl);
            ns = Math.Clamp(ns, 0.08, 0.35);
            nl = Math.Clamp(nl, 0.38, 0.58);
            color = FromHsl(nh, ns, nl);
            return true;
        }

        double totalWeight = 0, sumR = 0, sumG = 0, sumB = 0;
        for (int offset = -1; offset <= 1; offset++)
        {
            int i = (best + offset + hueBins) % hueBins;
            double rawWeight = binWeight[i];
            if (rawWeight <= 0) continue;
            double weight = rawWeight * (offset == 0 ? 1.0 : 0.55);
            sumR += binR[i] / rawWeight * weight;
            sumG += binG[i] / rawWeight * weight;
            sumB += binB[i] / rawWeight * weight;
            totalWeight += weight;
        }

        if (totalWeight <= 0) return false;
        RgbToHsl(sumR / totalWeight / 255.0, sumG / totalWeight / 255.0,
            sumB / totalWeight / 255.0, out double hue2, out double sat2, out double lum2);
        double targetSat = Math.Clamp(Math.Max(sat2, 0.42), 0.42, 0.78);
        double targetLum = Math.Clamp(lum2, 0.40, 0.58);
        color = FromHsl(hue2, targetSat, targetLum);
        return true;
    }

    private static bool TryExtractFromSolidColor(out AccentColor color)
    {
        color = default;
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Colors");
            if (key?.GetValue("Background") is not string background) return false;
            string[] parts = background.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 3 ||
                !byte.TryParse(parts[0], out byte r) ||
                !byte.TryParse(parts[1], out byte g) ||
                !byte.TryParse(parts[2], out byte b))
            {
                return false;
            }

            RgbToHsl(r / 255.0, g / 255.0, b / 255.0, out double h, out double s, out double l);
            s = Math.Clamp(s, 0.10, 0.78);
            l = Math.Clamp(l, 0.36, 0.58);
            color = FromHsl(h, s, l);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void RgbToHsl(double r, double g, double b, out double h, out double s, out double l)
    {
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        l = (max + min) / 2;
        double delta = max - min;
        if (delta < 1e-6)
        {
            h = 0;
            s = 0;
            return;
        }

        s = l > 0.5 ? delta / (2 - max - min) : delta / (max + min);
        if (max == r) h = 60 * (((g - b) / delta) % 6);
        else if (max == g) h = 60 * (((b - r) / delta) + 2);
        else h = 60 * (((r - g) / delta) + 4);
        if (h < 0) h += 360;
    }

    private static AccentColor FromHsl(double h, double s, double l)
    {
        h = ((h % 360) + 360) % 360;
        s = Math.Clamp(s, 0.0, 1.0);
        l = Math.Clamp(l, 0.0, 1.0);
        double c = (1 - Math.Abs(2 * l - 1)) * s;
        double x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        double m = l - c / 2;
        double r, g, b;
        if (h < 60) { r = c; g = x; b = 0; }
        else if (h < 120) { r = x; g = c; b = 0; }
        else if (h < 180) { r = 0; g = c; b = x; }
        else if (h < 240) { r = 0; g = x; b = c; }
        else if (h < 300) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }

        return new AccentColor(
            (byte)Math.Clamp(Math.Round((r + m) * 255), 0, 255),
            (byte)Math.Clamp(Math.Round((g + m) * 255), 0, 255),
            (byte)Math.Clamp(Math.Round((b + m) * 255), 0, 255));
    }

    private sealed class AccentState
    {
        public bool HasBackup { get; set; }
        public int? DwmAccentColor { get; set; }
        public int? ColorizationColor { get; set; }
        public int? ColorizationAfterglow { get; set; }
        public int? ColorPrevalence { get; set; }
        public int? EnableTransparency { get; set; }
        public int? AccentColorMenu { get; set; }
        public int? StartColorMenu { get; set; }
        public byte[]? AccentPalette { get; set; }
        public int AppliedAccentColor { get; set; }
        public string AppliedHex { get; set; } = string.Empty;
        public bool AppliedTransparency { get; set; }
        public bool TransparencyChanged { get; set; }
    }
}
