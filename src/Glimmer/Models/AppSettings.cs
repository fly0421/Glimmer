using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Glimmer.Engine;
using Glimmer.Services;

namespace Glimmer.Models;

public enum DisplayMode
{
    /// <summary>挂到 Explorer 的 WorkerW,只显示在桌面,位于图标下方。</summary>
    DesktopLayer = 0,

    /// <summary>置顶全屏、点击穿透,所有窗口上方都可见。</summary>
    Overlay = 1,
}

public enum RotationInterval
{
    Launch = 0,
    Hourly = 1,
    Daily = 2,
}

public enum ScenePreset
{
    None = 0,
    Focus = 1,
    Night = 2,
    Party = 3,
    Rainy = 4,
    Minimal = 5,
}

public enum UiTheme
{
    Dark = 0,
    Light = 1,
    Green = 2,
    Sunset = 3,
    Ocean = 4,
    Lavender = 5,
    Midnight = 6,
    Sakura = 7,
    Forest = 8,
    Coffee = 9,
    Cyber = 10,
    Aurora = 11,
    Mint = 12,
    Peach = 13,
    RoseGold = 14,
    IceBlue = 15,
    Grape = 16,
    Sand = 17,
    Slate = 18,
    Crimson = 19,
}

public enum WeatherWidgetLayout
{
    Standard,
    SingleLine,
    LargeTemperature,
    ThreeDays,
}

public enum MonitorHistoryLayout
{
    SharedChart,
    SplitLines,
    Bars,
}

public enum WeatherSkin
{
    Dark = 0,
    Light = 1,
    Neon = 2,
    Warm = 3,
    Minimal = 4,
    Aurora = 5,
    Sakura = 6,
    Ocean = 7,
    Cyber = 8,
    Starry = 9,
    Mint = 10,
    Peach = 11,
    RoseGold = 12,
    IceBlue = 13,
    Grape = 14,
    Sand = 15,
    Slate = 16,
    Crimson = 17,
    MistWhite = 18,
    CharcoalGlass = 19,
    MoonlightBlue = 20,
}

public enum SystemMonitorSkin
{
    Dark = 0,
    Light = 1,
    Neon = 2,
    Sakura = 3,
    Ocean = 4,
    Forest = 5,
    Sunset = 6,
    Cyber = 7,
    Glass = 8,
    Transparent = 9,
    Mint = 10,
    Peach = 11,
    RoseGold = 12,
    IceBlue = 13,
    Grape = 14,
    Sand = 15,
    Slate = 16,
    Crimson = 17,
    MistWhite = 18,
    CharcoalGlass = 19,
    MoonlightBlue = 20,
}

public enum TrayIconKind
{
    Snowflake = 0,
    Sparkle = 1,
    Firefly = 2,
    Leaf = 3,
    Bubble = 4,
    Planet = 5,
    Moon = 6,
    Cloud = 7,
    Heart = 8,
    Diamond = 9,
    Flame = 10,
    Bolt = 11,
}

public sealed class MonitorConfig
{
    /// <summary>显示器设备名(如 \\.\DISPLAY1)。</summary>
    public string DeviceName { get; set; } = string.Empty;

    public bool Enabled { get; set; } = true;

    /// <summary>为 null 时跟随全局主题。</summary>
    public ThemeKind? Theme { get; set; }

    /// <summary>相对全局密度的倍率。</summary>
    public double DensityScale { get; set; } = 1.0;
}

/// <summary>单个主题对应的粒子与轨迹参数。</summary>
public sealed class ThemeProfile
{
    public ThemeLayout Layout { get; set; }
    public bool SurprisesEnabled { get; set; }
    public SurpriseFrequency SurpriseFrequency { get; set; } = SurpriseFrequency.Normal;
    public ThemeKind Theme { get; set; }

    public double SizeScale { get; set; } = 1.0;

    public int Density { get; set; } = 140;

    public double Speed { get; set; } = 1.0;

    public double WindAngle { get; set; } = 15;

    public double Opacity { get; set; } = 0.9;

    public double ClickBurstSize { get; set; } = 1.0;

    public double ClickBurstCount { get; set; } = 1.0;

    public double ClickBurstSpeed { get; set; } = 1.0;

    public double ClickBurstLife { get; set; } = 1.0;

    public double MusicSensitivity { get; set; } = 1.0;

    public double MusicBurstSize { get; set; } = 1.0;

    public double MusicBurstCount { get; set; } = 1.0;

    public double MusicBurstLife { get; set; } = 1.0;

    public double PetSize { get; set; } = 18;

    public double PetFollowSpeed { get; set; } = 1.0;

    public double PetOpacity { get; set; } = 1.0;

    public double PetTrailAmount { get; set; } = 1.0;

    public bool GestureDoubleClick { get; set; } = true;

    public bool GestureDragRibbon { get; set; } = true;

    public bool GestureRightRipple { get; set; } = true;

    public bool TimeMood { get; set; } = true;
}

public sealed class AppSettings
{
    public bool DesktopNotesEnabled { get; set; } = true;
    public int DesktopReminderVersion { get; set; }
    public List<DesktopNote> DesktopNotes { get; set; } = new();
    public bool ApplicationRulesEnabled { get; set; } = true;
    public List<ApplicationRule> ApplicationRules { get; set; } = new();
    public ThemeLayout Layout { get; set; }
    public bool SurprisesEnabled { get; set; }
    public SurpriseFrequency SurpriseFrequency { get; set; } = SurpriseFrequency.Normal;
    public Dictionary<ThemeKind, int> ThemeColorVariants { get; set; } = new();

    public int ColorVariantFor(ThemeKind theme) => ThemeColorVariants.TryGetValue(theme, out int value) && value is 1 or 2 ? value : 0;

    public bool Enabled { get; set; } = true;

    public DisplayMode Mode { get; set; } = DisplayMode.DesktopLayer;

    public ThemeKind Theme { get; set; } = ThemeKind.Snow;

    /// <summary>粒子大小倍率 0.3 - 3.0</summary>
    public double SizeScale { get; set; } = 1.0;

    /// <summary>粒子数量 20 - 600</summary>
    public int Density { get; set; } = 140;

    /// <summary>速度倍率 0.2 - 3.0</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>风向角度,0=向下,90=向右,180=向上,270=向左</summary>
    public double WindAngle { get; set; } = 15;

    /// <summary>整体不透明度 0.1 - 1.0</summary>
    public double Opacity { get; set; } = 0.9;

    /// <summary>帧率上限 30 / 60 / 120 / 240</summary>
    public int Fps { get; set; } = 60;

    public bool TrailEnabled { get; set; } = true;

    /// <summary>轨迹粒子大小倍率 0.3 - 3.0</summary>
    public double TrailSize { get; set; } = 1.0;

    /// <summary>轨迹密度倍率 0.2 - 3.0</summary>
    public double TrailDensity { get; set; } = 1.0;

    /// <summary>轨迹存活时间倍率 0.3 - 2.0</summary>
    public double TrailLife { get; set; } = 1.0;

    /// <summary>轨迹不透明度 0.1 - 1.0</summary>
    public double TrailOpacity { get; set; } = 1.0;

    /// <summary>鼠标按下时在光标处炸开粒子</summary>
    public bool ClickEffects { get; set; } = true;

    /// <summary>点击粒子的尺寸倍率。</summary>
    public double ClickBurstSize { get; set; } = 1.0;

    /// <summary>点击粒子的数量倍率。</summary>
    public double ClickBurstCount { get; set; } = 1.0;

    /// <summary>点击粒子的扩散速度倍率。</summary>
    public double ClickBurstSpeed { get; set; } = 1.0;

    /// <summary>点击粒子的存活时间倍率。</summary>
    public double ClickBurstLife { get; set; } = 1.0;

    /// <summary>夜间时间段内暂停全部特效</summary>
    public bool NightPauseEnabled { get; set; } = false;

    public string NightStart { get; set; } = "23:00";

    public string NightEnd { get; set; } = "07:00";

    /// <summary>电池供电时降低帧率与粒子密度</summary>
    public bool BatterySaver { get; set; } = true;

    /// <summary>低耗能模式:不改动原有主题与参数,仅临时降低帧率、密度和柔光层开销。</summary>
    public bool LowSpecMode { get; set; } = false;

    /// <summary>锁屏、远程桌面或系统休眠时暂停特效</summary>
    public bool PauseOnLock { get; set; } = true;

    /// <summary>定时自动关机。</summary>
    public bool AutoShutdownEnabled { get; set; } = false;

    /// <summary>自动关机时间(HH:mm)。</summary>
    public string AutoShutdownTime { get; set; } = "23:00";

    /// <summary>每天重复自动关机;关闭时仅执行一次。</summary>
    public bool AutoShutdownRepeatDaily { get; set; } = false;

    /// <summary>使用 PNG 图片作为飘落粒子</summary>
    public bool UseCustomParticles { get; set; } = false;

    /// <summary>自定义粒子图片的显示尺寸(DIP)</summary>
    public double SpriteSize { get; set; } = 32;

    /// <summary>跟随系统音频节拍</summary>
    public bool MusicReactive { get; set; } = false;

    public double MusicSensitivity { get; set; } = 1.0;

    /// <summary>音乐节拍粒子的尺寸倍率。</summary>
    public double MusicBurstSize { get; set; } = 1.0;

    /// <summary>音乐节拍粒子的数量倍率。</summary>
    public double MusicBurstCount { get; set; } = 1.0;

    /// <summary>音乐节拍粒子的存活时间倍率。</summary>
    public double MusicBurstLife { get; set; } = 1.0;

    /// <summary>跟随光标的光灵宠物</summary>
    public bool PetEnabled { get; set; } = false;

    public double PetSize { get; set; } = 18;

    /// <summary>光灵跟随光标的速度倍率。</summary>
    public double PetFollowSpeed { get; set; } = 1.0;

    /// <summary>光灵亮度(透明度)0.1 - 1.0。</summary>
    public double PetOpacity { get; set; } = 1.0;

    /// <summary>光灵拖尾强度倍率。</summary>
    public double PetTrailAmount { get; set; } = 1.0;

    /// <summary>节日自动主题。</summary>
    public bool FestivalMode { get; set; } = true;

    /// <summary>已应用节日主题的日期(yyyy-MM-dd)。</summary>
    public string FestivalLastDate { get; set; } = string.Empty;

    /// <summary>按时间段调整特效色调与亮度。</summary>
    public bool TimeMood { get; set; } = true;

    /// <summary>双击桌面放烟花。</summary>
    public bool GestureDoubleClick { get; set; } = true;

    /// <summary>按住左键拖拽时加强光带。</summary>
    public bool GestureDragRibbon { get; set; } = true;

    /// <summary>右键点击时生成涟漪。</summary>
    public bool GestureRightRipple { get; set; } = true;

    /// <summary>交换左右键点击特效:开启后左键涟漪、右键炸开。</summary>
    public bool SwapClickEffects { get; set; }

    /// <summary>天气预报开关。</summary>
    public bool WeatherEnabled { get; set; }

    /// <summary>根据实时天气与昼夜自动切换主题。</summary>
    public bool WeatherThemeEnabled { get; set; }

    /// <summary>和风天气 API Key(仅保存在本机配置中)。</summary>
    public string WeatherApiKey { get; set; } = string.Empty;

    /// <summary>天气查询省份。</summary>
    public string WeatherProvince { get; set; } = string.Empty;

    /// <summary>天气查询城市。</summary>
    public string WeatherCity { get; set; } = string.Empty;

    /// <summary>天气查询区县。</summary>
    public string WeatherDistrict { get; set; } = string.Empty;

    /// <summary>显示天气浮窗。保留配置字段名以兼容旧版。</summary>
    public bool WeatherOnDesktop { get; set; }
    public bool WeatherOnTaskbar { get; set; }
    public double WeatherTaskbarOffsetX { get; set; } = 420;
    public double WeatherTaskbarScale { get; set; } = 1.0;

    public bool WeatherForecastOnHover { get; set; } = true;
    public WeatherWidgetLayout WeatherWidgetLayout { get; set; }

    /// <summary>天气浮窗水平位置(0-1,相对主屏工作区)。</summary>
    public double WeatherDesktopX { get; set; } = 0.72;

    /// <summary>天气浮窗垂直位置(0-1,相对主屏工作区)。</summary>
    public double WeatherDesktopY { get; set; } = 0.10;

    /// <summary>天气浮窗不透明度 0.2-1.0。</summary>
    public double WeatherDesktopOpacity { get; set; } = 0.92;

    /// <summary>天气浮窗大小倍率 0.6-2.5。</summary>
    public double WeatherDesktopScale { get; set; } = 1.0;

    /// <summary>天气浮窗皮肤。</summary>
    public WeatherSkin WeatherDesktopSkin { get; set; } = WeatherSkin.Dark;

    /// <summary>在任务栏显示系统 CPU/内存监控。</summary>
    public bool SystemMonitorEnabled { get; set; }

    /// <summary>鼠标悬浮任务栏百分比时显示历史曲线。</summary>
    public bool SystemMonitorHistoryEnabled { get; set; }
    public MonitorHistoryLayout MonitorHistoryLayout { get; set; }

    /// <summary>系统监控距屏幕右侧的距离(DIP)。</summary>
    public double SystemMonitorOffsetX { get; set; } = 240;

    /// <summary>任务栏系统监控的皮肤。</summary>
    public SystemMonitorSkin SystemMonitorSkin { get; set; } = SystemMonitorSkin.Dark;

    /// <summary>任务栏系统监控的大小倍率 0.6-2.0。</summary>
    public double SystemMonitorScale { get; set; } = 1.0;

    public bool AutoStart { get; set; } = false;

    public bool PauseOnFullscreen { get; set; } = true;

    /// <summary>主题轮换开关。</summary>
    public bool ThemeRotationEnabled { get; set; } = false;

    /// <summary>当前套用的场景预设(手动修改设置后回到 None)。</summary>
    public ScenePreset ScenePreset { get; set; } = ScenePreset.None;

    /// <summary>壁纸自适应:根据桌面壁纸明暗调整特效浓度与配色。</summary>
    public bool WallpaperAdaptive { get; set; } = false;

    /// <summary>壁纸取色联动:提取壁纸主色调轻微给粒子染色。</summary>
    public bool WallpaperTintEnabled { get; set; } = false;

    /// <summary>跟随当前壁纸主色调整 Windows 强调色(任务栏、开始菜单与窗口配色)。</summary>
    public bool WallpaperAccentSyncEnabled { get; set; } = false;

    /// <summary>同步壁纸颜色时同时开启 Windows 透明效果。</summary>
    public bool WallpaperAccentTransparency { get; set; } = true;

    /// <summary>使用内置壁纸；保留旧的 JSON 字段名以兼容已有设置。</summary>
    public bool ThemeWallpaperEnabled { get; set; } = false;

    /// <summary>显示内置壁纸时暂时停止 Wallpaper Engine 的动态画面。</summary>
    public bool StopWallpaperEngineForBuiltinWallpaper { get; set; } = true;

    /// <summary>每 30 分钟自动切换内置壁纸，默认关闭。</summary>
    public bool BuiltinWallpaperAutoRotate { get; set; } = false;

    public List<ThemeKind> FavoriteThemes { get; set; } = new();
    public List<string> FavoriteWallpapers { get; set; } = new();
    public List<string> ExcludedWallpapers { get; set; } = new();
    public bool BuiltinWallpaperRandomOrder { get; set; } = false;
    public bool BuiltinWallpaperFavoritesOnly { get; set; } = false;

    /// <summary>内置壁纸选择，0 是 Bing 每日壁纸。</summary>
    public int BuiltinWallpaperIndex { get; set; } = 0;

    /// <summary>内置壁纸列表版本，用于在删除或重排图片后迁移已保存的索引。</summary>
    public int BuiltinWallpaperCatalogVersion { get; set; } = 0;

    /// <summary>智能时段主题:按一天中的时段自动切换主题。</summary>
    public bool TimeThemeEnabled { get; set; } = false;

    public ThemeKind TimeThemeMorning { get; set; } = ThemeKind.GodRays;

    public ThemeKind TimeThemeDay { get; set; } = ThemeKind.CloudSea;

    public ThemeKind TimeThemeEvening { get; set; } = ThemeKind.Ember;

    public ThemeKind TimeThemeNight { get; set; } = ThemeKind.StarTrails;

    /// <summary>专注模式时长(分钟),15/25/45/60。</summary>
    public int FocusMinutes { get; set; } = 25;

    /// <summary>久坐提醒。</summary>
    public bool SedentaryReminderEnabled { get; set; } = false;

    public int SedentaryIntervalMinutes { get; set; } = 45;

    /// <summary>喝水提醒。</summary>
    public bool WaterReminderEnabled { get; set; } = false;

    public int WaterIntervalMinutes { get; set; } = 60;

    public bool CustomReminderEnabled { get; set; } = false;
    public string CustomReminderText { get; set; } = "该休息一下眼睛啦，看看远处吧。";
    public int CustomReminderIntervalMinutes { get; set; } = 30;
    public DateTimeOffset? CustomReminderDueAt { get; set; }
    public bool CustomReminderDelivered { get; set; }
    public List<CustomReminder> CustomReminders { get; set; } = new();
    public bool CustomRemindersMigrated { get; set; }
    public bool WidgetPositionsLocked { get; set; }
    public bool CursorStyleEnabled { get; set; }
    /// <summary>旧版鼠标样式字段，只在读取旧配置时用于迁移配色。</summary>
    [JsonPropertyName("CursorAppearance")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CursorPalette? LegacyCursorAppearance { get; set; }
    public CursorPalette CursorPalette { get; set; } = CursorPalette.DesktopAssistant;
    public int CursorSize { get; set; } = 32;
    public bool CursorHaloEnabled { get; set; } = true;
    public int CursorHaloSize { get; set; } = 128;

    /// <summary>桌面倒计时 / 纪念日挂件。</summary>
    public bool CountdownEnabled { get; set; } = false;

    /// <summary>倒计时/纪念日列表(可添加多个)。</summary>
    public List<CountdownItem> Countdowns { get; set; } = new();

    /// <summary>桌面挂件皮肤。</summary>
    public WeatherSkin CountdownSkin { get; set; } = WeatherSkin.Dark;

    /// <summary>多个日子时的轮换间隔(秒);0 表示只显示最近的一个。</summary>
    public int CountdownCycleSeconds { get; set; } = 0;

    /// <summary>旧版单条倒计时字段,仅用于迁移到 Countdowns。</summary>
    public string CountdownTitle { get; set; } = "重要日子";

    public string CountdownTarget { get; set; } = string.Empty;

    public bool CountdownCelebrate { get; set; } = true;

    public ThemeKind? CountdownTheme { get; set; }

    public string CountdownCelebratedKey { get; set; } = string.Empty;

    public string CountdownThemeKey { get; set; } = string.Empty;

    public double CountdownDesktopX { get; set; } = 0.05;

    public double CountdownDesktopY { get; set; } = 0.08;

    public double CountdownOpacity { get; set; } = 0.9;

    public double CountdownScale { get; set; } = 1.0;

    /// <summary>桌面小猫挂件:键鼠同步的原创矢量桌宠。</summary>
    public bool CatPetEnabled { get; set; } = false;

    /// <summary>宠物显示尺寸(DIP)。</summary>
    public double CatPetSize { get; set; } = 120;

    /// <summary>小猫停靠的屏幕角落。</summary>
    public CatPetPosition CatPetPosition { get; set; } = CatPetPosition.BottomRight;

    /// <summary>是否使用拖动后保存的自定义位置。</summary>
    public bool CatPetCustomPosition { get; set; } = false;

    /// <summary>自定义位置的左边界(DIP)。</summary>
    public double CatPetCustomLeft { get; set; } = 0;

    /// <summary>自定义位置的上边界(DIP)。</summary>
    public double CatPetCustomTop { get; set; } = 0;

    /// <summary>宠物形象(白猫/小兔/小柴犬/小狐狸/小熊猫/小企鹅/小恐龙/小仓鼠)。</summary>
    public CatPetSkin CatPetSkin { get; set; } = CatPetSkin.CompanionCat;

    /// <summary>敲键盘时在小猫头顶显示键名。</summary>
    public bool CatPetShowKeyNames { get; set; } = true;

    /// <summary>桌宠:空闲时自由漫步,久未操作时主动走到鼠标旁。</summary>
    public bool CatPetWanderEnabled { get; set; } = true;

    /// <summary>桌宠:情绪、亲密度与头顶徽标。</summary>
    public bool CatPetMoodEnabled { get; set; } = true;

    /// <summary>桌宠:时段摆件(咖啡/水/灯笼)。</summary>
    public bool CatPetPropsEnabled { get; set; } = true;

    /// <summary>桌宠:节日换装与天气联动。</summary>
    public bool CatPetOutfitsEnabled { get; set; } = true;

    /// <summary>桌宠:空闲小动作。</summary>
    public bool CatPetIdleActionsEnabled { get; set; } = true;

    /// <summary>桌宠:场景事件(问候/久打字提醒/安静打盹)。</summary>
    public bool CatPetSceneEventsEnabled { get; set; } = true;

    /// <summary>桌宠:打字敲键盘动画。</summary>
    public bool CatPetTypingAnimationEnabled { get; set; } = true;

    /// <summary>桌宠亲密度(摸头/喂食累积)。</summary>
    public int CatPetIntimacy { get; set; } = 0;

    /// <summary>上次喂食时间(UTC),用于判断是否饿了。</summary>
    public DateTime? CatPetLastFeedUtc { get; set; }

    /// <summary>上次互动时间(UTC),用于判断无聊/孤单。</summary>
    public DateTime? CatPetLastInteractUtc { get; set; }

    /// <summary>键盘打字时在光标/屏幕下方溅起粒子。</summary>
    public bool TypingParticlesEnabled { get; set; } = false;

    /// <summary>打字粒子的出现位置。</summary>
    public TypingParticlePosition TypingParticlePosition { get; set; } = TypingParticlePosition.Random;

    /// <summary>打字粒子大小倍率。</summary>
    public double TypingParticleSize { get; set; } = 2.0;

    /// <summary>环境音联动:随当前主题播放对应的环境音。</summary>
    public bool AmbientSoundEnabled { get; set; } = false;

    public bool AmbientFollowTheme { get; set; } = true;
    public AmbientScene AmbientFixedScene { get; set; } = AmbientScene.Rain;
    public bool AmbientFocusRain { get; set; } = true;

    /// <summary>环境音音量 0 - 100。</summary>
    public int AmbientVolume { get; set; } = 45;

    public RotationInterval RotationInterval { get; set; } = RotationInterval.Hourly;

    /// <summary>参与轮换的主题列表。</summary>
    public List<ThemeKind> RotationThemes { get; set; } = new();

    public int RotationIndex { get; set; }

    public DateTime RotationLastUtc { get; set; }

    /// <summary>设置界面主题:深色 / 白色。</summary>
    public UiTheme UiTheme { get; set; } = UiTheme.Light;

    /// <summary>系统托盘图标。</summary>
    public TrayIconKind TrayIcon { get; set; } = TrayIconKind.Snowflake;

    /// <summary>设置窗口上次的宽度(DIP)。</summary>
    public double WindowWidth { get; set; } = 960.8;

    /// <summary>设置窗口上次的高度(DIP)。</summary>
    public double WindowHeight { get; set; } = 780.8;

    /// <summary>设置窗口上次的位置;为 null 时居中显示。</summary>
    public double? WindowLeft { get; set; }

    public double? WindowTop { get; set; }

    /// <summary>设置窗口上次停留的页面:Theme / Particles / Interaction / Schedule / Display / System。</summary>
    public string WindowPage { get; set; } = "Theme";

    /// <summary>每台显示器的独立配置。没有配置的显示器默认启用并跟随全局主题。</summary>
    public List<MonitorConfig> Monitors { get; set; } = new();
    public bool RememberDisplayLayouts { get; set; } = true;
    public string ActiveDisplayLayout { get; set; } = string.Empty;
    public Dictionary<string, DisplayLayoutProfile> DisplayLayouts { get; set; } = new();

    /// <summary>每个主题单独记忆的粒子/轨迹参数。</summary>
    public List<ThemeProfile> ThemeProfiles { get; set; } = new();

    public ThemeProfile? FindThemeProfile(ThemeKind theme) =>
        ThemeProfiles.FirstOrDefault(p => p.Theme == theme);

    /// <summary>把当前生效的粒子/轨迹参数保存到指定主题。</summary>
    public void SaveThemeProfile(ThemeKind theme)
    {
        ThemeProfile? profile = FindThemeProfile(theme);
        if (profile == null)
        {
            profile = new ThemeProfile { Theme = theme };
            ThemeProfiles.Add(profile);
        }

        profile.SizeScale = SizeScale;
        profile.Layout = Layout;
        profile.SurprisesEnabled = SurprisesEnabled;
        profile.SurpriseFrequency = SurpriseFrequency;
        profile.Density = Density;
        profile.Speed = Speed;
        profile.WindAngle = WindAngle;
        profile.Opacity = Opacity;
        profile.ClickBurstSize = ClickBurstSize;
        profile.ClickBurstCount = ClickBurstCount;
        profile.ClickBurstSpeed = ClickBurstSpeed;
        profile.ClickBurstLife = ClickBurstLife;
        profile.MusicSensitivity = MusicSensitivity;
        profile.MusicBurstSize = MusicBurstSize;
        profile.MusicBurstCount = MusicBurstCount;
        profile.MusicBurstLife = MusicBurstLife;
        profile.PetSize = PetSize;
        profile.PetFollowSpeed = PetFollowSpeed;
        profile.PetOpacity = PetOpacity;
        profile.PetTrailAmount = PetTrailAmount;
        profile.GestureDoubleClick = GestureDoubleClick;
        profile.GestureDragRibbon = GestureDragRibbon;
        profile.GestureRightRipple = GestureRightRipple;
        profile.TimeMood = TimeMood;
    }

    /// <summary>应用指定主题保存的参数;首次进入时继承当前参数。</summary>
    public void ApplyThemeProfile(ThemeKind theme)
    {
        ThemeProfile? profile = FindThemeProfile(theme);
        if (profile == null)
        {
            SaveThemeProfile(theme);
            return;
        }

        SizeScale = profile.SizeScale;
        Layout = profile.Layout;
        SurprisesEnabled = profile.SurprisesEnabled;
        SurpriseFrequency = profile.SurpriseFrequency;
        Density = profile.Density;
        Speed = profile.Speed;
        WindAngle = profile.WindAngle;
        Opacity = profile.Opacity;
        ClickBurstSize = profile.ClickBurstSize;
        ClickBurstCount = profile.ClickBurstCount;
        ClickBurstSpeed = profile.ClickBurstSpeed;
        ClickBurstLife = profile.ClickBurstLife;
        MusicSensitivity = profile.MusicSensitivity;
        MusicBurstSize = profile.MusicBurstSize;
        MusicBurstCount = profile.MusicBurstCount;
        MusicBurstLife = profile.MusicBurstLife;
        PetSize = profile.PetSize;
        PetFollowSpeed = profile.PetFollowSpeed;
        PetOpacity = profile.PetOpacity;
        PetTrailAmount = profile.PetTrailAmount;
        GestureDoubleClick = profile.GestureDoubleClick;
        GestureDragRibbon = profile.GestureDragRibbon;
        GestureRightRipple = profile.GestureRightRipple;
        TimeMood = profile.TimeMood;
    }

    public void CopyFrom(AppSettings other)
    {
        DesktopNotesEnabled = other.DesktopNotesEnabled;
        DesktopReminderVersion = other.DesktopReminderVersion;
        DesktopNotes = other.DesktopNotes.Select(n => n.Copy()).ToList();
        ApplicationRulesEnabled = other.ApplicationRulesEnabled;
        ApplicationRules = other.ApplicationRules.Select(r => r.Copy()).ToList();
        Enabled = other.Enabled;
        Mode = other.Mode;
        Theme = other.Theme;
        Layout = other.Layout;
        SurprisesEnabled = other.SurprisesEnabled;
        SurpriseFrequency = other.SurpriseFrequency;
        ThemeColorVariants = new Dictionary<ThemeKind, int>(other.ThemeColorVariants);
        SizeScale = other.SizeScale;
        Density = other.Density;
        Speed = other.Speed;
        WindAngle = other.WindAngle;
        Opacity = other.Opacity;
        Fps = other.Fps;
        TrailEnabled = other.TrailEnabled;
        TrailSize = other.TrailSize;
        TrailDensity = other.TrailDensity;
        TrailLife = other.TrailLife;
        TrailOpacity = other.TrailOpacity;
        ClickEffects = other.ClickEffects;
        ClickBurstSize = other.ClickBurstSize;
        ClickBurstCount = other.ClickBurstCount;
        ClickBurstSpeed = other.ClickBurstSpeed;
        ClickBurstLife = other.ClickBurstLife;
        NightPauseEnabled = other.NightPauseEnabled;
        NightStart = other.NightStart;
        NightEnd = other.NightEnd;
        BatterySaver = other.BatterySaver;
        LowSpecMode = other.LowSpecMode;
        UseCustomParticles = other.UseCustomParticles;
        SpriteSize = other.SpriteSize;
        MusicReactive = other.MusicReactive;
        MusicSensitivity = other.MusicSensitivity;
        MusicBurstSize = other.MusicBurstSize;
        MusicBurstCount = other.MusicBurstCount;
        MusicBurstLife = other.MusicBurstLife;
        PetEnabled = other.PetEnabled;
        PetSize = other.PetSize;
        PetFollowSpeed = other.PetFollowSpeed;
        PetOpacity = other.PetOpacity;
        PetTrailAmount = other.PetTrailAmount;
        FestivalMode = other.FestivalMode;
        FestivalLastDate = other.FestivalLastDate;
        TimeMood = other.TimeMood;
        GestureDoubleClick = other.GestureDoubleClick;
        GestureDragRibbon = other.GestureDragRibbon;
        GestureRightRipple = other.GestureRightRipple;
        SwapClickEffects = other.SwapClickEffects;
        AutoStart = other.AutoStart;
        PauseOnFullscreen = other.PauseOnFullscreen;
        ThemeRotationEnabled = other.ThemeRotationEnabled;
        RotationInterval = other.RotationInterval;
        RotationThemes = other.RotationThemes.ToList();
        RotationIndex = other.RotationIndex;
        RotationLastUtc = other.RotationLastUtc;
        UiTheme = other.UiTheme;
        TrayIcon = other.TrayIcon;
        ScenePreset = ScenePreset.None;
        WallpaperTintEnabled = other.WallpaperTintEnabled;
        WallpaperAccentSyncEnabled = other.WallpaperAccentSyncEnabled;
        WallpaperAccentTransparency = other.WallpaperAccentTransparency;
        WallpaperAdaptive = other.WallpaperAdaptive;
        ThemeWallpaperEnabled = other.ThemeWallpaperEnabled;
        StopWallpaperEngineForBuiltinWallpaper = other.StopWallpaperEngineForBuiltinWallpaper;
        BuiltinWallpaperAutoRotate = other.BuiltinWallpaperAutoRotate;
        FavoriteThemes = new(other.FavoriteThemes);
        FavoriteWallpapers = new(other.FavoriteWallpapers);
        ExcludedWallpapers = new(other.ExcludedWallpapers);
        BuiltinWallpaperRandomOrder = other.BuiltinWallpaperRandomOrder;
        BuiltinWallpaperFavoritesOnly = other.BuiltinWallpaperFavoritesOnly;
        BuiltinWallpaperIndex = other.BuiltinWallpaperIndex;
        BuiltinWallpaperCatalogVersion = other.BuiltinWallpaperCatalogVersion;
        TimeThemeEnabled = other.TimeThemeEnabled;
        TimeThemeMorning = other.TimeThemeMorning;
        TimeThemeDay = other.TimeThemeDay;
        TimeThemeEvening = other.TimeThemeEvening;
        TimeThemeNight = other.TimeThemeNight;
        FocusMinutes = other.FocusMinutes;
        WeatherOnTaskbar = other.WeatherOnTaskbar;
        WeatherTaskbarOffsetX = other.WeatherTaskbarOffsetX;
        WeatherTaskbarScale = other.WeatherTaskbarScale;
        WeatherForecastOnHover = other.WeatherForecastOnHover;
        WeatherWidgetLayout = other.WeatherWidgetLayout;
        MonitorHistoryLayout = other.MonitorHistoryLayout;
        AmbientSoundEnabled = other.AmbientSoundEnabled;
        AmbientFollowTheme = other.AmbientFollowTheme;
        AmbientFixedScene = other.AmbientFixedScene;
        AmbientFocusRain = other.AmbientFocusRain;
        AmbientVolume = other.AmbientVolume;
        SedentaryReminderEnabled = other.SedentaryReminderEnabled;
        SedentaryIntervalMinutes = other.SedentaryIntervalMinutes;
        WaterReminderEnabled = other.WaterReminderEnabled;
        WaterIntervalMinutes = other.WaterIntervalMinutes;
        CustomReminderEnabled = other.CustomReminderEnabled;
        CustomReminderText = other.CustomReminderText;
        CustomReminderIntervalMinutes = other.CustomReminderIntervalMinutes;
        CustomReminderDueAt = other.CustomReminderDueAt;
        CustomReminderDelivered = other.CustomReminderDelivered;
        CustomReminders = other.CustomReminders.Select(r => r.Copy()).ToList();
        CustomRemindersMigrated = other.CustomRemindersMigrated;
        WidgetPositionsLocked = other.WidgetPositionsLocked;
        CursorStyleEnabled = other.CursorStyleEnabled;
        CursorPalette = other.CursorPalette;
        CursorSize = other.CursorSize;
        CursorHaloEnabled = other.CursorHaloEnabled;
        CursorHaloSize = other.CursorHaloSize;
        PauseOnLock = other.PauseOnLock;
        CountdownEnabled = other.CountdownEnabled;
        Countdowns = other.Countdowns
            .Select(c => new CountdownItem
            {
                Title = c.Title,
                Target = c.Target,
                Celebrate = c.Celebrate,
                Theme = c.Theme,
                CelebratedKey = c.CelebratedKey,
                ThemeKey = c.ThemeKey,
            })
            .ToList();
        CountdownSkin = other.CountdownSkin;
        CountdownCycleSeconds = other.CountdownCycleSeconds;
        CountdownTitle = other.CountdownTitle;
        CountdownTarget = other.CountdownTarget;
        CountdownCelebrate = other.CountdownCelebrate;
        CountdownTheme = other.CountdownTheme;
        CountdownDesktopX = other.CountdownDesktopX;
        CountdownDesktopY = other.CountdownDesktopY;
        CountdownOpacity = other.CountdownOpacity;
        CountdownScale = other.CountdownScale;
        CountdownCelebratedKey = other.CountdownCelebratedKey;
        CountdownThemeKey = other.CountdownThemeKey;
        CatPetEnabled = other.CatPetEnabled;
        CatPetSize = other.CatPetSize;
        CatPetPosition = other.CatPetPosition;
        CatPetCustomPosition = other.CatPetCustomPosition;
        CatPetCustomLeft = other.CatPetCustomLeft;
        CatPetCustomTop = other.CatPetCustomTop;
        CatPetSkin = other.CatPetSkin;
        CatPetShowKeyNames = other.CatPetShowKeyNames;
        CatPetWanderEnabled = other.CatPetWanderEnabled;
        CatPetMoodEnabled = other.CatPetMoodEnabled;
        CatPetPropsEnabled = other.CatPetPropsEnabled;
        CatPetOutfitsEnabled = other.CatPetOutfitsEnabled;
        CatPetIdleActionsEnabled = other.CatPetIdleActionsEnabled;
        CatPetSceneEventsEnabled = other.CatPetSceneEventsEnabled;
        CatPetTypingAnimationEnabled = other.CatPetTypingAnimationEnabled;
        CatPetIntimacy = other.CatPetIntimacy;
        CatPetLastFeedUtc = other.CatPetLastFeedUtc;
        CatPetLastInteractUtc = other.CatPetLastInteractUtc;
        TypingParticlesEnabled = other.TypingParticlesEnabled;
        TypingParticlePosition = other.TypingParticlePosition;
        TypingParticleSize = other.TypingParticleSize;
        Monitors = other.Monitors
            .Select(m => new MonitorConfig
            {
                DeviceName = m.DeviceName,
                Enabled = m.Enabled,
                Theme = m.Theme,
                DensityScale = m.DensityScale,
            })
            .ToList();

        ThemeProfiles = other.ThemeProfiles
            .Select(p => new ThemeProfile
            {
                Theme = p.Theme,
                Layout = p.Layout,
                SurprisesEnabled = p.SurprisesEnabled,
                SurpriseFrequency = p.SurpriseFrequency,
                SizeScale = p.SizeScale,
                Density = p.Density,
                Speed = p.Speed,
                WindAngle = p.WindAngle,
                Opacity = p.Opacity,
                ClickBurstSize = p.ClickBurstSize,
                ClickBurstCount = p.ClickBurstCount,
                ClickBurstSpeed = p.ClickBurstSpeed,
                ClickBurstLife = p.ClickBurstLife,
                MusicSensitivity = p.MusicSensitivity,
                MusicBurstSize = p.MusicBurstSize,
                MusicBurstCount = p.MusicBurstCount,
                MusicBurstLife = p.MusicBurstLife,
                PetSize = p.PetSize,
                PetFollowSpeed = p.PetFollowSpeed,
                PetOpacity = p.PetOpacity,
                PetTrailAmount = p.PetTrailAmount,
                GestureDoubleClick = p.GestureDoubleClick,
                GestureDragRibbon = p.GestureDragRibbon,
                GestureRightRipple = p.GestureRightRipple,
                TimeMood = p.TimeMood,
            })
            .ToList();
    }
}

/// <summary>桌面小猫停靠的屏幕角落。</summary>
public enum CatPetPosition
{
    BottomRight = 0,
    BottomLeft = 1,
    TopRight = 2,
    TopLeft = 3,
}

/// <summary>桌宠天气联动类型。</summary>
public enum CatPetWeather
{
    None = 0,
    Rain = 1,
    Snow = 2,
    Thunder = 3,
}

/// <summary>桌宠情绪状态。</summary>
public enum CatPetMood
{
    Calm = 0,
    Happy = 1,
    Bored = 2,
    Lonely = 3,
    Sleepy = 4,
    Hungry = 5,
}

/// <summary>桌宠节日换装。</summary>
public enum CatPetFestival
{
    None = 0,
    Christmas = 1,
    SpringFestival = 2,
    MidAutumn = 3,
}

/// <summary>桌面宠物形象。</summary>
public enum CatPetSkin
{
    WhiteCat = 0,
    Rabbit = 1,
    Shiba = 2,
    Fox = 3,
    RedPanda = 4,
    Penguin = 5,
    Dino = 6,
    Hamster = 7,
    BongoCat = 8,
    KuroBlack = 9,
    KuroOrangeWhite = 10,
    KuroShorthair = 11,
    KuroSiamese = 12,
    PixelCat = 13,
    CloudCat = 14,
    CreamCat = 15,
    StarSprite = 16,
    LopBunny = 17,
    PixelFox = 18,
    PixelPenguin = 19,
    PixelDino = 20,
    PixelOtter = 21,
    KawaiiShiba = 22,
    KawaiiRabbit = 23,
    KawaiiPenguin = 24,
    KawaiiOrangeCat = 25,
    LineDog = 26,
    LineCat = 27,
    LineBunny = 28,
    LineBear = 29,
    MochiSeal = 30,
    MochiCat = 31,
    MochiPenguin = 32,
    MochiHamster = 33,
    GummyBunny = 34,
    GummyBear = 35,
    GummyCat = 36,
    GummyFrog = 37,
    VintageCat = 38,
    VintageDog = 39,
    VintageDuck = 40,
    VintageBunny = 41,
    CompanionCat = 42,
    CompanionRabbit = 43,
    CompanionFox = 44,
    CompanionPenguin = 45,
    CompanionDeer = 46,
    CompanionPixelBlue = 47,
    CompanionPixelFlame = 48,
    CompanionPixelDrop = 49,
    CompanionPixelOwl = 50,
    CompanionPixelSprout = 51,
    CompanionPixelRock = 52,
    CompanionPixelTv = 53,
    CompanionPixelStack = 54,
    FeltBear = 55,
    FeltBunny = 56,
    FeltPenguin = 57,
}

/// <summary>键盘打字粒子的出现位置。</summary>
public enum TypingParticlePosition
{
    Cursor = 0,
    Random = 1,
    Bottom = 2,
}

/// <summary>单个倒计时 / 纪念日条目。</summary>
public sealed class CountdownItem
{
    public string Title { get; set; } = "重要日子";

    /// <summary>目标日期,格式 yyyy-MM-dd 或 yyyy-MM-dd HH:mm。</summary>
    public string Target { get; set; } = string.Empty;

    /// <summary>到达目标时刻时在桌面放烟花提示。</summary>
    public bool Celebrate { get; set; } = true;

    /// <summary>到达目标时切换到的主题;为 null 表示不切换。</summary>
    public ThemeKind? Theme { get; set; }

    /// <summary>已触发庆祝的目标键,避免重复触发。</summary>
    public string CelebratedKey { get; set; } = string.Empty;

    /// <summary>已切换过主题的目标键,避免重复切换。</summary>
    public string ThemeKey { get; set; } = string.Empty;
}
