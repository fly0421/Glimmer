using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Glimmer.Engine;
using Glimmer.Services;
using Glimmer.Windows;

namespace Glimmer.Models;

public static class SettingsStore
{
    private static readonly Lazy<string> DataDirectory = new(AppDataDirectory.Resolve);
    public static string Dir => DataDirectory.Value;

    public static string FilePath => Path.Combine(Dir, "settings.json");

    public static bool Exists => File.Exists(FilePath);

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return Sanitize(new AppSettings());
            return FromJson(File.ReadAllText(FilePath));
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static AppSettings FromJson(string json)
    {
        try
        {
            return ParseStrict(json);
        }
        catch
        {
            return new AppSettings();
        }
    }

    internal static AppSettings ParseStrict(string json) =>
        Sanitize(JsonSerializer.Deserialize<AppSettings>(json, Options) ??
            throw new InvalidDataException("备份缺少配置。"));

    public static string ToJson(AppSettings settings)
    {
        settings.BuiltinWallpaperCatalogVersion = 2;
        return JsonSerializer.Serialize(settings, Options);
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(FilePath, ToJson(settings));
        }
        catch
        {
            // 忽略配置写入失败(只读目录等),不影响运行
        }
    }

    private static AppSettings Sanitize(AppSettings s)
    {
        s.DesktopNotes = (s.DesktopNotes ?? new()).Where(n => n != null).ToList();
        var noteIds = new System.Collections.Generic.HashSet<string>();
        foreach (var note in s.DesktopNotes)
        {
            if (string.IsNullOrWhiteSpace(note.Id) || !noteIds.Add(note.Id))
            { note.Id = Guid.NewGuid().ToString("N"); noteIds.Add(note.Id); }
            note.Title ??= "新便签"; note.Text ??= "";
            note.Tasks = (note.Tasks ?? new()).Where(t => t != null).ToList();
            foreach (var task in note.Tasks) task.Text ??= "";
            note.Paper = Math.Clamp(note.Paper, 0, 3);
            note.Opacity = Clamp(note.Opacity, .35, 1, .96);
            note.Width = Clamp(note.Width, 260, 700, 310);
            note.Height = Clamp(note.Height, 260, 900, 390);
            if (note.Left is double left && !double.IsFinite(left)) note.Left = null;
            if (note.Top is double top && !double.IsFinite(top)) note.Top = null;
        }
        s.ApplicationRules = (s.ApplicationRules ?? new()).Where(r => r != null).ToList();
        var ruleIds = new System.Collections.Generic.HashSet<string>();
        foreach (var rule in s.ApplicationRules)
        {
            if (string.IsNullOrWhiteSpace(rule.Id) || !ruleIds.Add(rule.Id))
            { rule.Id = Guid.NewGuid().ToString("N"); ruleIds.Add(rule.Id); }
            rule.ProcessName = ApplicationRule.NormalizeProcessName(rule.ProcessName);
            rule.Name ??= "";
            if (rule.FpsLimit is not (0 or 15 or 30 or 60 or 120 or 240)) rule.FpsLimit = 0;
        }
        if (!Enum.IsDefined(s.Layout)) s.Layout = ThemeLayout.FullScreen;
        if (!Enum.IsDefined(s.SurpriseFrequency)) s.SurpriseFrequency = SurpriseFrequency.Normal;
        s.ThemeColorVariants = (s.ThemeColorVariants ?? new())
            .Where(p => Enum.IsDefined(p.Key) && p.Value is >= 0 and <= 2)
            .ToDictionary(p => p.Key, p => p.Value);
        s.SizeScale = Clamp(s.SizeScale, 0.3, 3.0, 1.0);
        s.FavoriteThemes = (s.FavoriteThemes ?? new()).Where(t => Enum.IsDefined(t)).Distinct().ToList();
        var wallpaperKeys = Enumerable.Range(0, BuiltinWallpaperCatalog.Count).Select(BuiltinWallpaperCatalog.Key).ToHashSet();
        s.FavoriteWallpapers = (s.FavoriteWallpapers ?? new()).Where(wallpaperKeys.Contains).Distinct().ToList();
        s.ExcludedWallpapers = (s.ExcludedWallpapers ?? new()).Where(wallpaperKeys.Contains).Distinct().ToList();
        s.Density = (int)Clamp(s.Density, 0, 600, 140);
        s.Speed = Clamp(s.Speed, 0.2, 3.0, 1.0);
        s.WindAngle = Clamp(s.WindAngle, 0, 360, 15);
        s.Opacity = Clamp(s.Opacity, 0.1, 1.0, 0.9);
        s.TrailSize = Clamp(s.TrailSize, 0.3, 3.0, 1.0);
        s.TrailDensity = Clamp(s.TrailDensity, 0.2, 3.0, 1.0);
        s.TrailLife = Clamp(s.TrailLife, 0.3, 2.0, 1.0);
        s.TrailOpacity = Clamp(s.TrailOpacity, 0.1, 1.0, 1.0);
        s.SpriteSize = Clamp(s.SpriteSize, 8, 128, 32);
        s.MusicSensitivity = Clamp(s.MusicSensitivity, 0.3, 3.0, 1.0);
        s.MusicBurstSize = Clamp(s.MusicBurstSize, 0.3, 3.0, 1.0);
        s.MusicBurstCount = Clamp(s.MusicBurstCount, 0.2, 3.0, 1.0);
        s.MusicBurstLife = Clamp(s.MusicBurstLife, 0.3, 2.0, 1.0);
        s.ClickBurstSize = Clamp(s.ClickBurstSize, 0.3, 3.0, 1.0);
        s.ClickBurstCount = Clamp(s.ClickBurstCount, 0.2, 3.0, 1.0);
        s.ClickBurstSpeed = Clamp(s.ClickBurstSpeed, 0.3, 3.0, 1.0);
        s.ClickBurstLife = Clamp(s.ClickBurstLife, 0.3, 2.0, 1.0);
        s.PetSize = Clamp(s.PetSize, 6, 64, 18);
        s.PetFollowSpeed = Clamp(s.PetFollowSpeed, 0.3, 3.0, 1.0);
        s.PetOpacity = Clamp(s.PetOpacity, 0.1, 1.0, 1.0);
        s.PetTrailAmount = Clamp(s.PetTrailAmount, 0.2, 3.0, 1.0);
        s.FestivalLastDate ??= string.Empty;
        s.WeatherApiKey = (s.WeatherApiKey ?? string.Empty).Trim();
        s.WeatherProvince = (s.WeatherProvince ?? string.Empty).Trim();
        s.WeatherCity = (s.WeatherCity ?? string.Empty).Trim();
        s.WeatherDistrict = (s.WeatherDistrict ?? string.Empty).Trim();
        if (s.WeatherApiKey.Length > 128) s.WeatherApiKey = s.WeatherApiKey[..128];
        if (s.WeatherProvince.Length > 40) s.WeatherProvince = s.WeatherProvince[..40];
        if (s.WeatherCity.Length > 40) s.WeatherCity = s.WeatherCity[..40];
        if (s.WeatherDistrict.Length > 40) s.WeatherDistrict = s.WeatherDistrict[..40];
        s.WeatherDesktopX = Clamp(s.WeatherDesktopX, 0.0, 1.0, 0.72);
        s.WeatherDesktopY = Clamp(s.WeatherDesktopY, 0.0, 1.0, 0.10);
        s.WeatherDesktopOpacity = Clamp(s.WeatherDesktopOpacity, 0.2, 1.0, 0.92);
        s.WeatherDesktopScale = Clamp(s.WeatherDesktopScale, 0.6, 2.5, 1.0);
        s.WeatherTaskbarOffsetX = Clamp(s.WeatherTaskbarOffsetX, 0, 2000, 420);
        s.WeatherTaskbarScale = Clamp(s.WeatherTaskbarScale, 0.6, 2.0, 1.0);
        if (!Enum.IsDefined(s.WeatherWidgetLayout)) s.WeatherWidgetLayout = WeatherWidgetLayout.Standard;
        if (!Enum.IsDefined(s.MonitorHistoryLayout)) s.MonitorHistoryLayout = MonitorHistoryLayout.SharedChart;
        if (!System.Enum.IsDefined(typeof(WeatherSkin), s.WeatherDesktopSkin))
        {
            s.WeatherDesktopSkin = WeatherSkin.Dark;
        }
        s.SystemMonitorOffsetX = Clamp(s.SystemMonitorOffsetX, 0, 2000, 240);
        if (s.BuiltinWallpaperCatalogVersion < 1)
        {
            // 旧列表的 02、03 已删除，其后的索引依次前移两位。
            s.BuiltinWallpaperIndex = s.BuiltinWallpaperIndex switch
            {
                2 or 3 => 1,
                >= 4 => s.BuiltinWallpaperIndex - 2,
                _ => s.BuiltinWallpaperIndex,
            };
            s.BuiltinWallpaperCatalogVersion = 1;
        }
        if (s.BuiltinWallpaperCatalogVersion < 2)
        {
            if (s.BuiltinWallpaperIndex > 17) s.BuiltinWallpaperIndex--;
            s.BuiltinWallpaperCatalogVersion = 2;
        }
        s.BuiltinWallpaperIndex = Math.Clamp(s.BuiltinWallpaperIndex, 0, BuiltinWallpaperCatalog.Count - 1);
        s.SystemMonitorScale = Clamp(s.SystemMonitorScale, 0.6, 2.0, 1.0);
        if (!System.Enum.IsDefined(typeof(SystemMonitorSkin), s.SystemMonitorSkin))
        {
            s.SystemMonitorSkin = SystemMonitorSkin.Dark;
        }
        s.WindowWidth = Clamp(s.WindowWidth, 720, 10000, 960.8);
        s.WindowHeight = Clamp(s.WindowHeight, 560, 10000, 780.8);
        s.NightStart = NormalizeTime(s.NightStart, "23:00");
        s.NightEnd = NormalizeTime(s.NightEnd, "07:00");
        s.AutoShutdownTime = NormalizeTime(s.AutoShutdownTime, "23:00");
        if (s.Fps != 30 && s.Fps != 60 && s.Fps != 120 && s.Fps != 240) s.Fps = 60;
        if (!System.Enum.IsDefined(typeof(TrayIconKind), s.TrayIcon)) s.TrayIcon = TrayIconKind.Snowflake;
        if (!System.Enum.IsDefined(typeof(UiTheme), s.UiTheme)) s.UiTheme = UiTheme.Light;
        if (!System.Enum.IsDefined(typeof(ScenePreset), s.ScenePreset)) s.ScenePreset = ScenePreset.None;
        if (!System.Enum.IsDefined(typeof(ThemeKind), s.TimeThemeMorning)) s.TimeThemeMorning = ThemeKind.GodRays;
        if (!System.Enum.IsDefined(typeof(ThemeKind), s.TimeThemeDay)) s.TimeThemeDay = ThemeKind.CloudSea;
        if (!System.Enum.IsDefined(typeof(ThemeKind), s.TimeThemeEvening)) s.TimeThemeEvening = ThemeKind.Ember;
        if (!System.Enum.IsDefined(typeof(ThemeKind), s.TimeThemeNight)) s.TimeThemeNight = ThemeKind.StarTrails;
        if (s.FocusMinutes != 15 && s.FocusMinutes != 25 && s.FocusMinutes != 45 && s.FocusMinutes != 60)
        {
            s.FocusMinutes = 25;
        }
        if (s.SedentaryIntervalMinutes < 5 || s.SedentaryIntervalMinutes > 240) s.SedentaryIntervalMinutes = 45;
        if (s.CustomReminderIntervalMinutes < 1 || s.CustomReminderIntervalMinutes > 240) s.CustomReminderIntervalMinutes = 30;
        s.CustomReminderText = (s.CustomReminderText ?? string.Empty).Trim();
        if (s.CustomReminderText.Length > 200) s.CustomReminderText = s.CustomReminderText[..200];
        s.CustomReminders = (s.CustomReminders ?? new()).Where(r => r != null).ToList();
        if (!s.CustomRemindersMigrated)
        {
            if (s.CustomReminders.Count == 0 && s.CustomReminderDueAt.HasValue)
                s.CustomReminders.Add(new CustomReminder { Title = "自定义提醒", Text = s.CustomReminderText,
                    DueAt = s.CustomReminderDueAt.Value, Enabled = s.CustomReminderEnabled, Delivered = s.CustomReminderDelivered });
            s.CustomRemindersMigrated = true;
        }
        var reminderIds = new System.Collections.Generic.HashSet<string>();
        if (s.LegacyCursorAppearance is CursorPalette legacyPalette && Enum.IsDefined(legacyPalette))
            s.CursorPalette = legacyPalette;
        s.LegacyCursorAppearance = null;
        if (!Enum.IsDefined(s.CursorPalette)) s.CursorPalette = CursorPalette.DesktopAssistant;
        s.CursorSize = Math.Clamp(s.CursorSize, 24, 64);
        s.CursorHaloSize = Math.Clamp(s.CursorHaloSize, 48, 256);
        foreach (var reminder in s.CustomReminders)
        {
            if (string.IsNullOrWhiteSpace(reminder.Id) || !reminderIds.Add(reminder.Id))
            { reminder.Id = Guid.NewGuid().ToString("N"); reminderIds.Add(reminder.Id); }
            reminder.Title = (reminder.Title ?? "").Trim();
            if (reminder.Title.Length == 0) reminder.Title = "自定义提醒";
            if (reminder.Title.Length > 40) reminder.Title = reminder.Title[..40];
            reminder.Text = (reminder.Text ?? "").Trim();
            if (reminder.Text.Length > 200) reminder.Text = reminder.Text[..200];
        }
        if (s.WaterIntervalMinutes < 5 || s.WaterIntervalMinutes > 240) s.WaterIntervalMinutes = 60;
        s.AmbientVolume = (int)Clamp(s.AmbientVolume, 0, 100, 45);
        if (!Enum.IsDefined(s.AmbientFixedScene) || s.AmbientFixedScene == AmbientScene.None)
            s.AmbientFixedScene = AmbientScene.Rain;
        if (s.CountdownTheme.HasValue && !System.Enum.IsDefined(typeof(ThemeKind), s.CountdownTheme.Value))
        {
            s.CountdownTheme = null;
        }
        s.CountdownTitle = (s.CountdownTitle ?? string.Empty).Trim();
        if (s.CountdownTitle.Length > 24) s.CountdownTitle = s.CountdownTitle[..24];
        if (s.CountdownTitle.Length == 0) s.CountdownTitle = "重要日子";
        s.CountdownTarget = (s.CountdownTarget ?? string.Empty).Trim();
        if (s.CountdownTarget.Length > 32) s.CountdownTarget = s.CountdownTarget[..32];
        s.CountdownDesktopX = Clamp(s.CountdownDesktopX, 0.0, 1.0, 0.05);
        s.CountdownDesktopY = Clamp(s.CountdownDesktopY, 0.0, 1.0, 0.08);
        s.CountdownOpacity = Clamp(s.CountdownOpacity, 0.2, 1.0, 0.9);
        s.CountdownScale = Clamp(s.CountdownScale, 0.6, 2.2, 1.0);
        s.CountdownCelebratedKey ??= string.Empty;
        s.CountdownThemeKey ??= string.Empty;

        // 旧版单条倒计时迁移到列表
        s.Countdowns ??= new System.Collections.Generic.List<CountdownItem>();
        if (s.Countdowns.Count == 0 &&
            !string.IsNullOrWhiteSpace(s.CountdownTarget) &&
            Glimmer.Services.EffectHost.TryParseCountdownTarget(s.CountdownTarget, out _, out _))
        {
            s.Countdowns.Add(new CountdownItem
            {
                Title = s.CountdownTitle,
                Target = s.CountdownTarget,
                Celebrate = s.CountdownCelebrate,
                Theme = s.CountdownTheme,
                CelebratedKey = s.CountdownCelebratedKey,
                ThemeKey = s.CountdownThemeKey,
            });
        }

        s.Countdowns = s.Countdowns
            .Where(i => i != null)
            .Take(30)
            .ToList();
        foreach (CountdownItem item in s.Countdowns)
        {
            item.Title = (item.Title ?? string.Empty).Trim();
            if (item.Title.Length > 24) item.Title = item.Title[..24];
            if (item.Title.Length == 0) item.Title = "重要日子";
            item.Target = (item.Target ?? string.Empty).Trim();
            if (item.Target.Length > 32) item.Target = item.Target[..32];
            if (item.Theme.HasValue && !System.Enum.IsDefined(typeof(ThemeKind), item.Theme.Value))
            {
                item.Theme = null;
            }
            item.CelebratedKey ??= string.Empty;
            item.ThemeKey ??= string.Empty;
        }
        s.Countdowns.RemoveAll(i =>
            string.IsNullOrWhiteSpace(i.Target) ||
            !Glimmer.Services.EffectHost.TryParseCountdownTarget(i.Target, out _, out _));
        if (!System.Enum.IsDefined(typeof(WeatherSkin), s.CountdownSkin)) s.CountdownSkin = WeatherSkin.Dark;
        if (s.CountdownCycleSeconds != 0 && s.CountdownCycleSeconds != 5 &&
            s.CountdownCycleSeconds != 10 && s.CountdownCycleSeconds != 15 && s.CountdownCycleSeconds != 30)
        {
            s.CountdownCycleSeconds = 0;
        }
        s.CatPetSize = Clamp(s.CatPetSize, 20, 220, 120);
        if (!System.Enum.IsDefined(typeof(CatPetPosition), s.CatPetPosition))
        {
            s.CatPetPosition = CatPetPosition.BottomRight;
        }
        if (!CatPetView.IsCompanionSkin(s.CatPetSkin))
        {
            s.CatPetSkin = CatPetSkin.CompanionCat;
        }
        if (!double.IsFinite(s.CatPetCustomLeft) || !double.IsFinite(s.CatPetCustomTop))
        {
            s.CatPetCustomPosition = false;
            s.CatPetCustomLeft = 0;
            s.CatPetCustomTop = 0;
        }
        s.CatPetCustomLeft = Clamp(s.CatPetCustomLeft, -20000, 20000, 0);
        s.CatPetCustomTop = Clamp(s.CatPetCustomTop, -20000, 20000, 0);
        s.TypingParticleSize = Clamp(s.TypingParticleSize, 0.3, 4.0, 2.0);
        if (!System.Enum.IsDefined(typeof(TypingParticlePosition), s.TypingParticlePosition))
        {
            s.TypingParticlePosition = TypingParticlePosition.Random;
        }

        s.RotationThemes ??= new System.Collections.Generic.List<ThemeKind>();
        s.RotationThemes = s.RotationThemes
            .Where(t => System.Enum.IsDefined(typeof(ThemeKind), t))
            .Distinct()
            .ToList();
        if (s.RotationThemes.Count > 0 && (s.RotationIndex < 0 || s.RotationIndex >= s.RotationThemes.Count))
        {
            s.RotationIndex = 0;
        }

        s.ActiveDisplayLayout ??= "";
        s.DisplayLayouts ??= new();
        foreach (var key in s.DisplayLayouts.Keys.ToArray())
        {
            var profile = s.DisplayLayouts[key];
            if (profile == null || string.IsNullOrWhiteSpace(key) || key.Length > 4096)
            {
                s.DisplayLayouts.Remove(key);
                continue;
            }
            profile.Notes ??= new();
            profile.Monitors ??= new();
            profile.Monitors.RemoveAll(m => m == null || string.IsNullOrWhiteSpace(m.DeviceName));
            foreach (var monitor in profile.Monitors)
            {
                monitor.DensityScale = Clamp(monitor.DensityScale, 0.2, 3, 1);
                if (monitor.Theme is { } theme && !Enum.IsDefined(theme)) monitor.Theme = null;
            }
            profile.WeatherX = Clamp(profile.WeatherX, 0, 1, .72);
            profile.WeatherY = Clamp(profile.WeatherY, 0, 1, .10);
            profile.CountdownX = Clamp(profile.CountdownX, 0, 1, .05);
            profile.CountdownY = Clamp(profile.CountdownY, 0, 1, .08);
            profile.MonitorOffset = Clamp(profile.MonitorOffset, 0, 2000, 240);
            profile.WeatherTaskbarOffset = Clamp(profile.WeatherTaskbarOffset, 0, 2000, 420);
            foreach (var noteId in profile.Notes.Keys.ToArray())
            {
                var position = profile.Notes[noteId];
                if (position == null) { profile.Notes.Remove(noteId); continue; }
                profile.Notes[noteId] = new NotePlacement(
                    position.Left is double left && double.IsFinite(left) ? left : null,
                    position.Top is double top && double.IsFinite(top) ? top : null,
                    Clamp(position.Width, 260, 700, 310), Clamp(position.Height, 260, 900, 390));
            }
        }
        s.Monitors ??= new System.Collections.Generic.List<MonitorConfig>();
        s.Monitors.RemoveAll(m => m == null || string.IsNullOrWhiteSpace(m.DeviceName));
        foreach (MonitorConfig monitor in s.Monitors)
        {
            monitor.DensityScale = Clamp(monitor.DensityScale, 0.1, 3.0, 1.0);
        }

        s.ThemeProfiles ??= new System.Collections.Generic.List<ThemeProfile>();
        s.ThemeProfiles = s.ThemeProfiles
            .Where(p => p != null && System.Enum.IsDefined(typeof(ThemeKind), p.Theme))
            .GroupBy(p => p.Theme)
            .Select(g => g.First())
            .ToList();

        foreach (ThemeProfile profile in s.ThemeProfiles)
        {
            if (!Enum.IsDefined(profile.Layout)) profile.Layout = ThemeLayout.FullScreen;
            if (!Enum.IsDefined(profile.SurpriseFrequency)) profile.SurpriseFrequency = SurpriseFrequency.Normal;
            profile.SizeScale = Clamp(profile.SizeScale, 0.3, 3.0, 1.0);
            profile.Density = (int)Clamp(profile.Density, 0, 600, 140);
            profile.Speed = Clamp(profile.Speed, 0.2, 3.0, 1.0);
            profile.WindAngle = Clamp(profile.WindAngle, 0, 360, 15);
            profile.Opacity = Clamp(profile.Opacity, 0.1, 1.0, 0.9);
            profile.ClickBurstSize = Clamp(profile.ClickBurstSize, 0.3, 3.0, 1.0);
            profile.ClickBurstCount = Clamp(profile.ClickBurstCount, 0.2, 3.0, 1.0);
            profile.ClickBurstSpeed = Clamp(profile.ClickBurstSpeed, 0.3, 3.0, 1.0);
            profile.ClickBurstLife = Clamp(profile.ClickBurstLife, 0.3, 2.0, 1.0);
            profile.MusicSensitivity = Clamp(profile.MusicSensitivity, 0.3, 3.0, 1.0);
            profile.MusicBurstSize = Clamp(profile.MusicBurstSize, 0.3, 3.0, 1.0);
            profile.MusicBurstCount = Clamp(profile.MusicBurstCount, 0.2, 3.0, 1.0);
            profile.MusicBurstLife = Clamp(profile.MusicBurstLife, 0.3, 2.0, 1.0);
            profile.PetSize = Clamp(profile.PetSize, 6, 64, 18);
            profile.PetFollowSpeed = Clamp(profile.PetFollowSpeed, 0.3, 3.0, 1.0);
            profile.PetOpacity = Clamp(profile.PetOpacity, 0.1, 1.0, 1.0);
            profile.PetTrailAmount = Clamp(profile.PetTrailAmount, 0.2, 3.0, 1.0);
        }

        return s;
    }

    private static string NormalizeTime(string? value, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            string[] parts = value.Trim().Split(':');
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out int hour) && hour is >= 0 and <= 23 &&
                int.TryParse(parts[1], out int minute) && minute is >= 0 and <= 59)
            {
                return $"{hour:00}:{minute:00}";
            }
        }

        return fallback;
    }

    private static double Clamp(double value, double min, double max, double fallback)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) return fallback;
        return Math.Clamp(value, min, max);
    }
}
