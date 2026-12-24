using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Glimmer.Engine;
using Glimmer.Interop;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

public partial class SettingsWindow : Window
{
    private sealed record RegionChoice(string Display, RegionNode Node)
    {
        public override string ToString() => Display;
    }

    private sealed record ThemeOption(string Name, ThemeKind? Theme)
    {
        public override string ToString() => Name;
    }

    private sealed record SkinOption(string Name, WeatherSkin Skin)
    {
        public override string ToString() => Name;
    }

    private sealed record CycleOption(string Name, int Seconds)
    {
        public override string ToString() => Name;
    }

    private sealed record PositionOption(string Name, TypingParticlePosition Position)
    {
        public override string ToString() => Name;
    }

    private sealed record IntervalOption(string Name, int Minutes)
    {
        public override string ToString() => Name;
    }

    private readonly List<ThemeOption> _countdownThemeOptions = new();
    private readonly List<ThemeOption> _timeThemeOptions = new();
    private readonly List<SkinOption> _countdownSkinOptions = new();
    private readonly List<CycleOption> _countdownCycleOptions = new();
    private readonly List<PositionOption> _typingPositionOptions = new();
    private readonly List<IntervalOption> _reminderIntervalOptions = new();
    private int _countdownSelectedIndex = -1;
    private bool _countdownDateUpdating;
    private bool _shutdownTimeUpdating;

    private readonly EffectHost _host;
    private bool _regionUpdating;
    private readonly AppSettings _settings;
    private readonly ProcessPerformance _performance = new();
    private readonly DispatcherTimer _perfTimer;
    private readonly DispatcherTimer _weatherTimer;
    private CancellationTokenSource? _weatherCts;
    private bool _loading = true;
    private readonly Dictionary<int, Border> _wallpaperCards = new();
    private readonly Dictionary<int, Button> _wallpaperFavoriteButtons = new();
    private readonly Dictionary<int, CheckBox> _wallpaperRotationChecks = new();
    private string? _wallpaperUiState;
    private int _wallpaperUiSelectedIndex = -1;
    private Image? _bingWallpaperImage;
    private TextBlock? _bingWallpaperPlaceholder;
    private string? _bingPreviewPath;

    public SettingsWindow(EffectHost host)
    {
        _host = host;
        _settings = host.Settings;

        InitializeComponent();
        InitializeCursorStyles();
        ThemeGalleryView.FavoriteToggled += ThemeGallery_FavoriteToggled;
        InitializeDesktopToolsPages();
        InitializeSectionTabs();
        RestoreWindowPlacement();
        InitTimeThemeCombos();
        InitCountdownThemeCombo();
        InitCountdownSkinCombos();
        InitCountdownDateCombos();
        InitShutdownTimeCombos();
        InitTypingPositionCombo();
        InitReminderCombos();
        InitializeWeatherRegions();
        ApplyWindowIcon();
        ApplyUiTheme();
        BuildThemeChips();
        BuildMonitorRows();
        BuildRotationChips();
        LoadValues();
        RestorePage();
        SubThemeGallery.IsChecked = true;
        SubTrail.IsChecked = true;
        _loading = false;

        _perfTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1),
        };
        _perfTimer.Tick += (_, _) =>
        {
            _performance.Update();
            PerfText.Text = _performance.Describe();
            FpsText.Text = BuildFpsText();
            UpdateFocusStatus();
            UpdateAmbientSoundStatus();
            UpdateShutdownStatus();
            UpdateReminderStatuses();
            UpdateWallpaperHint();
            RefreshBuiltinWallpaperUi();
            RefreshWindowsAccentUi();
            UpdateThemeIntensityStatus();
            RefreshDesktopToolsUi();
        };
        _perfTimer.Start();

        _weatherTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(30) };
        _weatherTimer.Tick += (_, _) => _ = RefreshWeatherAsync();
        if (_settings.WeatherEnabled)
        {
            _weatherTimer.Start();
            _ = RefreshWeatherAsync();
        }
    }

    private void RestoreWindowPlacement()
    {
        double maxWidth = Math.Max(MinWidth, SystemParameters.VirtualScreenWidth);
        double maxHeight = Math.Max(MinHeight, SystemParameters.VirtualScreenHeight);
        Width = Math.Clamp(_settings.WindowWidth, MinWidth, maxWidth);
        Height = Math.Clamp(_settings.WindowHeight, MinHeight, maxHeight);

        if (_settings.WindowLeft is not double left ||
            _settings.WindowTop is not double top ||
            double.IsNaN(left) || double.IsNaN(top))
        {
            return;
        }

        double minLeft = SystemParameters.VirtualScreenLeft;
        double minTop = SystemParameters.VirtualScreenTop;
        double maxLeft = Math.Max(minLeft, minLeft + SystemParameters.VirtualScreenWidth - Width);
        double maxTop = Math.Max(minTop, minTop + SystemParameters.VirtualScreenHeight - Height);

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = Math.Clamp(left, minLeft, maxLeft);
        Top = Math.Clamp(top, minTop, maxTop);
    }

    private void SaveWindowPlacement()
    {
        Rect bounds = WindowState == WindowState.Normal
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;

        if (bounds.Width >= MinWidth &&
            bounds.Height >= MinHeight &&
            !double.IsNaN(bounds.Left) &&
            !double.IsNaN(bounds.Top))
        {
            _settings.WindowWidth = bounds.Width;
            _settings.WindowHeight = bounds.Height;
            _settings.WindowLeft = bounds.Left;
            _settings.WindowTop = bounds.Top;
        }

        _settings.WindowPage = CurrentPageTag();
    }

    private void RestorePage()
    {
        RadioButton nav = _settings.WindowPage switch
        {
            "Particles" => NavParticles,
            "Interaction" => NavInteraction,
            "Automation" => NavAutomation,
            "Schedule" => NavSchedule,
            "Widgets" => NavWidgets,
            "Weather" => NavWeather,
            "Display" => NavDisplay,
            "System" => NavSystem,
            _ => NavTheme,
        };

        nav.IsChecked = true;
        ShowPage(_settings.WindowPage switch
        {
            "Particles" => PageParticles,
            "Interaction" => PageInteraction,
            "Automation" => PageAutomation,
            "Schedule" => PageSchedule,
            "Widgets" => PageWidgets,
            "Weather" => PageWeather,
            "Display" => PageDisplay,
            "System" => PageSystem,
            _ => PageTheme,
        });
    }

    private string CurrentPageTag()
    {
        if (NavParticles.IsChecked == true) return "Particles";
        if (NavInteraction.IsChecked == true) return "Interaction";
        if (NavAutomation.IsChecked == true) return "Automation";
        if (NavSchedule.IsChecked == true) return "Schedule";
        if (NavWidgets.IsChecked == true) return "Widgets";
        if (NavWeather.IsChecked == true) return "Weather";
        if (NavDisplay.IsChecked == true) return "Display";
        if (NavSystem.IsChecked == true) return "System";
        return "Theme";
    }

    private void ApplyUiTheme()
    {
        UiPalette p = UiPaletteCatalog.Get(_settings.UiTheme);

        SetBrush("WindowBgBrush", p.WindowBg);
        SetBrush("TextBrush", p.Text);
        SetBrush("SubTextBrush", p.SubText);
        SetBrush("AccentBrush", p.Accent);
        SetBrush("CardBrush", p.Card);
        SetBrush("LineBrush", p.Line);
        SetBrush("ChipBrush", p.Chip);
        SetBrush("ChipLineBrush", p.ChipLine);
        SetBrush("NavBgBrush", p.NavBg);
        SetBrush("NavHoverBrush", p.NavHover);
        SetBrush("NavSelectedBrush", p.NavSelected);
        SetBrush("ChipHoverBrush", p.ChipHover);
        SetBrush("ChipSelectedBrush", p.ChipSelected);
        SetBrush("TrackBrush", p.Track);
        SetBrush("KnobBrush", p.Knob);
        SetBrush("ButtonHoverBrush", p.ButtonHover);
        SetBrush("ButtonPressedBrush", p.ButtonPressed);
        SetBrush("RowBrush", p.Row);

        ApplyTitleBarTheme(!p.IsDark);
    }

    private void SetBrush(string key, string hex)
    {
        Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    }

    private void ApplyTitleBarTheme(bool light)
    {
        try
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            int value = light ? 0 : 1;
            if (NativeMethods.DwmSetWindowAttribute(hwnd, 20, ref value, sizeof(int)) != 0)
            {
                NativeMethods.DwmSetWindowAttribute(hwnd, 19, ref value, sizeof(int));
            }
        }
        catch
        {
            // 忽略
        }
    }

    private void LoadAmbienceUi()
    {
        FestivalToggle.IsChecked = _settings.FestivalMode;
        TimeMoodToggle.IsChecked = _settings.TimeMood;
        GestureDoubleClickToggle.IsChecked = _settings.GestureDoubleClick;
        GestureDragToggle.IsChecked = _settings.GestureDragRibbon;
        GestureRippleToggle.IsChecked = _settings.GestureRightRipple;
        SwapClickToggle.IsChecked = _settings.SwapClickEffects;
        TypingToggle.IsChecked = _settings.TypingParticlesEnabled;
        TypingPositionCombo.SelectedItem =
            _typingPositionOptions.FirstOrDefault(o => o.Position == _settings.TypingParticlePosition)
            ?? _typingPositionOptions[1];
        TypingSizeSlider.Value = _settings.TypingParticleSize;
        TypingSizeValue.Text = $"{_settings.TypingParticleSize:0.0}×";
    }

    private void FestivalToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.FestivalMode = FestivalToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void TimeMoodToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.TimeMood = TimeMoodToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void GestureDoubleClickToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.GestureDoubleClick = GestureDoubleClickToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void GestureDragToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.GestureDragRibbon = GestureDragToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void GestureRippleToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.GestureRightRipple = GestureRippleToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void SwapClickToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.SwapClickEffects = SwapClickToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void TypingToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.TypingParticlesEnabled = TypingToggle.IsChecked == true;
        _host.SaveNow();
    }

    private void InitTypingPositionCombo()
    {
        _typingPositionOptions.Clear();
        _typingPositionOptions.Add(new PositionOption("光标处", TypingParticlePosition.Cursor));
        _typingPositionOptions.Add(new PositionOption("桌面任意处", TypingParticlePosition.Random));
        _typingPositionOptions.Add(new PositionOption("屏幕下方", TypingParticlePosition.Bottom));
        TypingPositionCombo.ItemsSource = _typingPositionOptions;
    }

    private void TypingPositionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (TypingPositionCombo.SelectedItem is not PositionOption option) return;
        _settings.TypingParticlePosition = option.Position;
        _host.SaveNow();
    }

    private void TypingSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.TypingParticleSize = Math.Round(TypingSizeSlider.Value, 2);
        TypingSizeValue.Text = $"{_settings.TypingParticleSize:0.0}×";
        _host.SaveNow();
    }

    private void ShowParticleText_Click(object sender, RoutedEventArgs e)
    {
        _host.ShowParticleText(ParticleTextBox.Text);
    }

    private void WeatherHelpToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (WeatherHelpPanel == null) return;
        WeatherHelpPanel.Visibility = WeatherHelpToggle.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void WeatherToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _settings.WeatherEnabled = WeatherToggle.IsChecked == true;
        _host.SaveNow();

        if (_settings.WeatherEnabled)
        {
            _weatherTimer.Start();
            _ = RefreshWeatherAsync();
        }
        else
        {
            _weatherTimer.Stop();
            _weatherCts?.Cancel();
            WeatherText.Text = "未启用";
            _host.RefreshWeatherWindow();
        }
    }

    private void WallpaperAdaptiveToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.WallpaperAdaptive = WallpaperAdaptiveToggle.IsChecked == true;
        _host.RefreshWallpaperAdaptation();
        UpdateWallpaperHint();
        _host.SaveNow();
    }

    private void BuiltinWallpaperToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.ThemeWallpaperEnabled = BuiltinWallpaperToggle.IsChecked == true;
        _host.RefreshBuiltinWallpaper();
        RefreshBuiltinWallpaperUi();
        UpdateWallpaperHint();
        _host.SaveNow();
    }

    private void BuiltinWallpaperAutoRotateToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.BuiltinWallpaperAutoRotate = BuiltinWallpaperAutoRotateToggle.IsChecked == true;
        _host.RefreshBuiltinWallpaper();
        RefreshBuiltinWallpaperUi();
        _host.SaveNow();
    }

    private void StopWallpaperEngineToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.StopWallpaperEngineForBuiltinWallpaper = StopWallpaperEngineToggle.IsChecked == true;
        _host.RefreshBuiltinWallpaper();
        _host.SaveNow();
    }

    private void BuiltinWallpaperCard_Click(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not Button { Tag: int index }) return;
        _host.SelectBuiltinWallpaper(index);
        RefreshBuiltinWallpaperUi();
    }

    private void WallpaperTintToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.WallpaperTintEnabled = WallpaperTintToggle.IsChecked == true;
        _host.RefreshWallpaperAdaptation();
        UpdateWallpaperHint();
        _host.SaveNow();
    }

    private void WallpaperAccentSyncToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.WallpaperAccentSyncEnabled = WallpaperAccentSyncToggle.IsChecked == true;
        _host.RefreshWindowsAccent(force: true);
        RefreshWindowsAccentUi();
        _host.SaveNow();
    }

    private void WallpaperAccentTransparencyToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.WallpaperAccentTransparency = WallpaperAccentTransparencyToggle.IsChecked == true;
        _host.RefreshWindowsAccent();
        RefreshWindowsAccentUi();
        _host.SaveNow();
    }

    private void WallpaperAccentApply_Click(object sender, RoutedEventArgs e)
    {
        if (_loading || !_settings.WallpaperAccentSyncEnabled) return;
        _host.RefreshWindowsAccent(force: true);
        RefreshWindowsAccentUi();
    }

    private void AmbientSoundToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.AmbientSoundEnabled = AmbientSoundToggle.IsChecked == true;
        _host.StopAmbientPreview();
        _host.RefreshAmbientSound();
        UpdateAmbientSoundStatus();
        _host.SaveNow();
    }

    private void AmbientVolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.AmbientVolume = (int)Math.Round(AmbientVolumeSlider.Value);
        AmbientVolumeValue.Text = $"{_settings.AmbientVolume}";
        _host.RefreshAmbientSound();
        _host.SaveNow();
    }

    private void InitTimeThemeCombos()
    {
        _timeThemeOptions.Clear();
        foreach (ThemeKind kind in ThemeCatalog.Order)
        {
            _timeThemeOptions.Add(new ThemeOption(ThemeCatalog.Get(kind).Name, kind));
        }

        ComboBox[] combos = { TimeMorningCombo, TimeDayCombo, TimeEveningCombo, TimeNightCombo };
        foreach (ComboBox combo in combos)
        {
            combo.ItemsSource = _timeThemeOptions;
        }
    }

    private ThemeOption FindTimeThemeOption(ThemeKind kind) =>
        _timeThemeOptions.FirstOrDefault(o => o.Theme == kind) ?? _timeThemeOptions[0];

    private void LoadTimeThemeUi()
    {
        TimeThemeToggle.IsChecked = _settings.TimeThemeEnabled;
        TimeMorningCombo.SelectedItem = FindTimeThemeOption(_settings.TimeThemeMorning);
        TimeDayCombo.SelectedItem = FindTimeThemeOption(_settings.TimeThemeDay);
        TimeEveningCombo.SelectedItem = FindTimeThemeOption(_settings.TimeThemeEvening);
        TimeNightCombo.SelectedItem = FindTimeThemeOption(_settings.TimeThemeNight);
        UpdateTimeThemeEnabledUi();
    }

    private void UpdateTimeThemeEnabledUi()
    {
        bool enabled = _settings.TimeThemeEnabled;
        TimeMorningCombo.IsEnabled = enabled;
        TimeDayCombo.IsEnabled = enabled;
        TimeEveningCombo.IsEnabled = enabled;
        TimeNightCombo.IsEnabled = enabled;
    }

    private void TimeThemeToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.TimeThemeEnabled = TimeThemeToggle.IsChecked == true;
        UpdateTimeThemeEnabledUi();
        _host.SaveNow();
        _host.RefreshTimeTheme();
    }

    private void TimeThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;

        if ((TimeMorningCombo.SelectedItem as ThemeOption)?.Theme is ThemeKind morning) _settings.TimeThemeMorning = morning;
        if ((TimeDayCombo.SelectedItem as ThemeOption)?.Theme is ThemeKind day) _settings.TimeThemeDay = day;
        if ((TimeEveningCombo.SelectedItem as ThemeOption)?.Theme is ThemeKind evening) _settings.TimeThemeEvening = evening;
        if ((TimeNightCombo.SelectedItem as ThemeOption)?.Theme is ThemeKind night) _settings.TimeThemeNight = night;

        _host.SaveNow();
        if (_settings.TimeThemeEnabled) _host.RefreshTimeTheme();
    }

    private void LoadFocusUi()
    {
        FocusToggle.IsChecked = _host.FocusActive;
        Focus15.IsChecked = _settings.FocusMinutes == 15;
        Focus25.IsChecked = _settings.FocusMinutes == 25;
        Focus45.IsChecked = _settings.FocusMinutes == 45;
        Focus60.IsChecked = _settings.FocusMinutes == 60;
        UpdateFocusStatus();
    }

    private void UpdateFocusStatus()
    {
        if (_host.FocusActive)
        {
            TimeSpan remaining = _host.FocusRemaining;
            if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;
            int totalMinutes = (int)remaining.TotalMinutes;
            FocusStatus.Text = $"专注中 · 剩余 {totalMinutes:00}:{remaining.Seconds:00} · 结束后自动恢复";
        }
        else
        {
            FocusStatus.Text = "未开始";
        }
    }

    private void FocusToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        if (FocusToggle.IsChecked == true)
        {
            _host.StartFocusSession();
        }
        else
        {
            _host.StopFocusSession(celebrate: false);
        }
    }

    private void FocusLength_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _settings.FocusMinutes = sender == Focus15 ? 15
            : sender == Focus45 ? 45
            : sender == Focus60 ? 60
            : 25;
        _host.SaveNow();
    }

    private void InitCountdownThemeCombo()
    {
        _countdownThemeOptions.Clear();
        _countdownThemeOptions.Add(new ThemeOption("不切换", null));
        foreach (ThemeKind kind in ThemeCatalog.Order)
        {
            _countdownThemeOptions.Add(new ThemeOption(ThemeCatalog.Get(kind).Name, kind));
        }
        CountdownThemeCombo.ItemsSource = _countdownThemeOptions;
    }

    private void InitCountdownSkinCombos()
    {
        _countdownSkinOptions.Clear();
        _countdownSkinOptions.Add(new SkinOption("暗夜金", WeatherSkin.Dark));
        _countdownSkinOptions.Add(new SkinOption("浅色", WeatherSkin.Light));
        _countdownSkinOptions.Add(new SkinOption("霓虹", WeatherSkin.Neon));
        _countdownSkinOptions.Add(new SkinOption("暖阳", WeatherSkin.Warm));
        _countdownSkinOptions.Add(new SkinOption("极简", WeatherSkin.Minimal));
        _countdownSkinOptions.Add(new SkinOption("极光", WeatherSkin.Aurora));
        _countdownSkinOptions.Add(new SkinOption("樱花", WeatherSkin.Sakura));
        _countdownSkinOptions.Add(new SkinOption("海洋", WeatherSkin.Ocean));
        _countdownSkinOptions.Add(new SkinOption("赛博", WeatherSkin.Cyber));
        _countdownSkinOptions.Add(new SkinOption("星空", WeatherSkin.Starry));
        CountdownSkinCombo.ItemsSource = _countdownSkinOptions;

        _countdownCycleOptions.Clear();
        _countdownCycleOptions.Add(new CycleOption("最近的一个", 0));
        _countdownCycleOptions.Add(new CycleOption("每 5 秒轮换", 5));
        _countdownCycleOptions.Add(new CycleOption("每 10 秒轮换", 10));
        _countdownCycleOptions.Add(new CycleOption("每 15 秒轮换", 15));
        _countdownCycleOptions.Add(new CycleOption("每 30 秒轮换", 30));
        CountdownCycleCombo.ItemsSource = _countdownCycleOptions;
    }

    private void InitCountdownDateCombos()
    {
        _countdownDateUpdating = true;

        int year = DateTime.Today.Year;
        var years = new List<int>();
        for (int y = year - 20; y <= year + 30; y++) years.Add(y);
        CountdownYearCombo.ItemsSource = years;

        var months = new List<int>();
        for (int m = 1; m <= 12; m++) months.Add(m);
        CountdownMonthCombo.ItemsSource = months;

        var hours = new List<int>();
        for (int h = 0; h <= 23; h++) hours.Add(h);
        CountdownHourCombo.ItemsSource = hours;

        var minutes = new List<int>();
        for (int mi = 0; mi <= 59; mi++) minutes.Add(mi);
        CountdownMinuteCombo.ItemsSource = minutes;

        RebuildCountdownDayOptions(DateTime.Today.Year, DateTime.Today.Month, DateTime.Today.Day);
        _countdownDateUpdating = false;
    }

    private void RebuildCountdownDayOptions(int year, int month, int selectedDay)
    {
        bool previous = _countdownDateUpdating;
        _countdownDateUpdating = true;

        int safeYear = Math.Clamp(year, 1, 9999);
        int safeMonth = Math.Clamp(month, 1, 12);
        int maxDay = DateTime.DaysInMonth(safeYear, safeMonth);
        var days = new List<int>();
        for (int d = 1; d <= maxDay; d++) days.Add(d);
        CountdownDayCombo.ItemsSource = days;
        CountdownDayCombo.SelectedItem = Math.Clamp(selectedDay, 1, maxDay);

        _countdownDateUpdating = previous;
    }

    private void EnsureCountdownYearOption(int year)
    {
        if (CountdownYearCombo.ItemsSource is not List<int> years || years.Contains(year)) return;

        bool previous = _countdownDateUpdating;
        _countdownDateUpdating = true;
        years.Add(year);
        years.Sort();
        CountdownYearCombo.ItemsSource = null;
        CountdownYearCombo.ItemsSource = years;
        CountdownYearCombo.SelectedItem = year;
        _countdownDateUpdating = previous;
    }

    private CountdownItem? SelectedCountdown =>
        _countdownSelectedIndex >= 0 && _countdownSelectedIndex < _settings.Countdowns.Count
            ? _settings.Countdowns[_countdownSelectedIndex]
            : null;

    private void LoadCountdownUi()
    {
        CountdownToggle.IsChecked = _settings.CountdownEnabled;
        CountdownPosXSlider.Value = Math.Round(_settings.CountdownDesktopX * 100);
        CountdownPosYSlider.Value = Math.Round(_settings.CountdownDesktopY * 100);
        CountdownScaleSlider.Value = Math.Round(_settings.CountdownScale * 100);
        CountdownOpacitySlider.Value = Math.Round(_settings.CountdownOpacity * 100);

        _countdownDateUpdating = true;
        CountdownSkinCombo.SelectedItem =
            _countdownSkinOptions.FirstOrDefault(o => o.Skin == _settings.CountdownSkin) ?? _countdownSkinOptions[0];
        CountdownCycleCombo.SelectedItem =
            _countdownCycleOptions.FirstOrDefault(o => o.Seconds == _settings.CountdownCycleSeconds) ?? _countdownCycleOptions[0];
        _countdownDateUpdating = false;

        if (_countdownSelectedIndex < 0 && _settings.Countdowns.Count > 0) _countdownSelectedIndex = 0;
        if (_countdownSelectedIndex >= _settings.Countdowns.Count) _countdownSelectedIndex = _settings.Countdowns.Count - 1;

        RebuildCountdownList();
        LoadCountdownEditor();
        UpdateCountdownLabels();
    }

    private void RebuildCountdownList()
    {
        CountdownListPanel.Children.Clear();

        for (int i = 0; i < _settings.Countdowns.Count; i++)
        {
            CountdownItem item = _settings.Countdowns[i];
            int index = i;
            bool selected = i == _countdownSelectedIndex;

            var row = new Border
            {
                Tag = index,
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 6),
                BorderThickness = new Thickness(1),
                Background = (Brush)FindResource(selected ? "ChipSelectedBrush" : "ChipBrush"),
                BorderBrush = (Brush)FindResource(selected ? "AccentBrush" : "ChipLineBrush"),
                Cursor = Cursors.Hand,
            };
            row.MouseLeftButtonDown += CountdownRow_MouseLeftButtonDown;

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = item.Title,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
            });
            var detail = new TextBlock
            {
                Text = DescribeCountdownItem(item),
                FontSize = 11.5,
                Margin = new Thickness(0, 2, 0, 0),
            };
            detail.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            stack.Children.Add(detail);

            row.Child = stack;
            CountdownListPanel.Children.Add(row);
        }
    }

    private static string DescribeCountdownItem(CountdownItem item)
    {
        if (!EffectHost.TryParseCountdownTarget(item.Target, out DateTime target, out bool hasTime))
        {
            return "日期无效";
        }

        DateTime now = DateTime.Now;
        string dateText = hasTime ? target.ToString("yyyy-MM-dd HH:mm") : target.ToString("yyyy-MM-dd");

        if (!hasTime)
        {
            int days = (target.Date - now.Date).Days;
            if (days > 0) return $"{dateText} · 还有 {days} 天";
            if (days == 0) return $"{dateText} · 就是今天";
            return $"{dateText} · 已过去 {-days} 天";
        }

        TimeSpan diff = target - now;
        if (diff.TotalSeconds > 0 && diff.TotalSeconds < 86400)
        {
            return $"{dateText} · 还有 {(int)diff.TotalHours:00}:{diff.Minutes:00}:{diff.Seconds:00}";
        }

        if (diff.TotalSeconds <= 0 && diff.TotalSeconds > -86400)
        {
            TimeSpan elapsed = -diff;
            return $"{dateText} · 已过去 {(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
        }

        int d = (int)Math.Ceiling(Math.Abs(diff.TotalSeconds) / 86400.0);
        return diff.TotalSeconds > 0 ? $"{dateText} · 还有 {d} 天" : $"{dateText} · 已过去 {d} 天";
    }

    private void LoadCountdownEditor()
    {
        CountdownItem? item = SelectedCountdown;
        bool hasSelection = item != null;

        CountdownEditorTitle.Text = hasSelection ? "编辑日子" : "尚未选择日子,点击「+ 新增」添加";
        CountdownTitleBox.IsEnabled = hasSelection;
        CountdownYearCombo.IsEnabled = hasSelection;
        CountdownMonthCombo.IsEnabled = hasSelection;
        CountdownDayCombo.IsEnabled = hasSelection;
        CountdownTimeToggle.IsEnabled = hasSelection;
        CountdownCelebrateToggle.IsEnabled = hasSelection;
        CountdownThemeCombo.IsEnabled = hasSelection;
        CountdownDeleteButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;

        if (!hasSelection)
        {
            CountdownTitleBox.Text = string.Empty;
            _countdownDateUpdating = true;
            CountdownTimeToggle.IsChecked = false;
            CountdownHourCombo.IsEnabled = false;
            CountdownMinuteCombo.IsEnabled = false;
            _countdownDateUpdating = false;
            return;
        }

        CountdownTitleBox.Text = item!.Title;
        CountdownCelebrateToggle.IsChecked = item.Celebrate;
        CountdownThemeCombo.SelectedItem =
            _countdownThemeOptions.FirstOrDefault(o => o.Theme == item.Theme) ?? _countdownThemeOptions[0];

        DateTime target;
        bool hasTime;
        if (!EffectHost.TryParseCountdownTarget(item.Target, out target, out hasTime))
        {
            target = DateTime.Today.AddDays(7);
            hasTime = false;
        }

        _countdownDateUpdating = true;
        EnsureCountdownYearOption(target.Year);
        CountdownYearCombo.SelectedItem = target.Year;
        CountdownMonthCombo.SelectedItem = target.Month;
        RebuildCountdownDayOptions(target.Year, target.Month, target.Day);
        CountdownTimeToggle.IsChecked = hasTime;
        CountdownHourCombo.SelectedItem = target.Hour;
        CountdownMinuteCombo.SelectedItem = target.Minute;
        CountdownHourCombo.IsEnabled = hasTime;
        CountdownMinuteCombo.IsEnabled = hasTime;
        _countdownDateUpdating = false;
    }

    private void CountdownRow_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_loading) return;
        if (sender is FrameworkElement element && element.Tag is int index &&
            index >= 0 && index < _settings.Countdowns.Count)
        {
            _countdownSelectedIndex = index;
            RebuildCountdownList();
            LoadCountdownEditor();
            UpdateCountdownLabels();
        }
    }

    private void CountdownNewButton_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.Countdowns.Add(new CountdownItem
        {
            Title = "新的日子",
            Target = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"),
            Celebrate = true,
            Theme = null,
        });
        _countdownSelectedIndex = _settings.Countdowns.Count - 1;
        RebuildCountdownList();
        LoadCountdownEditor();
        UpdateCountdownLabels();
        _host.RefreshCountdown();
        _host.SaveNow();
    }

    private void CountdownDeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (_countdownSelectedIndex < 0 || _countdownSelectedIndex >= _settings.Countdowns.Count) return;

        _settings.Countdowns.RemoveAt(_countdownSelectedIndex);
        if (_countdownSelectedIndex >= _settings.Countdowns.Count)
        {
            _countdownSelectedIndex = _settings.Countdowns.Count - 1;
        }

        RebuildCountdownList();
        LoadCountdownEditor();
        UpdateCountdownLabels();
        _host.RefreshCountdown();
        _host.SaveNow();
    }

    private void PauseOnLockToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.PauseOnLock = PauseOnLockToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CountdownToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CountdownEnabled = CountdownToggle.IsChecked == true;

        if (_settings.CountdownEnabled && _settings.Countdowns.Count == 0)
        {
            _settings.Countdowns.Add(new CountdownItem
            {
                Title = "重要日子",
                Target = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"),
                Celebrate = true,
            });
            _countdownSelectedIndex = 0;
            RebuildCountdownList();
            LoadCountdownEditor();
            UpdateCountdownLabels();
        }

        _host.RefreshCountdown();
        _host.SaveNow();
    }

    private void CountdownTitleBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        CountdownItem? item = SelectedCountdown;
        if (item == null) return;

        item.Title = CountdownTitleBox.Text.Trim();
        if (item.Title.Length == 0) item.Title = "重要日子";
        CountdownTitleBox.Text = item.Title;
        RebuildCountdownList();
        _host.RefreshCountdown();
        _host.SaveNow();
    }

    private void CountdownDateCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _countdownDateUpdating) return;

        int year = CountdownYearCombo.SelectedItem is int y ? y : DateTime.Today.Year;
        int month = CountdownMonthCombo.SelectedItem is int m ? m : DateTime.Today.Month;
        int day = CountdownDayCombo.SelectedItem is int d ? d : 1;
        int maxDay = DateTime.DaysInMonth(year, month);
        if (day > maxDay || CountdownDayCombo.Items.Count != maxDay)
        {
            RebuildCountdownDayOptions(year, month, Math.Min(day, maxDay));
        }

        ApplyCountdownDateFromCombos();
    }

    private void CountdownTimeToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _countdownDateUpdating) return;

        bool hasTime = CountdownTimeToggle.IsChecked == true;
        CountdownHourCombo.IsEnabled = hasTime;
        CountdownMinuteCombo.IsEnabled = hasTime;
        ApplyCountdownDateFromCombos();
    }

    private void ApplyCountdownDateFromCombos()
    {
        CountdownItem? item = SelectedCountdown;
        if (item == null) return;
        if (CountdownYearCombo.SelectedItem is not int year) return;
        if (CountdownMonthCombo.SelectedItem is not int month) return;
        if (CountdownDayCombo.SelectedItem is not int day) return;

        int maxDay = DateTime.DaysInMonth(year, month);
        if (day > maxDay) day = maxDay;

        bool hasTime = CountdownTimeToggle.IsChecked == true;
        int hour = CountdownHourCombo.SelectedItem is int h ? h : 0;
        int minute = CountdownMinuteCombo.SelectedItem is int mi ? mi : 0;

        item.Target = hasTime
            ? $"{year:0000}-{month:00}-{day:00} {hour:00}:{minute:00}"
            : $"{year:0000}-{month:00}-{day:00}";

        RebuildCountdownList();
        _host.RefreshCountdown();
        UpdateCountdownLabels();
        _host.SaveNow();
    }

    private void CountdownCelebrateToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        CountdownItem? item = SelectedCountdown;
        if (item == null) return;
        item.Celebrate = CountdownCelebrateToggle.IsChecked == true;
        _host.SaveNow();
    }

    private void CountdownThemeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        CountdownItem? item = SelectedCountdown;
        if (item == null) return;
        item.Theme = (CountdownThemeCombo.SelectedItem as ThemeOption)?.Theme;
        _host.RefreshCountdown();
        _host.SaveNow();
    }

    private void CountdownSkinCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _countdownDateUpdating) return;
        if (CountdownSkinCombo.SelectedItem is not SkinOption option) return;

        _settings.CountdownSkin = option.Skin;
        _host.RefreshCountdown();
        _host.SaveNow();
    }

    private void CountdownCycleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _countdownDateUpdating) return;
        if (CountdownCycleCombo.SelectedItem is not CycleOption option) return;

        _settings.CountdownCycleSeconds = option.Seconds;
        _host.RefreshCountdown();
        _host.SaveNow();
    }

    private void CountdownSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.CountdownDesktopX = Math.Round(CountdownPosXSlider.Value) / 100.0;
        _settings.CountdownDesktopY = Math.Round(CountdownPosYSlider.Value) / 100.0;
        _settings.CountdownScale = Math.Round(CountdownScaleSlider.Value) / 100.0;
        _settings.CountdownOpacity = Math.Round(CountdownOpacitySlider.Value) / 100.0;
        UpdateCountdownLabels();
        _host.RefreshCountdown();
        _host.SaveNow();
    }

    private void UpdateCountdownLabels()
    {
        CountdownPosXValue.Text = $"{Math.Round(CountdownPosXSlider.Value):0}%";
        CountdownPosYValue.Text = $"{Math.Round(CountdownPosYSlider.Value):0}%";
        CountdownScaleValue.Text = $"{Math.Round(CountdownScaleSlider.Value):0}%";
        CountdownOpacityValue.Text = $"{Math.Round(CountdownOpacitySlider.Value):0}%";

        CountdownItem? item = SelectedCountdown;
        if (item == null)
        {
            CountdownHint.Text = "点击「+ 新增」添加一个日子";
            return;
        }

        if (!EffectHost.TryParseCountdownTarget(item.Target, out DateTime target, out bool hasTime))
        {
            CountdownHint.Text = "请选择目标日期";
            return;
        }

        DateTime now = DateTime.Now;
        string dateText = hasTime ? target.ToString("yyyy-MM-dd HH:mm") : target.ToString("yyyy-MM-dd");
        if (hasTime)
        {
            TimeSpan diff = target - now;
            if (diff.TotalSeconds > 0 && diff.TotalSeconds < 86400)
            {
                CountdownHint.Text = $"预览:{dateText},将在 {(int)diff.TotalHours:00}:{diff.Minutes:00}:{diff.Seconds:00} 后到达";
            }
            else
            {
                int days = (int)Math.Ceiling(Math.Abs(diff.TotalSeconds) / 86400.0);
                CountdownHint.Text = diff.TotalSeconds > 0
                    ? $"预览:{dateText},还有 {days} 天"
                    : $"预览:{dateText},已过去 {days} 天";
            }
        }
        else
        {
            int days = (target.Date - now.Date).Days;
            CountdownHint.Text = days > 0
                ? $"预览:{dateText},还有 {days} 天"
                : days == 0
                    ? $"预览:{dateText},就是今天"
                    : $"预览:{dateText},已过去 {-days} 天";
        }
    }

    private void InitReminderCombos()
    {
        _reminderIntervalOptions.Clear();
        _reminderIntervalOptions.Add(new IntervalOption("15 分钟", 15));
        _reminderIntervalOptions.Add(new IntervalOption("30 分钟", 30));
        _reminderIntervalOptions.Add(new IntervalOption("45 分钟", 45));
        _reminderIntervalOptions.Add(new IntervalOption("60 分钟", 60));
        _reminderIntervalOptions.Add(new IntervalOption("90 分钟", 90));
        _reminderIntervalOptions.Add(new IntervalOption("120 分钟", 120));
        SedentaryIntervalCombo.ItemsSource = _reminderIntervalOptions;
        WaterIntervalCombo.ItemsSource = _reminderIntervalOptions;
        InitializeCustomReminderDate();
    }

    private void LoadReminderUi()
    {
        SedentaryToggle.IsChecked = _settings.SedentaryReminderEnabled;
        WaterToggle.IsChecked = _settings.WaterReminderEnabled;
        RefreshCustomReminderList();
        SedentaryIntervalCombo.SelectedItem =
            _reminderIntervalOptions.FirstOrDefault(o => o.Minutes == _settings.SedentaryIntervalMinutes)
            ?? _reminderIntervalOptions[2];
        WaterIntervalCombo.SelectedItem =
            _reminderIntervalOptions.FirstOrDefault(o => o.Minutes == _settings.WaterIntervalMinutes)
            ?? _reminderIntervalOptions[3];
        UpdateReminderStatuses();
    }

    private void UpdateReminderStatuses()
    {
        RefreshCustomReminderList();
        if (!_settings.SedentaryReminderEnabled)
        {
            SedentaryStatus.Text = "未启用";
        }
        else
        {
            TimeSpan remain = _host.SedentaryReminderRemaining;
            if (remain < TimeSpan.Zero) remain = TimeSpan.Zero;
            int totalSeconds = (int)remain.TotalSeconds;
            SedentaryStatus.Text =
                $"每 {_settings.SedentaryIntervalMinutes} 分钟提醒一次 · 下次在 {totalSeconds / 60:00}:{totalSeconds % 60:00} 后";
        }

        if (!_settings.WaterReminderEnabled)
        {
            WaterStatus.Text = "未启用";
        }
        else
        {
            TimeSpan remain = _host.WaterReminderRemaining;
            if (remain < TimeSpan.Zero) remain = TimeSpan.Zero;
            int totalSeconds = (int)remain.TotalSeconds;
            WaterStatus.Text =
                $"每 {_settings.WaterIntervalMinutes} 分钟提醒一次 · 下次在 {totalSeconds / 60:00}:{totalSeconds % 60:00} 后";
        }
    }

    private void SedentaryToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.SedentaryReminderEnabled = SedentaryToggle.IsChecked == true;
        _host.RefreshReminders();
        UpdateReminderStatuses();
        _host.SaveNow();
    }

    private void WaterToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.WaterReminderEnabled = WaterToggle.IsChecked == true;
        _host.RefreshReminders();
        UpdateReminderStatuses();
        _host.SaveNow();
    }

    private void ReminderIntervalCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (SedentaryIntervalCombo.SelectedItem is IntervalOption sedentary)
        {
            _settings.SedentaryIntervalMinutes = sedentary.Minutes;
        }
        if (WaterIntervalCombo.SelectedItem is IntervalOption water)
        {
            _settings.WaterIntervalMinutes = water.Minutes;
        }
        _host.RefreshReminders();
        UpdateReminderStatuses();
        _host.SaveNow();
    }

    private void InitShutdownTimeCombos()
    {
        _shutdownTimeUpdating = true;

        var hours = new List<int>();
        for (int h = 0; h <= 23; h++) hours.Add(h);
        ShutdownHourCombo.ItemsSource = hours;

        var minutes = new List<int>();
        for (int m = 0; m <= 59; m++) minutes.Add(m);
        ShutdownMinuteCombo.ItemsSource = minutes;

        _shutdownTimeUpdating = false;
    }

    private void LoadShutdownUi()
    {
        ShutdownToggle.IsChecked = _settings.AutoShutdownEnabled;
        ShutdownDailyToggle.IsChecked = _settings.AutoShutdownRepeatDaily;

        int hour = 23;
        int minute = 0;
        if (EffectHost.TryParseShutdownTime(_settings.AutoShutdownTime, out int h, out int m))
        {
            hour = h;
            minute = m;
        }

        _shutdownTimeUpdating = true;
        ShutdownHourCombo.SelectedItem = hour;
        ShutdownMinuteCombo.SelectedItem = minute;
        _shutdownTimeUpdating = false;

        UpdateShutdownStatus();
    }

    /// <summary>宿主触发/取消定时关机后同步界面状态。</summary>
    public void RefreshShutdownUi()
    {
        _loading = true;
        LoadShutdownUi();
        _loading = false;
        UpdateShutdownStatus();
    }

    private void UpdateShutdownStatus()
    {
        bool pending = _host.ShutdownPending;
        CancelShutdownButton.Visibility = pending ? Visibility.Visible : Visibility.Collapsed;

        if (pending)
        {
            int seconds = Math.Max(0, (int)Math.Ceiling(_host.ShutdownPendingRemaining.TotalSeconds));
            ShutdownStatus.Text = $"即将关机:约 {seconds} 秒后关闭电脑";
            return;
        }

        if (!_settings.AutoShutdownEnabled)
        {
            ShutdownStatus.Text = "未启用";
            return;
        }

        if (!EffectHost.TryParseShutdownTime(_settings.AutoShutdownTime, out int hour, out int minute))
        {
            ShutdownStatus.Text = "时间格式无效";
            return;
        }

        DateTime now = DateTime.Now;
        DateTime next = new(now.Year, now.Month, now.Day, hour, minute, 0);
        if (next <= now) next = next.AddDays(1);
        TimeSpan remain = next - now;

        string when = next.Date == now.Date ? "今天"
            : next.Date == now.Date.AddDays(1) ? "明天"
            : next.ToString("MM-dd");
        string repeat = _settings.AutoShutdownRepeatDaily ? "每天 " : "仅一次 ";
        ShutdownStatus.Text = $"{repeat}将于{when} {hour:00}:{minute:00} 关机(剩余 {remain.Hours:00}:{remain.Minutes:00}:{remain.Seconds:00})";
    }

    private void ShutdownToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.AutoShutdownEnabled = ShutdownToggle.IsChecked == true;
        if (!_settings.AutoShutdownEnabled)
        {
            _host.CancelPendingShutdown(silent: true);
        }

        _host.RefreshAutoShutdown();
        UpdateShutdownStatus();
        _host.SaveNow();
    }

    private void ShutdownTimeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _shutdownTimeUpdating) return;
        if (ShutdownHourCombo.SelectedItem is not int hour || ShutdownMinuteCombo.SelectedItem is not int minute) return;

        _settings.AutoShutdownTime = $"{hour:00}:{minute:00}";
        _host.RefreshAutoShutdown();
        UpdateShutdownStatus();
        _host.SaveNow();
    }

    private void ShutdownDailyToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.AutoShutdownRepeatDaily = ShutdownDailyToggle.IsChecked == true;
        UpdateShutdownStatus();
        _host.SaveNow();
    }

    private void CancelShutdown_Click(object sender, RoutedEventArgs e)
    {
        _host.CancelPendingShutdown(silent: false);
        UpdateShutdownStatus();
    }

    private void UpdateWallpaperHint()
    {
        string status = _host.WallpaperStatus;
        string text = "所有主题都会根据壁纸明暗调整特效透明度与粒子对比度；贴图主题还会切换适合浅色壁纸的素材。";
        if (!string.IsNullOrEmpty(status)) text += "\n" + status;
        if (WallpaperAdaptiveHint.Text != text) WallpaperAdaptiveHint.Text = text;
    }

    public void RefreshWindowsAccentUi()
    {
        if (WallpaperAccentSyncToggle == null) return;
        bool enabled = _settings.WallpaperAccentSyncEnabled;
        bool wasLoading = _loading;
        _loading = true;
        try
        {
            if (WallpaperAccentSyncToggle.IsChecked != enabled)
                WallpaperAccentSyncToggle.IsChecked = enabled;
            if (WallpaperAccentTransparencyToggle.IsChecked != _settings.WallpaperAccentTransparency)
                WallpaperAccentTransparencyToggle.IsChecked = _settings.WallpaperAccentTransparency;
        }
        finally { _loading = wasLoading; }

        WallpaperAccentApplyButton.IsEnabled = enabled;
        WallpaperAccentTransparencyToggle.IsEnabled = enabled;
        string status = _host.WindowsAccentStatus;
        if (WallpaperAccentStatus.Text != status) WallpaperAccentStatus.Text = status;
        string hint = enabled
            ? "更换壁纸或轮播时会自动更新；关闭此开关或退出拾光桌后恢复系统原色。"
            : "开启后会自动跟随壁纸取色，也可以手动立即取色。";
        if (WallpaperAccentHint.Text != hint) WallpaperAccentHint.Text = hint;

        AccentColor? color = _host.WindowsAccentColor;
        Color swatchColor = enabled && color.HasValue
            ? Color.FromRgb(color.Value.R, color.Value.G, color.Value.B)
            : Color.FromRgb(0x5E, 0x8C, 0xBE);
        if (WallpaperAccentSwatch.Background is not SolidColorBrush brush || brush.Color != swatchColor)
            WallpaperAccentSwatch.Background = new SolidColorBrush(swatchColor);
        WallpaperAccentSwatch.Opacity = enabled && color.HasValue ? 1 : 0.35;
    }

    public void RefreshBuiltinWallpaperUi()
    {
        if (BuiltinWallpaperToggle == null) return;
        string state = $"{_settings.ThemeWallpaperEnabled}|{_settings.StopWallpaperEngineForBuiltinWallpaper}|{_settings.BuiltinWallpaperAutoRotate}|{_settings.BuiltinWallpaperRandomOrder}|{_settings.BuiltinWallpaperFavoritesOnly}|{WallpaperFavoritesFilter.IsChecked}|{_settings.BuiltinWallpaperIndex}|{_host.BuiltinWallpaperStatus}|{BuiltinWallpaperService.BingPreviewPath}|{string.Join(',', _settings.FavoriteWallpapers)}|{string.Join(',', _settings.ExcludedWallpapers)}";
        if (_wallpaperCards.Count == BuiltinWallpaperCatalog.Count && state == _wallpaperUiState) return;
        _wallpaperUiState = state;
        bool wasLoading = _loading;
        _loading = true;
        try
        {
            BuiltinWallpaperToggle.IsChecked = _settings.ThemeWallpaperEnabled;
            StopWallpaperEngineToggle.IsChecked = _settings.StopWallpaperEngineForBuiltinWallpaper;
            BuiltinWallpaperAutoRotateToggle.IsChecked = _settings.BuiltinWallpaperAutoRotate;
            WallpaperRandomToggle.IsChecked = _settings.BuiltinWallpaperRandomOrder;
            WallpaperFavoriteRotationToggle.IsChecked = _settings.BuiltinWallpaperFavoritesOnly;
            if (_wallpaperCards.Count != BuiltinWallpaperCatalog.Count) BuildBuiltinWallpaperGallery();
            RefreshBingWallpaperPreview();
            foreach (var pair in _wallpaperCards)
            {
                string key = BuiltinWallpaperCatalog.Key(pair.Key);
                bool favorite = _settings.FavoriteWallpapers.Contains(key);
                pair.Value.Visibility = WallpaperFavoritesFilter.IsChecked != true || favorite
                    ? Visibility.Visible : Visibility.Collapsed;
                string star = favorite ? "★" : "☆";
                if (_wallpaperFavoriteButtons[pair.Key].Content as string != star)
                {
                    _wallpaperFavoriteButtons[pair.Key].Content = star;
                    _wallpaperFavoriteButtons[pair.Key].ToolTip = favorite ? "取消收藏" : "收藏壁纸";
                }
                _wallpaperRotationChecks[pair.Key].IsChecked = !_settings.ExcludedWallpapers.Contains(key);
                bool selected = pair.Key == _settings.BuiltinWallpaperIndex;
                if (_wallpaperUiSelectedIndex < 0 || pair.Key == _wallpaperUiSelectedIndex || selected)
                {
                    pair.Value.SetResourceReference(Border.BorderBrushProperty,
                        selected ? "AccentBrush" : "LineBrush");
                    pair.Value.BorderThickness = new Thickness(selected ? 2 : 1);
                }
            }
            _wallpaperUiSelectedIndex = _settings.BuiltinWallpaperIndex;
            var candidates = BuiltinWallpaperCatalog.RotationCandidates(_settings.ExcludedWallpapers,
                _settings.FavoriteWallpapers, _settings.BuiltinWallpaperFavoritesOnly);
            bool includesBing = candidates.Contains(0);
            int images = candidates.Length - (includesBing ? 1 : 0);
            WallpaperManagementSummary.Text = $"收藏 {_settings.FavoriteWallpapers.Count} 张 · 可轮换 {images} 张壁纸" +
                (includesBing ? " + Bing 每日壁纸" : "") +
                (candidates.Length == 0 ? "（请收藏壁纸或启用图片轮换）" : "");
            string status = _host.BuiltinWallpaperStatus;
            BuiltinWallpaperHint.Text = string.IsNullOrWhiteSpace(status)
                ? "使用 Bing 每日壁纸或本地内置壁纸；关闭后恢复原壁纸。"
                : $"{status}。关闭后恢复原壁纸。";
        }
        finally { _loading = wasLoading; }
    }

    private void BuildBuiltinWallpaperGallery()
    {
        for (int index = _wallpaperCards.Count; index < BuiltinWallpaperCatalog.Count; index++)
        {
            var image = new Image
            {
                Width = 144,
                Height = 80,
                Stretch = Stretch.UniformToFill,
            };
            var placeholder = new TextBlock
            {
                Text = "Bing 每日壁纸",
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed,
            };
            if (index == 0)
            {
                _bingWallpaperImage = image;
                _bingWallpaperPlaceholder = placeholder;
            }
            else
            {
                image.Source = LoadWallpaperPreview(BuiltinWallpaperCatalog.PreviewUri(index));
            }

            var preview = new Grid { Width = 144, Height = 80 };
            preview.SetResourceReference(Panel.BackgroundProperty, "CardBrush");
            preview.Children.Add(image);
            preview.Children.Add(placeholder);

            var content = new StackPanel();
            content.Children.Add(preview);
            content.Children.Add(new TextBlock
            {
                Text = BuiltinWallpaperCatalog.DisplayName(index),
                Margin = new Thickness(3, 7, 3, 2),
                TextTrimming = TextTrimming.CharacterEllipsis,
            });

            var button = new Button
            {
                Style = (Style)FindResource("WallpaperTileButton"),
                Tag = index,
                Content = content,
                Padding = new Thickness(0),
                ToolTip = BuiltinWallpaperCatalog.DisplayName(index),
            };
            button.Click += BuiltinWallpaperCard_Click;

            var favoriteButton = new Button
            {
                Style = (Style)FindResource("FavoriteIconButton"),
                Content = "☆",
                ToolTip = "收藏壁纸",
            };
            int wallpaperIndex = index;
            favoriteButton.Click += (_, _) =>
            {
                string key = BuiltinWallpaperCatalog.Key(wallpaperIndex);
                if (!_settings.FavoriteWallpapers.Remove(key)) _settings.FavoriteWallpapers.Add(key);
                _host.ScheduleSave();
                RefreshBuiltinWallpaperUi();
            };
            var rotationCheck = new CheckBox
            {
                Content = "轮换", FontSize = 11, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0),
                ToolTip = "取消勾选后，这张壁纸不会参与自动或下一张切换；仍可手动选择",
            };
            rotationCheck.SetResourceReference(Control.ForegroundProperty, "SubTextBrush");
            RoutedEventHandler rotationChanged = (_, _) =>
            {
                if (_loading) return;
                string key = BuiltinWallpaperCatalog.Key(wallpaperIndex);
                _settings.ExcludedWallpapers.Remove(key);
                if (rotationCheck.IsChecked != true) _settings.ExcludedWallpapers.Add(key);
                _host.ScheduleSave();
                RefreshBuiltinWallpaperUi();
            };
            rotationCheck.Checked += rotationChanged;
            rotationCheck.Unchecked += rotationChanged;
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
            actions.Children.Add(favoriteButton);
            actions.Children.Add(rotationCheck);
            if (BuiltinWallpaperCatalog.IsLocal(index))
            {
                string localKey = BuiltinWallpaperCatalog.Key(index);
                var deleteButton = new Button
                {
                    Style = (Style)FindResource("FavoriteIconButton"),
                    Content = "×", FontSize = 18,
                    Margin = new Thickness(7, 0, 0, 0),
                    ToolTip = "删除这张本地壁纸（不删除原文件）",
                };
                System.Windows.Automation.AutomationProperties.SetName(deleteButton,
                    "删除本地壁纸：" + BuiltinWallpaperCatalog.DisplayName(index));
                deleteButton.Click += async (_, _) => await DeleteLocalWallpaperAsync(localKey);
                actions.Children.Add(deleteButton);
            }
            var tile = new StackPanel();
            tile.Children.Add(button);
            tile.Children.Add(actions);
            _wallpaperFavoriteButtons.Add(index, favoriteButton);
            _wallpaperRotationChecks.Add(index, rotationCheck);

            var card = new Border
            {
                Width = 154,
                Padding = new Thickness(4),
                Margin = new Thickness(0, 0, 9, 9),
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Child = tile,
            };
            card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
            card.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
            BuiltinWallpaperGallery.Children.Add(card);
            _wallpaperCards.Add(index, card);
        }
    }

    private void RefreshBingWallpaperPreview()
    {
        string? path = BuiltinWallpaperService.BingPreviewPath;
        if (path == _bingPreviewPath) return;
        _bingPreviewPath = path;
        _bingWallpaperImage!.Source = path == null ? null : LoadWallpaperPreview(new Uri(path));
        _bingWallpaperPlaceholder!.Visibility = path == null ? Visibility.Visible : Visibility.Collapsed;
    }

    private static BitmapImage? LoadWallpaperPreview(Uri uri)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 240;
            bitmap.UriSource = uri;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch { return null; }
    }

    private void LoadAdaptiveAndAmbientUi()
    {
        RefreshBuiltinWallpaperUi();
        WallpaperAdaptiveToggle.IsChecked = _settings.WallpaperAdaptive;
        WallpaperTintToggle.IsChecked = _settings.WallpaperTintEnabled;
        WallpaperAccentSyncToggle.IsChecked = _settings.WallpaperAccentSyncEnabled;
        WallpaperAccentTransparencyToggle.IsChecked = _settings.WallpaperAccentTransparency;
        AmbientSoundToggle.IsChecked = _settings.AmbientSoundEnabled;
        AmbientFollowMode.IsChecked = _settings.AmbientFollowTheme;
        AmbientFixedMode.IsChecked = !_settings.AmbientFollowTheme;
        AmbientSceneCombo.SelectedIndex = (int)_settings.AmbientFixedScene - 1;
        AmbientFocusRainToggle.IsChecked = _settings.AmbientFocusRain;
        AmbientVolumeSlider.Value = _settings.AmbientVolume;
        AmbientVolumeValue.Text = $"{_settings.AmbientVolume}";
        AmbientVolumeSlider.IsEnabled = true;
        UpdateAmbientModeUi();
        UpdateAmbientSoundStatus();
        UpdateWallpaperHint();
        RefreshWindowsAccentUi();
    }

    private void UpdateAmbientSoundStatus()
    {
        AmbientSoundStatus.Text = _host.AmbientSoundStatus;
        AmbientPreviewButton.Content = _host.AmbientPreviewActive ? "停止试听" : "试听 10 秒";
    }

    private void WeatherThemeToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _settings.WeatherThemeEnabled = WeatherThemeToggle.IsChecked == true;
        _host.SaveNow();
        _host.RefreshWeatherTheme();
    }

    private void ScenePreset_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        ScenePreset preset = sender switch
        {
            _ when sender == SceneFocus => ScenePreset.Focus,
            _ when sender == SceneNight => ScenePreset.Night,
            _ when sender == SceneParty => ScenePreset.Party,
            _ when sender == SceneRainy => ScenePreset.Rainy,
            _ when sender == SceneMinimal => ScenePreset.Minimal,
            _ => ScenePreset.None,
        };

        _host.ApplyScenePreset(preset);
    }

    private void SetScenePresetUi()
    {
        SceneNone.IsChecked = _settings.ScenePreset == ScenePreset.None;
        SceneFocus.IsChecked = _settings.ScenePreset == ScenePreset.Focus;
        SceneNight.IsChecked = _settings.ScenePreset == ScenePreset.Night;
        SceneParty.IsChecked = _settings.ScenePreset == ScenePreset.Party;
        SceneRainy.IsChecked = _settings.ScenePreset == ScenePreset.Rainy;
        SceneMinimal.IsChecked = _settings.ScenePreset == ScenePreset.Minimal;
    }

    /// <summary>只刷新场景预设的选中状态,不重建整个设置页。</summary>
    public void RefreshScenePresetUi()
    {
        _loading = true;
        SetScenePresetUi();
        _loading = false;
    }

    /// <summary>拖动任务栏小条后同步"距右侧"滑块。</summary>
    public void RefreshSystemMonitorPosition()
    {
        _loading = true;
        SystemMonitorHistoryToggle.IsChecked = _settings.SystemMonitorHistoryEnabled;
        SystemMonitorOffsetSlider.Value = Math.Round(_settings.SystemMonitorOffsetX);
        SystemMonitorOffsetValue.Text = $"{_settings.SystemMonitorOffsetX:0}";
        _loading = false;
    }

    private void WeatherWidgetLayout_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || sender is not ComboBox { SelectedIndex: >= 0 } combo) return;
        var layout = (WeatherWidgetLayout)combo.SelectedIndex;
        if (_settings.WeatherWidgetLayout == layout) return;
        _settings.WeatherWidgetLayout = layout;
        _host.RefreshWeatherWindow();
        _host.SaveNow();
    }

    private void MonitorHistoryLayout_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || sender is not ComboBox { SelectedIndex: >= 0 } combo) return;
        var layout = (MonitorHistoryLayout)combo.SelectedIndex;
        if (_settings.MonitorHistoryLayout == layout) return;
        _settings.MonitorHistoryLayout = layout;
        _host.RefreshSystemMonitor();
        _host.SaveNow();
    }

    private void WeatherPlacement_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || sender is not ComboBox { SelectedIndex: >= 0 } combo) return;
        _settings.WeatherOnTaskbar = combo.SelectedIndex == 1;
        UpdateWeatherPlacementControls();
        _host.RefreshWeatherWindow();
        _host.SaveNow();
    }

    private void UpdateWeatherPlacementControls()
    {
        bool onDesktop = !_settings.WeatherOnTaskbar;
        WeatherPosXSlider.IsEnabled = onDesktop;
        WeatherPosYSlider.IsEnabled = onDesktop;
        WeatherWidgetLayoutCombo.IsEnabled = onDesktop;
        DesktopWeatherScaleRow.Visibility = onDesktop ? Visibility.Visible : Visibility.Collapsed;
        TaskbarWeatherControls.Visibility = onDesktop ? Visibility.Collapsed : Visibility.Visible;
    }

    private void WeatherDesktopToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _settings.WeatherOnDesktop = WeatherDesktopToggle.IsChecked == true;
        _host.SaveNow();
        _host.RefreshWeatherWindow();
    }

    private void WeatherForecastHoverToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.WeatherForecastOnHover = WeatherForecastHoverToggle.IsChecked == true;
        _host.RefreshWeatherWindow();
        _host.SaveNow();
    }

    private void WeatherPosXSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;

        _settings.WeatherDesktopX = Math.Round(WeatherPosXSlider.Value / 100.0, 3);
        WeatherPosXValue.Text = $"{WeatherPosXSlider.Value:0}%";
        _host.SaveNow();
        _host.RefreshWeatherWindow();
    }

    private void WeatherPosYSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;

        _settings.WeatherDesktopY = Math.Round(WeatherPosYSlider.Value / 100.0, 3);
        WeatherPosYValue.Text = $"{WeatherPosYSlider.Value:0}%";
        _host.SaveNow();
        _host.RefreshWeatherWindow();
    }

    private void WeatherOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;

        _settings.WeatherDesktopOpacity = Math.Round(WeatherOpacitySlider.Value / 100.0, 3);
        WeatherOpacityValue.Text = $"{WeatherOpacitySlider.Value:0}%";
        _host.SaveNow();
        _host.RefreshWeatherWindow();
    }

    public void RefreshTaskbarWeatherPosition()
    {
        bool wasLoading = _loading;
        _loading = true;
        try
        {
            WeatherTaskbarOffsetSlider.Value = _settings.WeatherTaskbarOffsetX;
            WeatherTaskbarOffsetValue.Text = $"{_settings.WeatherTaskbarOffsetX:0}";
        }
        finally { _loading = wasLoading; }
    }

    private void WeatherTaskbarOffsetSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.WeatherTaskbarOffsetX = Math.Round(e.NewValue);
        WeatherTaskbarOffsetValue.Text = $"{_settings.WeatherTaskbarOffsetX:0}";
        _host.RefreshWeatherWindow();
        _host.SaveNow();
    }

    private void WeatherTaskbarScaleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.WeatherTaskbarScale = Math.Round(e.NewValue / 100, 2);
        WeatherTaskbarScaleValue.Text = $"{e.NewValue:0}%";
        _host.RefreshWeatherWindow();
        _host.SaveNow();
    }

    private void WeatherScaleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;

        _settings.WeatherDesktopScale = Math.Round(WeatherScaleSlider.Value / 100.0, 2);
        WeatherScaleValue.Text = $"{WeatherScaleSlider.Value:0}%";
        _host.SaveNow();
        _host.RefreshWeatherWindow();
    }

    private void SetWeatherSkinUi()
    {
        WeatherSkinDark.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Dark;
        WeatherSkinLight.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Light;
        WeatherSkinNeon.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Neon;
        WeatherSkinWarm.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Warm;
        WeatherSkinMinimal.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Minimal;
        WeatherSkinAurora.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Aurora;
        WeatherSkinSakura.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Sakura;
        WeatherSkinOcean.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Ocean;
        WeatherSkinCyber.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Cyber;
        WeatherSkinStarry.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Starry;
        WeatherSkinMint.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Mint;
        WeatherSkinPeach.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Peach;
        WeatherSkinRoseGold.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.RoseGold;
        WeatherSkinIceBlue.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.IceBlue;
        WeatherSkinGrape.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Grape;
        WeatherSkinSand.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Sand;
        WeatherSkinSlate.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Slate;
        WeatherSkinCrimson.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.Crimson;
        WeatherSkinMistWhite.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.MistWhite;
        WeatherSkinCharcoalGlass.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.CharcoalGlass;
        WeatherSkinMoonlightBlue.IsChecked = _settings.WeatherDesktopSkin == WeatherSkin.MoonlightBlue;
    }

    private void WeatherSkin_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _settings.WeatherDesktopSkin = sender switch
        {
            _ when sender == WeatherSkinLight => WeatherSkin.Light,
            _ when sender == WeatherSkinNeon => WeatherSkin.Neon,
            _ when sender == WeatherSkinWarm => WeatherSkin.Warm,
            _ when sender == WeatherSkinMinimal => WeatherSkin.Minimal,
            _ when sender == WeatherSkinAurora => WeatherSkin.Aurora,
            _ when sender == WeatherSkinSakura => WeatherSkin.Sakura,
            _ when sender == WeatherSkinOcean => WeatherSkin.Ocean,
            _ when sender == WeatherSkinCyber => WeatherSkin.Cyber,
            _ when sender == WeatherSkinStarry => WeatherSkin.Starry,
            _ when sender == WeatherSkinMint => WeatherSkin.Mint,
            _ when sender == WeatherSkinPeach => WeatherSkin.Peach,
            _ when sender == WeatherSkinRoseGold => WeatherSkin.RoseGold,
            _ when sender == WeatherSkinIceBlue => WeatherSkin.IceBlue,
            _ when sender == WeatherSkinGrape => WeatherSkin.Grape,
            _ when sender == WeatherSkinSand => WeatherSkin.Sand,
            _ when sender == WeatherSkinSlate => WeatherSkin.Slate,
            _ when sender == WeatherSkinCrimson => WeatherSkin.Crimson,
            _ when sender == WeatherSkinMistWhite => WeatherSkin.MistWhite,
            _ when sender == WeatherSkinCharcoalGlass => WeatherSkin.CharcoalGlass,
            _ when sender == WeatherSkinMoonlightBlue => WeatherSkin.MoonlightBlue,
            _ => WeatherSkin.Dark,
        };

        _host.SaveNow();
        _host.RefreshWeatherWindow();
    }

    private void SetSystemMonitorSkinUi()
    {
        MonitorSkinDark.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Dark;
        MonitorSkinLight.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Light;
        MonitorSkinNeon.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Neon;
        MonitorSkinSakura.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Sakura;
        MonitorSkinOcean.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Ocean;
        MonitorSkinForest.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Forest;
        MonitorSkinSunset.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Sunset;
        MonitorSkinCyber.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Cyber;
        MonitorSkinGlass.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Glass;
        MonitorSkinTransparent.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Transparent;
        MonitorSkinMint.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Mint;
        MonitorSkinPeach.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Peach;
        MonitorSkinRoseGold.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.RoseGold;
        MonitorSkinIceBlue.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.IceBlue;
        MonitorSkinGrape.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Grape;
        MonitorSkinSand.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Sand;
        MonitorSkinSlate.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Slate;
        MonitorSkinCrimson.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.Crimson;
        MonitorSkinMistWhite.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.MistWhite;
        MonitorSkinCharcoalGlass.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.CharcoalGlass;
        MonitorSkinMoonlightBlue.IsChecked = _settings.SystemMonitorSkin == SystemMonitorSkin.MoonlightBlue;
    }

    private void SystemMonitorSkin_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _settings.SystemMonitorSkin = sender switch
        {
            _ when sender == MonitorSkinLight => SystemMonitorSkin.Light,
            _ when sender == MonitorSkinNeon => SystemMonitorSkin.Neon,
            _ when sender == MonitorSkinSakura => SystemMonitorSkin.Sakura,
            _ when sender == MonitorSkinOcean => SystemMonitorSkin.Ocean,
            _ when sender == MonitorSkinForest => SystemMonitorSkin.Forest,
            _ when sender == MonitorSkinSunset => SystemMonitorSkin.Sunset,
            _ when sender == MonitorSkinCyber => SystemMonitorSkin.Cyber,
            _ when sender == MonitorSkinGlass => SystemMonitorSkin.Glass,
            _ when sender == MonitorSkinTransparent => SystemMonitorSkin.Transparent,
            _ when sender == MonitorSkinMint => SystemMonitorSkin.Mint,
            _ when sender == MonitorSkinPeach => SystemMonitorSkin.Peach,
            _ when sender == MonitorSkinRoseGold => SystemMonitorSkin.RoseGold,
            _ when sender == MonitorSkinIceBlue => SystemMonitorSkin.IceBlue,
            _ when sender == MonitorSkinGrape => SystemMonitorSkin.Grape,
            _ when sender == MonitorSkinSand => SystemMonitorSkin.Sand,
            _ when sender == MonitorSkinSlate => SystemMonitorSkin.Slate,
            _ when sender == MonitorSkinCrimson => SystemMonitorSkin.Crimson,
            _ when sender == MonitorSkinMistWhite => SystemMonitorSkin.MistWhite,
            _ when sender == MonitorSkinCharcoalGlass => SystemMonitorSkin.CharcoalGlass,
            _ when sender == MonitorSkinMoonlightBlue => SystemMonitorSkin.MoonlightBlue,
            _ => SystemMonitorSkin.Dark,
        };

        _host.SaveNow();
        _host.RefreshSystemMonitor();
    }

    private void WeatherKeyBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _settings.WeatherApiKey = WeatherKeyBox.Password.Trim();
        _host.SaveNow();

        if (_settings.WeatherEnabled) _ = RefreshWeatherAsync();
    }

    private void InitializeWeatherRegions()
    {
        _regionUpdating = true;
        WeatherProvinceCombo.Items.Clear();
        foreach (RegionNode province in ChinaRegions.Provinces)
        {
            WeatherProvinceCombo.Items.Add(province);
        }

        _regionUpdating = false;
        SelectWeatherRegionFromSettings();
        SyncWeatherRegion();
    }

    private void SelectWeatherRegionFromSettings()
    {
        _regionUpdating = true;

        RegionNode? province = ChinaRegions.FindProvince(_settings.WeatherProvince);
        if (province == null && _settings.WeatherCity.Length > 0)
        {
            province = ChinaRegions.Provinces.FirstOrDefault(p =>
                p.Children.Any(c => CityMatches(CityDisplayName(p, c), _settings.WeatherCity) ||
                                    CityMatches(c.Name, _settings.WeatherCity)));
        }

        province ??= ChinaRegions.Provinces.FirstOrDefault();
        WeatherProvinceCombo.SelectedItem = province;
        PopulateCities(province, _settings.WeatherCity, _settings.WeatherDistrict);

        _regionUpdating = false;
    }

    private static string CityDisplayName(RegionNode province, RegionNode city) =>
        city.Name == "市辖区" ? province.Name : city.Name;

    private static bool CityMatches(string a, string? b) =>
        b != null && (a == b || a.TrimEnd('市') == b.TrimEnd('市'));

    private void PopulateCities(RegionNode? province, string? cityName, string? districtName)
    {
        WeatherCityCombo.Items.Clear();
        WeatherDistrictCombo.Items.Clear();
        if (province == null) return;

        RegionChoice? selected = null;
        foreach (RegionNode city in province.Children)
        {
            var choice = new RegionChoice(CityDisplayName(province, city), city);
            WeatherCityCombo.Items.Add(choice);

            if (selected == null && (city.Name == cityName || CityMatches(choice.Display, cityName)))
            {
                selected = choice;
            }
        }

        if (selected == null && WeatherCityCombo.Items.Count > 0)
        {
            selected = (RegionChoice)WeatherCityCombo.Items[0];
        }

        if (selected != null) WeatherCityCombo.SelectedItem = selected;
        else WeatherCityCombo.SelectedIndex = -1;

        PopulateDistricts(selected?.Node, districtName);
    }

    private void PopulateDistricts(RegionNode? city, string? districtName)
    {
        WeatherDistrictCombo.Items.Clear();
        if (city == null) return;

        RegionNode? selected = null;
        foreach (RegionNode district in city.Children)
        {
            WeatherDistrictCombo.Items.Add(district);

            if (selected == null && district.Name == districtName)
            {
                selected = district;
            }
        }

        if (selected == null && WeatherDistrictCombo.Items.Count > 0)
        {
            selected = (RegionNode)WeatherDistrictCombo.Items[0];
        }

        if (selected != null) WeatherDistrictCombo.SelectedItem = selected;
        else WeatherDistrictCombo.SelectedIndex = -1;
    }

    private void WeatherProvince_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_regionUpdating) return;
        if (WeatherProvinceCombo.SelectedItem is not RegionNode province) return;

        _regionUpdating = true;
        PopulateCities(province, _settings.WeatherCity, null);
        _regionUpdating = false;
        OnWeatherRegionChanged();
    }

    private void WeatherCity_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_regionUpdating) return;
        if (WeatherCityCombo.SelectedItem is not RegionChoice choice) return;

        _regionUpdating = true;
        PopulateDistricts(choice.Node, null);
        _regionUpdating = false;
        OnWeatherRegionChanged();
    }

    private void WeatherDistrict_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_regionUpdating) return;
        OnWeatherRegionChanged();
    }

    private void OnWeatherRegionChanged()
    {
        SyncWeatherRegion();
        _host.SaveNow();

        if (_settings.WeatherEnabled) _ = RefreshWeatherAsync();
    }

    private void SyncWeatherRegion()
    {
        if (WeatherProvinceCombo.SelectedItem is not RegionNode province) return;
        if (WeatherCityCombo.SelectedItem is not RegionChoice city) return;

        _settings.WeatherProvince = province.Name;
        _settings.WeatherCity = city.Node.Name;
        _settings.WeatherDistrict = WeatherDistrictCombo.SelectedItem is RegionNode district
            ? district.Name
            : string.Empty;
    }

    private void RefreshWeather_Click(object sender, RoutedEventArgs e)
    {
        _settings.WeatherApiKey = WeatherKeyBox.Password.Trim();
        SyncWeatherRegion();
        _host.SaveNow();

        if (!_settings.WeatherEnabled)
        {
            WeatherText.Text = "请先打开天气预报开关。";
            return;
        }

        _ = RefreshWeatherAsync();
    }

    private async Task RefreshWeatherAsync()
    {
        if (!_settings.WeatherEnabled)
        {
            WeatherText.Text = "未启用";
            return;
        }

        string key = WeatherKeyBox.Password.Trim();
        SyncWeatherRegion();

        string province = _settings.WeatherProvince;
        string city = _settings.WeatherCity;
        string district = _settings.WeatherDistrict;
        _settings.WeatherApiKey = key;

        if (key.Length == 0)
        {
            WeatherText.Text = "请填写和风天气 API Key。";
            return;
        }

        if (province.Length == 0 || city.Length == 0)
        {
            WeatherText.Text = "请选择省份和城市。";
            return;
        }

        if (district.Length == 0)
        {
            WeatherText.Text = "请选择区县。";
            return;
        }

        _weatherCts?.Cancel();
        var cts = new CancellationTokenSource();
        _weatherCts = cts;

        WeatherText.Text = "正在获取天气…";

        try
        {
            WeatherReport report = await WeatherService.FetchAsync(key, province, city, district, cts.Token);
            if (cts.IsCancellationRequested) return;
            WeatherText.Text = FormatWeather(report);
            _host.UpdateWeatherReport(report);
        }
        catch (OperationCanceledException)
        {
            // 窗口关闭或发起了新请求
        }
        catch (WeatherException ex)
        {
            if (!cts.IsCancellationRequested)
            {
                WeatherText.Text = "天气获取失败:" + ex.Message;
            }
        }
        catch (Exception)
        {
            if (!cts.IsCancellationRequested)
            {
                WeatherText.Text = "天气获取失败,请稍后重试。";
            }
        }
        finally
        {
            if (ReferenceEquals(_weatherCts, cts))
            {
                _weatherCts = null;
            }

            cts.Dispose();
        }
    }

    private static string FormatWeather(WeatherReport report)
    {
        WeatherNow now = report.Now;
        var sb = new StringBuilder();
        sb.AppendLine($"{now.City} · {now.Text} {now.Temp}°C(体感 {now.FeelsLike}°C)");
        sb.AppendLine($"{now.WindDir} {now.WindScale} 级 · 湿度 {now.Humidity}%");

        if (report.Days.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("未来三天:");
            foreach (WeatherDay day in report.Days)
            {
                sb.AppendLine($"{day.Date}  {day.TextDay}  {day.TempMin}~{day.TempMax}°C");
            }
        }

        return sb.ToString().TrimEnd();
    }

    private void LoadTrayIconUi()
    {
        IconSnowflake.IsChecked = _settings.TrayIcon == TrayIconKind.Snowflake;
        IconSparkle.IsChecked = _settings.TrayIcon == TrayIconKind.Sparkle;
        IconFirefly.IsChecked = _settings.TrayIcon == TrayIconKind.Firefly;
        IconLeaf.IsChecked = _settings.TrayIcon == TrayIconKind.Leaf;
        IconBubble.IsChecked = _settings.TrayIcon == TrayIconKind.Bubble;
        IconPlanet.IsChecked = _settings.TrayIcon == TrayIconKind.Planet;
        IconMoon.IsChecked = _settings.TrayIcon == TrayIconKind.Moon;
        IconCloud.IsChecked = _settings.TrayIcon == TrayIconKind.Cloud;
        IconHeart.IsChecked = _settings.TrayIcon == TrayIconKind.Heart;
        IconDiamond.IsChecked = _settings.TrayIcon == TrayIconKind.Diamond;
        IconFlame.IsChecked = _settings.TrayIcon == TrayIconKind.Flame;
        IconBolt.IsChecked = _settings.TrayIcon == TrayIconKind.Bolt;
        ApplyWindowIcon();
    }

    private void ApplyWindowIcon()
    {
        string path = _settings.TrayIcon switch
        {
            TrayIconKind.Sparkle => "pack://application:,,,/icons/sparkle.ico",
            TrayIconKind.Firefly => "pack://application:,,,/icons/firefly.ico",
            TrayIconKind.Leaf => "pack://application:,,,/icons/leaf.ico",
            TrayIconKind.Bubble => "pack://application:,,,/icons/bubble.ico",
            TrayIconKind.Planet => "pack://application:,,,/icons/planet.ico",
            TrayIconKind.Moon => "pack://application:,,,/icons/moon.ico",
            TrayIconKind.Cloud => "pack://application:,,,/icons/cloud.ico",
            TrayIconKind.Heart => "pack://application:,,,/icons/heart.ico",
            TrayIconKind.Diamond => "pack://application:,,,/icons/diamond.ico",
            TrayIconKind.Flame => "pack://application:,,,/icons/flame.ico",
            TrayIconKind.Bolt => "pack://application:,,,/icons/bolt.ico",
            _ => "pack://application:,,,/app.ico",
        };

        try
        {
            Icon = BitmapFrame.Create(new Uri(path));
        }
        catch
        {
            // 忽略,保留默认窗口图标
        }
    }

    private void TrayIcon_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        TrayIconKind kind;
        if (sender == IconSnowflake) kind = TrayIconKind.Snowflake;
        else if (sender == IconSparkle) kind = TrayIconKind.Sparkle;
        else if (sender == IconFirefly) kind = TrayIconKind.Firefly;
        else if (sender == IconLeaf) kind = TrayIconKind.Leaf;
        else if (sender == IconBubble) kind = TrayIconKind.Bubble;
        else if (sender == IconPlanet) kind = TrayIconKind.Planet;
        else if (sender == IconMoon) kind = TrayIconKind.Moon;
        else if (sender == IconCloud) kind = TrayIconKind.Cloud;
        else if (sender == IconHeart) kind = TrayIconKind.Heart;
        else if (sender == IconDiamond) kind = TrayIconKind.Diamond;
        else if (sender == IconFlame) kind = TrayIconKind.Flame;
        else if (sender == IconBolt) kind = TrayIconKind.Bolt;
        else return;

        _settings.TrayIcon = kind;
        ApplyWindowIcon();
        _host.ApplySettings();
    }

    private void UiTheme_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        _settings.UiTheme = sender switch
        {
            _ when sender == UiLight => UiTheme.Light,
            _ when sender == UiGreen => UiTheme.Green,
            _ when sender == UiSunset => UiTheme.Sunset,
            _ when sender == UiOcean => UiTheme.Ocean,
            _ when sender == UiLavender => UiTheme.Lavender,
            _ when sender == UiMidnight => UiTheme.Midnight,
            _ when sender == UiSakura => UiTheme.Sakura,
            _ when sender == UiForest => UiTheme.Forest,
            _ when sender == UiCoffee => UiTheme.Coffee,
            _ when sender == UiCyber => UiTheme.Cyber,
            _ when sender == UiAurora => UiTheme.Aurora,
            _ when sender == UiMint => UiTheme.Mint,
            _ when sender == UiPeach => UiTheme.Peach,
            _ when sender == UiRoseGold => UiTheme.RoseGold,
            _ when sender == UiIceBlue => UiTheme.IceBlue,
            _ when sender == UiGrape => UiTheme.Grape,
            _ when sender == UiSand => UiTheme.Sand,
            _ when sender == UiSlate => UiTheme.Slate,
            _ when sender == UiCrimson => UiTheme.Crimson,
            _ => UiTheme.Dark,
        };

        ApplyUiTheme();
        // 主题块与轮换块使用动态资源自动换色,不必重建;
        // 只刷新使用静态画刷的显示器行。
        BuildMonitorRows();
        _host.ApplySettings();
    }

    private void ThemeTab_Checked(object sender, RoutedEventArgs e)
    {
        if (ThemeGalleryTab == null) return;

        ThemeGalleryTab.Visibility = sender == SubThemeGallery ? Visibility.Visible : Visibility.Collapsed;
        ThemeSceneTab.Visibility = sender == SubThemeScene ? Visibility.Visible : Visibility.Collapsed;
        ThemeWallpaperTab.Visibility = sender == SubThemeWallpaper ? Visibility.Visible : Visibility.Collapsed;
        ThemeContentScroll.VerticalScrollBarVisibility = sender == SubThemeGallery
            ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        ThemeContentScroll?.ScrollToTop();
    }

    private void InteractionTab_Checked(object sender, RoutedEventArgs e)
    {
        if (InteractionTrail == null) return;

        InteractionTrail.Visibility = sender == SubTrail ? Visibility.Visible : Visibility.Collapsed;
        InteractionCursor.Visibility = sender == SubCursor ? Visibility.Visible : Visibility.Collapsed;
        InteractionClick.Visibility = sender == SubClick ? Visibility.Visible : Visibility.Collapsed;
        InteractionGesture.Visibility = sender == SubGesture ? Visibility.Visible : Visibility.Collapsed;
        InteractionMusic.Visibility = sender == SubMusic ? Visibility.Visible : Visibility.Collapsed;
        InteractionPet.Visibility = sender == SubPet ? Visibility.Visible : Visibility.Collapsed;
        InteractionText.Visibility = sender == SubText ? Visibility.Visible : Visibility.Collapsed;
        InteractionTyping.Visibility = sender == SubTyping ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (sender is not FrameworkElement element || element.Tag is not string tag) return;

        switch (tag)
        {
            case "Theme":
                ShowPage(PageTheme);
                break;
            case "Particles":
                ShowPage(PageParticles);
                break;
            case "Interaction":
                ShowPage(PageInteraction);
                break;
            case "Automation":
                ShowPage(PageAutomation);
                break;
            case "Schedule":
                ShowPage(PageSchedule);
                break;
            case "Widgets":
                ShowPage(PageWidgets);
                break;
            case "Weather":
                ShowPage(PageWeather);
                break;
            case "Display":
                ShowPage(PageDisplay);
                break;
            case "System":
                ShowPage(PageSystem);
                break;
        }
    }

    private void ShowPage(FrameworkElement page)
    {
        PageTheme.Visibility = page == PageTheme ? Visibility.Visible : Visibility.Collapsed;
        SetSectionPageVisibility(PageParticles, page == PageParticles);
        PageInteraction.Visibility = page == PageInteraction ? Visibility.Visible : Visibility.Collapsed;
        SetSectionPageVisibility(PageAutomation, page == PageAutomation);
        SetSectionPageVisibility(PageSchedule, page == PageSchedule);
        SetSectionPageVisibility(PageWidgets, page == PageWidgets);
        SetSectionPageVisibility(PageWeather, page == PageWeather);
        SetSectionPageVisibility(PageDisplay, page == PageDisplay);
        SetSectionPageVisibility(PageSystem, page == PageSystem);
    }

    private void BuildRotationChips() => BuildGroupedRotationChips();

    private void RotationChip_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (sender is not CheckBox chip || chip.Tag is not ThemeKind kind) return;

        if (chip.IsChecked == true)
        {
            if (!_settings.RotationThemes.Contains(kind))
            {
                _settings.RotationThemes.Add(kind);
            }
        }
        else
        {
            _settings.RotationThemes.Remove(kind);
        }

        _host.ApplySettings();
    }

    private void RotationToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.ThemeRotationEnabled = RotationToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void RotationInterval_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        if (RotLaunch.IsChecked == true)
        {
            _settings.RotationInterval = RotationInterval.Launch;
        }
        else if (RotDaily.IsChecked == true)
        {
            _settings.RotationInterval = RotationInterval.Daily;
        }
        else
        {
            _settings.RotationInterval = RotationInterval.Hourly;
        }

        _host.ApplySettings();
    }

    private void BuildMonitorRows()
    {
        DisplayMemoryToggle.IsChecked = _settings.RememberDisplayLayouts;
        MonitorPanel.Children.Clear();

        var switchStyle = (Style)FindResource("Switch");
        var sliderStyle = (Style)FindResource("SlimSlider");
        var buttonStyle = (Style)FindResource("GhostButton");
        var subText = (Brush)FindResource("SubTextBrush");
        var textBrush = (Brush)FindResource("TextBrush");

        foreach (MonitorInfo monitor in MonitorLayout.GetMonitors())
        {
            MonitorConfig config = _settings.Monitors
                .FirstOrDefault(m => m.DeviceName == monitor.DeviceName)
                ?? new MonitorConfig { DeviceName = monitor.DeviceName };

            if (!_settings.Monitors.Contains(config))
            {
                _settings.Monitors.Add(config);
            }

            var row = new Border
            {
                Background = (Brush)FindResource("RowBrush"),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10),
                Margin = new Thickness(0, 0, 0, 8),
            };

            var stack = new StackPanel();

            var header = new Grid();
            header.Children.Add(new TextBlock
            {
                Text = $"{monitor.DisplayName}   {monitor.DeviceName}",
                Foreground = textBrush,
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center,
            });

            var toggle = new CheckBox
            {
                Style = switchStyle,
                IsChecked = config.Enabled,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
            };
            toggle.Checked += (_, _) =>
            {
                if (_loading) return;
                config.Enabled = true;
                _host.ApplySettings();
            };
            toggle.Unchecked += (_, _) =>
            {
                if (_loading) return;
                config.Enabled = false;
                _host.ApplySettings();
            };
            header.Children.Add(toggle);
            stack.Children.Add(header);

            var controls = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 8, 0, 0),
            };

            var themeButton = new Button
            {
                Style = buttonStyle,
                Padding = new Thickness(10, 5, 10, 5),
                FontSize = 12,
                Content = MonitorThemeButtonLabel(config.Theme),
                ToolTip = "选择此显示器的主题",
            };
            themeButton.Click += (_, _) =>
            {
                if (_loading || !TryChooseMonitorTheme(monitor, config.Theme, out var selected) ||
                    selected == config.Theme) return;

                config.Theme = selected;
                themeButton.Content = MonitorThemeButtonLabel(selected);
                _host.ApplySettings();
                _host.SaveNow();
            };
            controls.Children.Add(themeButton);

            controls.Children.Add(new TextBlock
            {
                Text = "密度",
                Foreground = subText,
                FontSize = 12,
                Margin = new Thickness(12, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center,
            });

            var densitySlider = new Slider
            {
                Style = sliderStyle,
                Width = 90,
                Minimum = 0.2,
                Maximum = 2.0,
                Value = config.DensityScale,
                VerticalAlignment = VerticalAlignment.Center,
            };

            var densityLabel = new TextBlock
            {
                Text = $"×{config.DensityScale:0.0}",
                Foreground = subText,
                FontSize = 12,
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
            };

            densitySlider.ValueChanged += (_, args) =>
            {
                if (_loading) return;
                config.DensityScale = Math.Round(args.NewValue, 2);
                densityLabel.Text = $"×{config.DensityScale:0.0}";
                _host.ApplySettings();
            };

            controls.Children.Add(densitySlider);
            controls.Children.Add(densityLabel);
            stack.Children.Add(controls);
            row.Child = stack;
            MonitorPanel.Children.Add(row);
        }
    }

    private void BuildThemeChips()
    {
        ThemeGalleryView.SetFavorites(_settings.FavoriteThemes);
        ThemeGalleryView.SelectTheme(_settings.Theme);
        ThemeLibrarySummary.Text = $"{ThemeCatalog.Order.Length} 款主题 · {ThemeCategoryCatalog.Groups.Count} 个分类 · 互动与氛围";
    }

    private void LoadValues()
    {
        LoadCursorStyleUi();
        WeatherWidgetLayoutCombo.SelectedIndex = (int)_settings.WeatherWidgetLayout;
        MonitorHistoryLayoutCombo.SelectedIndex = (int)_settings.MonitorHistoryLayout;
        MasterToggle.IsChecked = _settings.Enabled;

        ModeLayer.IsChecked = _settings.Mode == DisplayMode.DesktopLayer;
        ModeOverlay.IsChecked = _settings.Mode == DisplayMode.Overlay;

        SizeSlider.Value = _settings.SizeScale;
        DensitySlider.Value = _settings.Density;
        SpeedSlider.Value = _settings.Speed;
        WindSlider.Value = _settings.WindAngle;
        OpacitySlider.Value = _settings.Opacity;

        TrailToggle.IsChecked = _settings.TrailEnabled;
        TrailSizeSlider.Value = _settings.TrailSize;
        TrailDensitySlider.Value = _settings.TrailDensity;
        TrailLifeSlider.Value = _settings.TrailLife;
        TrailOpacitySlider.Value = _settings.TrailOpacity;
        TrailSizeSlider.IsEnabled = _settings.TrailEnabled;
        TrailDensitySlider.IsEnabled = _settings.TrailEnabled;
        TrailLifeSlider.IsEnabled = _settings.TrailEnabled;
        TrailOpacitySlider.IsEnabled = _settings.TrailEnabled;

        ClickToggle.IsChecked = _settings.ClickEffects;
        ClickSizeSlider.Value = _settings.ClickBurstSize;
        ClickCountSlider.Value = _settings.ClickBurstCount;
        ClickSpeedSlider.Value = _settings.ClickBurstSpeed;
        ClickLifeSlider.Value = _settings.ClickBurstLife;

        NightToggle.IsChecked = _settings.NightPauseEnabled;
        NightStartBox.Text = _settings.NightStart;
        NightEndBox.Text = _settings.NightEnd;
        NightStartBox.IsEnabled = _settings.NightPauseEnabled;
        NightEndBox.IsEnabled = _settings.NightPauseEnabled;

        BatteryToggle.IsChecked = _settings.BatterySaver;
        LowSpecToggle.IsChecked = _settings.LowSpecMode;
        PauseOnLockToggle.IsChecked = _settings.PauseOnLock;

        CustomToggle.IsChecked = _settings.UseCustomParticles;
        SpriteSizeSlider.Value = _settings.SpriteSize;
        SpriteSizeValue.Text = $"{_settings.SpriteSize:0}";
        UpdateSpriteCount();

        MusicToggle.IsChecked = _settings.MusicReactive;
        MusicSensitivitySlider.Value = _settings.MusicSensitivity;
        MusicSensitivityValue.Text = $"{_settings.MusicSensitivity:0.0}×";
        MusicSizeSlider.Value = _settings.MusicBurstSize;
        MusicCountSlider.Value = _settings.MusicBurstCount;
        MusicLifeSlider.Value = _settings.MusicBurstLife;
        UpdateMusicStatus();

        PetToggle.IsChecked = _settings.PetEnabled;
        PetSizeSlider.Value = _settings.PetSize;
        PetSizeValue.Text = $"{_settings.PetSize:0}";
        PetSpeedSlider.Value = _settings.PetFollowSpeed;
        PetOpacitySlider.Value = _settings.PetOpacity;
        PetTrailSlider.Value = _settings.PetTrailAmount;

        RotationToggle.IsChecked = _settings.ThemeRotationEnabled;
        RotLaunch.IsChecked = _settings.RotationInterval == RotationInterval.Launch;
        RotHourly.IsChecked = _settings.RotationInterval == RotationInterval.Hourly;
        RotDaily.IsChecked = _settings.RotationInterval == RotationInterval.Daily;

        UiDark.IsChecked = _settings.UiTheme == UiTheme.Dark;
        UiLight.IsChecked = _settings.UiTheme == UiTheme.Light;
        UiGreen.IsChecked = _settings.UiTheme == UiTheme.Green;
        UiSunset.IsChecked = _settings.UiTheme == UiTheme.Sunset;
        UiOcean.IsChecked = _settings.UiTheme == UiTheme.Ocean;
        UiLavender.IsChecked = _settings.UiTheme == UiTheme.Lavender;
        UiMidnight.IsChecked = _settings.UiTheme == UiTheme.Midnight;
        UiSakura.IsChecked = _settings.UiTheme == UiTheme.Sakura;
        UiForest.IsChecked = _settings.UiTheme == UiTheme.Forest;
        UiCoffee.IsChecked = _settings.UiTheme == UiTheme.Coffee;
        UiCyber.IsChecked = _settings.UiTheme == UiTheme.Cyber;
        UiAurora.IsChecked = _settings.UiTheme == UiTheme.Aurora;
        UiMint.IsChecked = _settings.UiTheme == UiTheme.Mint;
        UiPeach.IsChecked = _settings.UiTheme == UiTheme.Peach;
        UiRoseGold.IsChecked = _settings.UiTheme == UiTheme.RoseGold;
        UiIceBlue.IsChecked = _settings.UiTheme == UiTheme.IceBlue;
        UiGrape.IsChecked = _settings.UiTheme == UiTheme.Grape;
        UiSand.IsChecked = _settings.UiTheme == UiTheme.Sand;
        UiSlate.IsChecked = _settings.UiTheme == UiTheme.Slate;
        UiCrimson.IsChecked = _settings.UiTheme == UiTheme.Crimson;
        LoadTrayIconUi();
        LoadAmbienceUi();

        bool autoStart = AutostartService.IsEnabled();
        AutoStartToggle.IsChecked = autoStart;
        AutoStartHint.Text = autoStart
            ? "已随 Windows 启动(移动程序位置后需重新勾选)"
            : "勾选后随 Windows 启动";

        PauseFsToggle.IsChecked = _settings.PauseOnFullscreen;
        SystemMonitorToggle.IsChecked = _settings.SystemMonitorEnabled;
        SystemMonitorHistoryToggle.IsChecked = _settings.SystemMonitorHistoryEnabled;
        SystemMonitorOffsetSlider.Value = Math.Round(_settings.SystemMonitorOffsetX);
        SystemMonitorOffsetValue.Text = $"{_settings.SystemMonitorOffsetX:0}";
        SystemMonitorScaleSlider.Value = Math.Round(_settings.SystemMonitorScale * 100);

        WeatherToggle.IsChecked = _settings.WeatherEnabled;
        WeatherThemeToggle.IsChecked = _settings.WeatherThemeEnabled;
        WeatherKeyBox.Password = _settings.WeatherApiKey;
        SelectWeatherRegionFromSettings();
        WeatherText.Text = _settings.WeatherEnabled ? "正在获取天气…" : "未启用";
        WeatherDesktopToggle.IsChecked = _settings.WeatherOnDesktop;
        WeatherPlacementCombo.SelectedIndex = _settings.WeatherOnTaskbar ? 1 : 0;
        UpdateWeatherPlacementControls();
        WeatherForecastHoverToggle.IsChecked = _settings.WeatherForecastOnHover;
        WeatherPosXSlider.Value = Math.Round(_settings.WeatherDesktopX * 100);
        WeatherPosYSlider.Value = Math.Round(_settings.WeatherDesktopY * 100);
        WeatherOpacitySlider.Value = Math.Round(_settings.WeatherDesktopOpacity * 100);
        WeatherScaleSlider.Value = Math.Round(_settings.WeatherDesktopScale * 100);
        WeatherTaskbarOffsetSlider.Value = Math.Round(_settings.WeatherTaskbarOffsetX);
        WeatherTaskbarScaleSlider.Value = Math.Round(_settings.WeatherTaskbarScale * 100);
        SetWeatherSkinUi();
        SetSystemMonitorSkinUi();
        SetScenePresetUi();
        LoadAdaptiveAndAmbientUi();
        LoadTimeThemeUi();
        LoadFocusUi();
        LoadCountdownUi();
        LoadCatPetUi();
        LoadShutdownUi();
        LoadReminderUi();

        Fps30.IsChecked = _settings.Fps == 30;
        Fps60.IsChecked = _settings.Fps == 60;
        Fps120.IsChecked = _settings.Fps == 120;
        Fps240.IsChecked = _settings.Fps == 240;

        UpdateLabels();
    }

    private string BuildFpsText()
    {
        double actual = _host.ActualFps;
        int target = _settings.Fps;
        int effective = _host.EffectiveFps;

        string text = $"FPS {actual:0.0} / 目标 {target}";
        if (effective >= target)
        {
            return text;
        }

        string reason = _settings.LowSpecMode ? "低耗能模式" : _host.BatterySaverActive ? "电池省电" : "降帧";
        return text + $" · 当前 {effective}({reason})";
    }

    private void UpdateLabels()
    {
        SizeValue.Text = $"{_settings.SizeScale:0.0}×";
        DensityValue.Text = _settings.Density.ToString();
        SpeedValue.Text = $"{_settings.Speed:0.0}×";
        WindValue.Text = $"{_settings.WindAngle:0}°";
        OpacityValue.Text = $"{_settings.Opacity * 100:0}%";
        TrailSizeValue.Text = $"{_settings.TrailSize:0.0}×";
        TrailDensityValue.Text = $"{_settings.TrailDensity:0.0}×";
        TrailLifeValue.Text = $"{_settings.TrailLife:0.0}×";
        TrailOpacityValue.Text = $"{_settings.TrailOpacity * 100:0}%";
        ClickSizeValue.Text = $"{_settings.ClickBurstSize:0.0}×";
        ClickCountValue.Text = $"{_settings.ClickBurstCount:0.0}×";
        ClickSpeedValue.Text = $"{_settings.ClickBurstSpeed:0.0}×";
        ClickLifeValue.Text = $"{_settings.ClickBurstLife:0.0}×";
        MusicSizeValue.Text = $"{_settings.MusicBurstSize:0.0}×";
        MusicCountValue.Text = $"{_settings.MusicBurstCount:0.0}×";
        MusicSensitivityValue.Text = $"{_settings.MusicSensitivity:0.0}×";
        MusicLifeValue.Text = $"{_settings.MusicBurstLife:0.0}×";
        PetSizeValue.Text = $"{_settings.PetSize:0}";
        PetSpeedValue.Text = $"{_settings.PetFollowSpeed:0.0}×";
        PetOpacityValue.Text = $"{_settings.PetOpacity * 100:0}%";
        PetTrailValue.Text = $"{_settings.PetTrailAmount:0.0}×";
        WeatherPosXValue.Text = $"{_settings.WeatherDesktopX * 100:0}%";
        WeatherPosYValue.Text = $"{_settings.WeatherDesktopY * 100:0}%";
        WeatherOpacityValue.Text = $"{_settings.WeatherDesktopOpacity * 100:0}%";
        WeatherScaleValue.Text = $"{_settings.WeatherDesktopScale * 100:0}%";
        WeatherTaskbarOffsetValue.Text = $"{_settings.WeatherTaskbarOffsetX:0}";
        WeatherTaskbarScaleValue.Text = $"{_settings.WeatherTaskbarScale * 100:0}%";
        SystemMonitorOffsetValue.Text = $"{_settings.SystemMonitorOffsetX:0}";
        SystemMonitorScaleValue.Text = $"{_settings.SystemMonitorScale * 100:0}%";
    }

    public void RefreshFromSettings()
    {
        RefreshDesktopToolsUi();
        _loading = true;
        LoadCursorStyleUi();
        WeatherWidgetLayoutCombo.SelectedIndex = (int)_settings.WeatherWidgetLayout;
        MonitorHistoryLayoutCombo.SelectedIndex = (int)_settings.MonitorHistoryLayout;

        MasterToggle.IsChecked = _settings.Enabled;
        ModeLayer.IsChecked = _settings.Mode == DisplayMode.DesktopLayer;
        ModeOverlay.IsChecked = _settings.Mode == DisplayMode.Overlay;

        SizeSlider.Value = _settings.SizeScale;
        DensitySlider.Value = _settings.Density;
        SpeedSlider.Value = _settings.Speed;
        WindSlider.Value = _settings.WindAngle;
        OpacitySlider.Value = _settings.Opacity;

        TrailToggle.IsChecked = _settings.TrailEnabled;
        TrailSizeSlider.Value = _settings.TrailSize;
        TrailDensitySlider.Value = _settings.TrailDensity;
        TrailLifeSlider.Value = _settings.TrailLife;
        TrailOpacitySlider.Value = _settings.TrailOpacity;
        TrailSizeSlider.IsEnabled = _settings.TrailEnabled;
        TrailDensitySlider.IsEnabled = _settings.TrailEnabled;
        TrailLifeSlider.IsEnabled = _settings.TrailEnabled;
        TrailOpacitySlider.IsEnabled = _settings.TrailEnabled;

        ClickToggle.IsChecked = _settings.ClickEffects;
        ClickSizeSlider.Value = _settings.ClickBurstSize;
        ClickCountSlider.Value = _settings.ClickBurstCount;
        ClickSpeedSlider.Value = _settings.ClickBurstSpeed;
        ClickLifeSlider.Value = _settings.ClickBurstLife;

        NightToggle.IsChecked = _settings.NightPauseEnabled;
        NightStartBox.Text = _settings.NightStart;
        NightEndBox.Text = _settings.NightEnd;
        NightStartBox.IsEnabled = _settings.NightPauseEnabled;
        NightEndBox.IsEnabled = _settings.NightPauseEnabled;
        BatteryToggle.IsChecked = _settings.BatterySaver;
        LowSpecToggle.IsChecked = _settings.LowSpecMode;
        PauseOnLockToggle.IsChecked = _settings.PauseOnLock;

        CustomToggle.IsChecked = _settings.UseCustomParticles;
        SpriteSizeSlider.Value = _settings.SpriteSize;
        SpriteSizeValue.Text = $"{_settings.SpriteSize:0}";
        UpdateSpriteCount();

        MusicToggle.IsChecked = _settings.MusicReactive;
        MusicSensitivitySlider.Value = _settings.MusicSensitivity;
        MusicSensitivityValue.Text = $"{_settings.MusicSensitivity:0.0}×";
        MusicSizeSlider.Value = _settings.MusicBurstSize;
        MusicCountSlider.Value = _settings.MusicBurstCount;
        MusicLifeSlider.Value = _settings.MusicBurstLife;
        UpdateMusicStatus();

        PetToggle.IsChecked = _settings.PetEnabled;
        PetSizeSlider.Value = _settings.PetSize;
        PetSizeValue.Text = $"{_settings.PetSize:0}";
        PetSpeedSlider.Value = _settings.PetFollowSpeed;
        PetOpacitySlider.Value = _settings.PetOpacity;
        PetTrailSlider.Value = _settings.PetTrailAmount;

        RotationToggle.IsChecked = _settings.ThemeRotationEnabled;
        RotLaunch.IsChecked = _settings.RotationInterval == RotationInterval.Launch;
        RotHourly.IsChecked = _settings.RotationInterval == RotationInterval.Hourly;
        RotDaily.IsChecked = _settings.RotationInterval == RotationInterval.Daily;

        UiDark.IsChecked = _settings.UiTheme == UiTheme.Dark;
        UiLight.IsChecked = _settings.UiTheme == UiTheme.Light;
        UiGreen.IsChecked = _settings.UiTheme == UiTheme.Green;
        UiSunset.IsChecked = _settings.UiTheme == UiTheme.Sunset;
        UiOcean.IsChecked = _settings.UiTheme == UiTheme.Ocean;
        UiLavender.IsChecked = _settings.UiTheme == UiTheme.Lavender;
        UiMidnight.IsChecked = _settings.UiTheme == UiTheme.Midnight;
        UiSakura.IsChecked = _settings.UiTheme == UiTheme.Sakura;
        UiForest.IsChecked = _settings.UiTheme == UiTheme.Forest;
        UiCoffee.IsChecked = _settings.UiTheme == UiTheme.Coffee;
        UiCyber.IsChecked = _settings.UiTheme == UiTheme.Cyber;
        UiAurora.IsChecked = _settings.UiTheme == UiTheme.Aurora;
        UiMint.IsChecked = _settings.UiTheme == UiTheme.Mint;
        UiPeach.IsChecked = _settings.UiTheme == UiTheme.Peach;
        UiRoseGold.IsChecked = _settings.UiTheme == UiTheme.RoseGold;
        UiIceBlue.IsChecked = _settings.UiTheme == UiTheme.IceBlue;
        UiGrape.IsChecked = _settings.UiTheme == UiTheme.Grape;
        UiSand.IsChecked = _settings.UiTheme == UiTheme.Sand;
        UiSlate.IsChecked = _settings.UiTheme == UiTheme.Slate;
        UiCrimson.IsChecked = _settings.UiTheme == UiTheme.Crimson;
        LoadTrayIconUi();
        LoadAmbienceUi();

        WeatherToggle.IsChecked = _settings.WeatherEnabled;
        WeatherThemeToggle.IsChecked = _settings.WeatherThemeEnabled;
        WeatherKeyBox.Password = _settings.WeatherApiKey;
        SelectWeatherRegionFromSettings();
        WeatherText.Text = _settings.WeatherEnabled ? "正在获取天气…" : "未启用";
        WeatherDesktopToggle.IsChecked = _settings.WeatherOnDesktop;
        WeatherPlacementCombo.SelectedIndex = _settings.WeatherOnTaskbar ? 1 : 0;
        UpdateWeatherPlacementControls();
        WeatherForecastHoverToggle.IsChecked = _settings.WeatherForecastOnHover;
        WeatherPosXSlider.Value = Math.Round(_settings.WeatherDesktopX * 100);
        WeatherPosYSlider.Value = Math.Round(_settings.WeatherDesktopY * 100);
        WeatherOpacitySlider.Value = Math.Round(_settings.WeatherDesktopOpacity * 100);
        WeatherScaleSlider.Value = Math.Round(_settings.WeatherDesktopScale * 100);
        WeatherTaskbarOffsetSlider.Value = Math.Round(_settings.WeatherTaskbarOffsetX);
        WeatherTaskbarScaleSlider.Value = Math.Round(_settings.WeatherTaskbarScale * 100);
        SystemMonitorHistoryToggle.IsChecked = _settings.SystemMonitorHistoryEnabled;
        SystemMonitorOffsetSlider.Value = Math.Round(_settings.SystemMonitorOffsetX);
        SystemMonitorScaleSlider.Value = Math.Round(_settings.SystemMonitorScale * 100);
        SetWeatherSkinUi();
        SetSystemMonitorSkinUi();
        SetScenePresetUi();
        LoadAdaptiveAndAmbientUi();
        LoadTimeThemeUi();
        LoadFocusUi();
        LoadCountdownUi();
        LoadCatPetUi();
        LoadShutdownUi();
        LoadReminderUi();

        ApplyUiTheme();
        BuildThemeChips();
        BuildRotationChips();
        BuildMonitorRows();

        _loading = false;
        UpdateLabels();
    }

    private void MasterToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.Enabled = MasterToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void Mode_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.Mode = ModeOverlay.IsChecked == true ? DisplayMode.Overlay : DisplayMode.DesktopLayer;
        _host.ApplySettings();
    }

    private void ThemeChip_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        if (sender is RadioButton chip && chip.Tag is ThemeKind kind)
        {
            _host.SwitchTheme(kind);
            RefreshParticleTrailValues();
        }
    }

    private void RefreshParticleTrailValues()
    {
        _loading = true;

        SizeSlider.Value = _settings.SizeScale;
        DensitySlider.Value = _settings.Density;
        SpeedSlider.Value = _settings.Speed;
        WindSlider.Value = _settings.WindAngle;
        OpacitySlider.Value = _settings.Opacity;
        TrailSizeSlider.Value = _settings.TrailSize;
        TrailDensitySlider.Value = _settings.TrailDensity;
        TrailLifeSlider.Value = _settings.TrailLife;
        TrailOpacitySlider.Value = _settings.TrailOpacity;

        ClickSizeSlider.Value = _settings.ClickBurstSize;
        ClickCountSlider.Value = _settings.ClickBurstCount;
        ClickSpeedSlider.Value = _settings.ClickBurstSpeed;
        ClickLifeSlider.Value = _settings.ClickBurstLife;
        MusicSensitivitySlider.Value = _settings.MusicSensitivity;
        MusicSizeSlider.Value = _settings.MusicBurstSize;
        MusicCountSlider.Value = _settings.MusicBurstCount;
        MusicLifeSlider.Value = _settings.MusicBurstLife;
        PetSizeSlider.Value = _settings.PetSize;
        PetSpeedSlider.Value = _settings.PetFollowSpeed;
        PetOpacitySlider.Value = _settings.PetOpacity;
        PetTrailSlider.Value = _settings.PetTrailAmount;

        LoadAmbienceUi();
        UpdateLabels();
        _loading = false;
    }

    private void SizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.SizeScale = Math.Round(SizeSlider.Value, 2);
        SizeValue.Text = $"{_settings.SizeScale:0.0}×";
        _host.ApplySettings();
    }

    private void DensitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.Density = (int)Math.Round(DensitySlider.Value);
        DensityValue.Text = _settings.Density.ToString();
        _host.ApplySettings();
    }

    private void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.Speed = Math.Round(SpeedSlider.Value, 2);
        SpeedValue.Text = $"{_settings.Speed:0.0}×";
        _host.ApplySettings();
    }

    private void WindSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.WindAngle = Math.Round(WindSlider.Value);
        WindValue.Text = $"{_settings.WindAngle:0}°";
        _host.ApplySettings();
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.Opacity = Math.Round(OpacitySlider.Value, 2);
        OpacityValue.Text = $"{_settings.Opacity * 100:0}%";
        _host.ApplySettings();
    }

    private void Fps_Checked(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.Fps = sender == Fps30 ? 30
            : sender == Fps120 ? 120
            : sender == Fps240 ? 240
            : 60;
        _host.ApplySettings();
    }

    private void TrailToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.TrailEnabled = TrailToggle.IsChecked == true;
        TrailSizeSlider.IsEnabled = _settings.TrailEnabled;
        TrailDensitySlider.IsEnabled = _settings.TrailEnabled;
        TrailLifeSlider.IsEnabled = _settings.TrailEnabled;
        TrailOpacitySlider.IsEnabled = _settings.TrailEnabled;
        _host.ApplySettings();
    }

    private void TrailSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.TrailSize = Math.Round(TrailSizeSlider.Value, 2);
        TrailSizeValue.Text = $"{_settings.TrailSize:0.0}×";
        _host.ApplySettings();
    }

    private void TrailDensitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.TrailDensity = Math.Round(TrailDensitySlider.Value, 2);
        TrailDensityValue.Text = $"{_settings.TrailDensity:0.0}×";
        _host.ApplySettings();
    }

    private void TrailLifeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.TrailLife = Math.Round(TrailLifeSlider.Value, 2);
        TrailLifeValue.Text = $"{_settings.TrailLife:0.0}×";
        _host.ApplySettings();
    }

    private void TrailOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.TrailOpacity = Math.Round(TrailOpacitySlider.Value, 2);
        TrailOpacityValue.Text = $"{_settings.TrailOpacity * 100:0}%";
        _host.ApplySettings();
    }

    private void ResetParticleParams_Click(object sender, RoutedEventArgs e)
    {
        _loading = true;

        _settings.SizeScale = 1.0;
        _settings.Density = 140;
        _settings.Speed = 1.0;
        _settings.WindAngle = 15;
        _settings.Opacity = 0.9;
        _settings.Fps = 60;

        SizeSlider.Value = _settings.SizeScale;
        DensitySlider.Value = _settings.Density;
        SpeedSlider.Value = _settings.Speed;
        WindSlider.Value = _settings.WindAngle;
        OpacitySlider.Value = _settings.Opacity;
        Fps60.IsChecked = true;

        UpdateLabels();
        _loading = false;
        _host.ApplySettings();
    }

    private void ResetTrailParams_Click(object sender, RoutedEventArgs e)
    {
        _loading = true;

        _settings.TrailSize = 1.0;
        _settings.TrailDensity = 1.0;
        _settings.TrailLife = 1.0;
        _settings.TrailOpacity = 1.0;

        TrailSizeSlider.Value = _settings.TrailSize;
        TrailDensitySlider.Value = _settings.TrailDensity;
        TrailLifeSlider.Value = _settings.TrailLife;
        TrailOpacitySlider.Value = _settings.TrailOpacity;

        UpdateLabels();
        _loading = false;
        _host.ApplySettings();
    }

    private void ResetClickParams_Click(object sender, RoutedEventArgs e)
    {
        _loading = true;

        _settings.ClickBurstSize = 1.0;
        _settings.ClickBurstCount = 1.0;
        _settings.ClickBurstSpeed = 1.0;
        _settings.ClickBurstLife = 1.0;

        ClickSizeSlider.Value = _settings.ClickBurstSize;
        ClickCountSlider.Value = _settings.ClickBurstCount;
        ClickSpeedSlider.Value = _settings.ClickBurstSpeed;
        ClickLifeSlider.Value = _settings.ClickBurstLife;

        UpdateLabels();
        _loading = false;
        _host.ApplySettings();
    }

    private void ResetMusicParams_Click(object sender, RoutedEventArgs e)
    {
        _loading = true;

        _settings.MusicSensitivity = 1.0;
        _settings.MusicBurstSize = 1.0;
        _settings.MusicBurstCount = 1.0;
        _settings.MusicBurstLife = 1.0;

        MusicSensitivitySlider.Value = _settings.MusicSensitivity;
        MusicSizeSlider.Value = _settings.MusicBurstSize;
        MusicCountSlider.Value = _settings.MusicBurstCount;
        MusicLifeSlider.Value = _settings.MusicBurstLife;

        UpdateLabels();
        _loading = false;
        _host.ApplySettings();
    }

    private void ResetPetParams_Click(object sender, RoutedEventArgs e)
    {
        _loading = true;

        _settings.PetSize = 18;
        _settings.PetFollowSpeed = 1.0;
        _settings.PetOpacity = 1.0;
        _settings.PetTrailAmount = 1.0;

        PetSizeSlider.Value = _settings.PetSize;
        PetSpeedSlider.Value = _settings.PetFollowSpeed;
        PetOpacitySlider.Value = _settings.PetOpacity;
        PetTrailSlider.Value = _settings.PetTrailAmount;

        UpdateLabels();
        _loading = false;
        _host.ApplySettings();
    }

    private void ClickToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.ClickEffects = ClickToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void ClickSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.ClickBurstSize = Math.Round(ClickSizeSlider.Value, 2);
        ClickSizeValue.Text = $"{_settings.ClickBurstSize:0.0}×";
        _host.ApplySettings();
    }

    private void ClickCountSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.ClickBurstCount = Math.Round(ClickCountSlider.Value, 2);
        ClickCountValue.Text = $"{_settings.ClickBurstCount:0.0}×";
        _host.ApplySettings();
    }

    private void ClickSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.ClickBurstSpeed = Math.Round(ClickSpeedSlider.Value, 2);
        ClickSpeedValue.Text = $"{_settings.ClickBurstSpeed:0.0}×";
        _host.ApplySettings();
    }

    private void ClickLifeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.ClickBurstLife = Math.Round(ClickLifeSlider.Value, 2);
        ClickLifeValue.Text = $"{_settings.ClickBurstLife:0.0}×";
        _host.ApplySettings();
    }

    private void NightToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.NightPauseEnabled = NightToggle.IsChecked == true;
        NightStartBox.IsEnabled = _settings.NightPauseEnabled;
        NightEndBox.IsEnabled = _settings.NightPauseEnabled;
        _host.ApplySettings();
    }

    private void NightBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        if (TryNormalizeTime(NightStartBox.Text, out string start))
        {
            _settings.NightStart = start;
        }

        if (TryNormalizeTime(NightEndBox.Text, out string end))
        {
            _settings.NightEnd = end;
        }

        NightStartBox.Text = _settings.NightStart;
        NightEndBox.Text = _settings.NightEnd;
        _host.ApplySettings();
    }

    private void BatteryToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.BatterySaver = BatteryToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void LoadCatPetUi()
    {
        CatPetToggle.IsChecked = _settings.CatPetEnabled;
        CatPetSizeSlider.Value = Math.Clamp(_settings.CatPetSize, 20, 220);
        CatPetSizeValue.Text = $"{_settings.CatPetSize:0}";
        CatPetPositionCombo.SelectedIndex = (int)_settings.CatPetPosition;
        int petSkinIndex = Array.IndexOf(PetArtSkins, _settings.CatPetSkin);
        if (petSkinIndex < 0)
        {
            petSkinIndex = 0;
            _settings.CatPetSkin = PetArtSkins[0];
        }
        CatPetSkinCombo.SelectedIndex = petSkinIndex;
        CatKeyNamesToggle.IsChecked = _settings.CatPetShowKeyNames;
        CatWanderToggle.IsChecked = _settings.CatPetWanderEnabled;
        CatMoodToggle.IsChecked = _settings.CatPetMoodEnabled;
        CatPropsToggle.IsChecked = _settings.CatPetPropsEnabled;
        CatOutfitsToggle.IsChecked = _settings.CatPetOutfitsEnabled;
        CatIdleActionsToggle.IsChecked = _settings.CatPetIdleActionsEnabled;
        CatSceneEventsToggle.IsChecked = _settings.CatPetSceneEventsEnabled;
        CatTypingAnimToggle.IsChecked = _settings.CatPetTypingAnimationEnabled;
    }

    private void CatPetToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CatPetEnabled = CatPetToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CatPetSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.CatPetSize = Math.Round(CatPetSizeSlider.Value);
        CatPetSizeValue.Text = $"{_settings.CatPetSize:0}";
        _host.ApplySettings();
    }

    private void CatPetPositionCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (CatPetPositionCombo.SelectedIndex is >= 0 and <= 3)
        {
            _settings.CatPetPosition = (CatPetPosition)CatPetPositionCombo.SelectedIndex;
            _settings.CatPetCustomPosition = false;
            _host.ApplySettings();
        }
    }

    private static readonly CatPetSkin[] PetArtSkins =
    {
        CatPetSkin.CompanionCat,
        CatPetSkin.CompanionRabbit, CatPetSkin.CompanionFox, CatPetSkin.CompanionPenguin, CatPetSkin.CompanionDeer,
        CatPetSkin.CompanionPixelBlue, CatPetSkin.CompanionPixelFlame, CatPetSkin.CompanionPixelDrop, CatPetSkin.CompanionPixelOwl,
        CatPetSkin.CompanionPixelSprout, CatPetSkin.CompanionPixelRock, CatPetSkin.CompanionPixelTv, CatPetSkin.CompanionPixelStack,
        CatPetSkin.FeltBear, CatPetSkin.FeltBunny, CatPetSkin.FeltPenguin,
    };

    private void CatPetSkinCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        int index = CatPetSkinCombo.SelectedIndex;
        if (index >= 0 && index < PetArtSkins.Length)
        {
            _settings.CatPetSkin = PetArtSkins[index];
            _host.ApplySettings();
        }
    }

    private void CatKeyNamesToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CatPetShowKeyNames = CatKeyNamesToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CatWanderToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CatPetWanderEnabled = CatWanderToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CatMoodToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CatPetMoodEnabled = CatMoodToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CatPropsToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CatPetPropsEnabled = CatPropsToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CatOutfitsToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CatPetOutfitsEnabled = CatOutfitsToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CatIdleActionsToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CatPetIdleActionsEnabled = CatIdleActionsToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CatSceneEventsToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CatPetSceneEventsEnabled = CatSceneEventsToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CatTypingAnimToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.CatPetTypingAnimationEnabled = CatTypingAnimToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void LowSpecToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.LowSpecMode = LowSpecToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void CustomToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.UseCustomParticles = CustomToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void SpriteSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.SpriteSize = Math.Round(SpriteSizeSlider.Value);
        SpriteSizeValue.Text = $"{_settings.SpriteSize:0}";
        _host.ApplySettings();
    }

    private void AddImages_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择粒子图片",
            Filter = "PNG 图片|*.png",
            Multiselect = true,
        };

        if (dialog.ShowDialog(this) != true) return;

        int added = _host.Sprites.ImportFiles(dialog.FileNames);
        _host.ReloadSprites();
        UpdateSpriteCount();

        if (added > 0 && !_settings.UseCustomParticles)
        {
            _settings.UseCustomParticles = true;
            _loading = true;
            CustomToggle.IsChecked = true;
            _loading = false;
        }

        _host.ApplySettings();

        if (added == 0)
        {
            MessageBox.Show(this, "没有添加任何图片(仅支持 PNG)。", "拾光桌",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void OpenParticlesFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.IO.Directory.CreateDirectory(SpriteStore.Folder);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{SpriteStore.Folder}\"")
            {
                UseShellExecute = true,
            });
        }
        catch
        {
            // 忽略
        }
    }

    private void ClearParticles_Click(object sender, RoutedEventArgs e)
    {
        MessageBoxResult result = MessageBox.Show(this,
            "确定清空所有自定义粒子图片吗?此操作不可恢复。", "拾光桌",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        _host.Sprites.Clear();
        _host.ReloadSprites();
        UpdateSpriteCount();
        _host.ApplySettings();
    }

    private void ExportPack_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "导出主题包",
            Filter = "拾光桌 主题包|*.dfxpack",
            FileName = "desktopfx-theme.dfxpack",
        };

        if (dialog.ShowDialog(this) != true) return;

        try
        {
            ThemePackService.Export(dialog.FileName, _settings);
            MessageBox.Show(this, "主题包已导出。", "拾光桌",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "导出失败:" + ex.Message, "拾光桌",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ImportPack_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "导入主题包",
            Filter = "拾光桌 主题包|*.dfxpack;*.zip",
        };

        if (dialog.ShowDialog(this) != true) return;

        if (!ThemePackService.Import(dialog.FileName, _host.Sprites, out AppSettings? imported, out string error))
        {
            MessageBox.Show(this, "导入失败:" + error, "拾光桌",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (imported != null)
        {
            _host.ImportSettings(imported);
        }

        _host.ReloadSprites();
        UpdateSpriteCount();
        RefreshFromSettings();

        MessageBox.Show(this, "主题包已导入。", "拾光桌",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void UpdateSpriteCount()
    {
        SpriteCountText.Text = $"已加载 {_host.Sprites.Count} 张图片";
    }

    private void MusicToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.MusicReactive = MusicToggle.IsChecked == true;
        _host.ApplySettings();
        UpdateMusicStatus();
    }

    private void MusicSensitivitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.MusicSensitivity = Math.Round(MusicSensitivitySlider.Value, 2);
        MusicSensitivityValue.Text = $"{_settings.MusicSensitivity:0.0}×";
        _host.ApplySettings();
    }

    private void MusicSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.MusicBurstSize = Math.Round(MusicSizeSlider.Value, 2);
        MusicSizeValue.Text = $"{_settings.MusicBurstSize:0.0}×";
        _host.ApplySettings();
    }

    private void MusicCountSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.MusicBurstCount = Math.Round(MusicCountSlider.Value, 2);
        MusicCountValue.Text = $"{_settings.MusicBurstCount:0.0}×";
        _host.ApplySettings();
    }

    private void MusicLifeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.MusicBurstLife = Math.Round(MusicLifeSlider.Value, 2);
        MusicLifeValue.Text = $"{_settings.MusicBurstLife:0.0}×";
        _host.ApplySettings();
    }

    private void UpdateMusicStatus()
    {
        MusicStatusText.Text = _host.AudioStatus;
    }

    private void PetToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.PetEnabled = PetToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void PetSizeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.PetSize = Math.Round(PetSizeSlider.Value);
        PetSizeValue.Text = $"{_settings.PetSize:0}";
        _host.ApplySettings();
    }

    private void PetSpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.PetFollowSpeed = Math.Round(PetSpeedSlider.Value, 2);
        PetSpeedValue.Text = $"{_settings.PetFollowSpeed:0.0}×";
        _host.ApplySettings();
    }

    private void PetOpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.PetOpacity = Math.Round(PetOpacitySlider.Value, 2);
        PetOpacityValue.Text = $"{_settings.PetOpacity * 100:0}%";
        _host.ApplySettings();
    }

    private void PetTrailSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.PetTrailAmount = Math.Round(PetTrailSlider.Value, 2);
        PetTrailValue.Text = $"{_settings.PetTrailAmount:0.0}×";
        _host.ApplySettings();
    }

    private void AutoStart_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;

        bool enabled = AutoStartToggle.IsChecked == true;
        if (!AutostartService.SetEnabled(enabled))
        {
            MessageBox.Show(this, "写入开机启动项失败,请检查权限或杀毒软件设置。",
                "拾光桌", MessageBoxButton.OK, MessageBoxImage.Warning);

            _loading = true;
            AutoStartToggle.IsChecked = !enabled;
            _loading = false;
            return;
        }

        _settings.AutoStart = enabled;
        AutoStartHint.Text = enabled
            ? "已随 Windows 启动(移动程序位置后需重新勾选)"
            : "勾选后随 Windows 启动";
        _host.ApplySettings();
    }

    private void PauseFs_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.PauseOnFullscreen = PauseFsToggle.IsChecked == true;
        _host.ApplySettings();
    }

    private void SystemMonitorHistoryToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.SystemMonitorHistoryEnabled = SystemMonitorHistoryToggle.IsChecked == true;
        _host.SaveNow();
        _host.RefreshSystemMonitor();
    }

    private void SystemMonitorToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.SystemMonitorEnabled = SystemMonitorToggle.IsChecked == true;
        _host.SaveNow();
        _host.RefreshSystemMonitor();
    }

    private void SystemMonitorOffsetSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.SystemMonitorOffsetX = Math.Round(SystemMonitorOffsetSlider.Value);
        SystemMonitorOffsetValue.Text = $"{_settings.SystemMonitorOffsetX:0}";
        _host.SaveNow();
        _host.RefreshSystemMonitor();
    }

    private void SystemMonitorScaleSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_loading) return;
        _settings.SystemMonitorScale = Math.Round(SystemMonitorScaleSlider.Value / 100.0, 2);
        SystemMonitorScaleValue.Text = $"{SystemMonitorScaleSlider.Value:0}%";
        _host.SaveNow();
        _host.RefreshSystemMonitor();
    }

    private void OpenConfigFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.IO.Directory.CreateDirectory(SettingsStore.Dir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{SettingsStore.Dir}\"")
            {
                UseShellExecute = true,
            });
        }
        catch
        {
            // 忽略
        }
    }

    private void ResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        MessageBoxResult result = MessageBox.Show(this,
            "确定恢复所有设置为默认值吗?自定义粒子图片不会被删除。", "拾光桌",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result != MessageBoxResult.Yes) return;

        _host.ImportSettings(new AppSettings());
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        _host.RequestExit();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        ApplyTitleBarTheme(_settings.UiTheme == UiTheme.Light);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        SaveWindowPlacement();
        _settings.WeatherApiKey = WeatherKeyBox.Password.Trim();
        SyncWeatherRegion();
        _host.SaveNow();
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _host.StopAmbientPreview();
        _perfTimer.Stop();
        _weatherTimer.Stop();
        _weatherCts?.Cancel();
        _performance.Dispose();
        base.OnClosed(e);
    }

    private static bool TryNormalizeTime(string? text, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string[] parts = text.Trim().Split(':');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], out int hour) || hour is < 0 or > 23) return false;
        if (!int.TryParse(parts[1], out int minute) || minute is < 0 or > 59) return false;

        normalized = $"{hour:00}:{minute:00}";
        return true;
    }

    private static Color ToColor(uint argb) =>
        Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
}
