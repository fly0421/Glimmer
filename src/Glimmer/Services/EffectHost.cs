using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Glimmer.Engine;
using Glimmer.Interop;
using Glimmer.Models;
using Glimmer.Rendering;
using Glimmer.Windows;

namespace Glimmer.Services;

public sealed partial class EffectHost : IDisposable
{
    private sealed class MonitorEffect
    {
        public MonitorInfo Info = null!;
        public ParticleEngine Engine { get; set; } = new();
        public ParticleEngine? PreviousEngine;
        public AppSettings? PreviousSettings;
        public double TransitionStart;
        public ThemeKind Theme;
        public bool Enabled;
        public double Scale;
        public double WidthDip;
        public double HeightDip;
        public double DensityScale = 1.0;
    }

    private readonly Dispatcher _dispatcher;
    private readonly AppSettings _settings;
    private readonly List<MonitorEffect> _monitorEffects = new();
    private string _monitorSignature = string.Empty;
    private readonly SpriteStore _sprites = new();
    private readonly AudioReactiveService _audio = new();
    private readonly AmbientSoundService _ambientSound = new();
    private readonly WheelHook _wheelHook;
    private readonly KeyboardHook _keyboardHook;
    private WallpaperInfo _wallpaperInfo;
    private bool _wallpaperAnalysisRunning;
    private bool _wallpaperAnalysisRequested;
    private readonly BuiltinWallpaperService _builtinWallpaper = new();
    private readonly WindowsAccentService _windowsAccent = new();
    private volatile string _lastAccentWallpaperKey = string.Empty;
    private readonly object _accentSync = new();
    private bool _accentWorkerRunning;
    private bool _accentQueued;
    private AccentWorkKind _accentQueuedKind;
    private bool _accentQueuedTransparency;
    private string? _accentQueuedPath;
    private string _accentQueuedKey = string.Empty;
    private Task? _accentWorker;
    private bool _accentLastTransparency;
    private bool _wallpaperCatalogUpdating;

    private enum AccentWorkKind { Apply, Restore, SetTransparency }
    private readonly WallpaperEngineController _wallpaperEngine = new();
    private bool _wallpaperEngineStoppedDesired;
    private DateTime _nextWallpaperEngineCheckUtc;
    private bool _wallpaperSelectionSynced;
    private bool _appliedBuiltinWallpaperEnabled;
    private bool _appliedBuiltinWallpaperAutoRotate;
    private int _appliedBuiltinWallpaperIndex = -1;
    private DateTime _nextBuiltinWallpaperUtc;
    private DateTime _lastBingCheckDate;
    private CancellationTokenSource? _wallpaperRequest;
    private readonly TrayService _tray;
    private readonly DispatcherTimer _saveTimer;
    private readonly DispatcherTimer _watchTimer;
    private readonly DispatcherTimer _frameTimer;
    private readonly DispatcherTimer _trimTimer;
    private readonly DispatcherTimer _weatherRefreshTimer;
    private readonly DispatcherTimer _systemMonitorTimer;
    private readonly DispatcherTimer _focusTimer;
    private readonly DispatcherTimer _countdownTimer;
    private readonly HotkeyWindow? _hotkeySource;
    private WeatherWindow? _weatherWindow;
    private WeatherWindow? _taskbarWeatherWindow;
    private CountdownWindow? _countdownWindow;
    private CatPetWindow? _catPetWindow;
    private CatPetWeather _petWeather = CatPetWeather.None;
    private WeatherReport? _weatherReport;
    private readonly SystemMetrics _systemMetrics = new();
    private SystemMonitorWindow? _systemMonitorWindow;
    private uint _frameTimerId;
    private double _frameInterval;
    private double _nextFrameDue;
    private NativeMethods.MultimediaTimerCallback? _frameTimerCallback;
    private int _tickQueued;

    private EffectWindow? _window;
    private DesktopCompositionRenderer? _compositor;
    private SettingsWindow? _settingsWindow;

    private DisplayMode _appliedMode;
    private bool _appliedEnabled;
    private bool _appliedTrailEnabled;
    private bool _appliedClickEffects;
    private bool _appliedCustomParticles;
    private bool _appliedMusicReactive;
    private bool _appliedPetEnabled;
    private bool _appliedLowSpec;

    private bool _fullscreenPaused;
    private int _fullscreenTrueHits;
    private int _fullscreenFalseHits;
    private bool _nightPaused;
    private bool _batterySaverActive;
    private bool _lowBatteryActive;
    private volatile bool _sessionLocked;
    private volatile bool _systemSuspended;
    private bool _sessionPaused;
    private bool _shutdownPending;
    private DateTime _shutdownPendingAt;
    private DateTime _lastShutdownCheck;
    private string _shutdownLastTriggerKey = string.Empty;
    private DateTime _nextSedentaryUtc;
    private DateTime _nextWaterUtc;
    private bool _leftDown;
    private bool _rightDown;
    private double _lastLeftClickTime;
    private double _lastTypingParticleTime;
    private readonly Random _typingRng = new();
    private int _lastClickX;
    private int _lastClickY;

    private static readonly Dictionary<string, (string Name, ThemeKind Theme)> Festivals = new()
    {
        ["2024-02-10"] = ("春节", ThemeKind.Fireworks),
        ["2025-01-29"] = ("春节", ThemeKind.Fireworks),
        ["2026-02-17"] = ("春节", ThemeKind.Fireworks),
        ["2027-02-06"] = ("春节", ThemeKind.Fireworks),
        ["2028-01-26"] = ("春节", ThemeKind.Fireworks),
        ["2029-02-13"] = ("春节", ThemeKind.Fireworks),
        ["2030-02-03"] = ("春节", ThemeKind.Fireworks),
        ["2024-09-17"] = ("中秋节", ThemeKind.Firefly),
        ["2025-10-06"] = ("中秋节", ThemeKind.Firefly),
        ["2026-09-25"] = ("中秋节", ThemeKind.Firefly),
        ["2027-09-15"] = ("中秋节", ThemeKind.Firefly),
        ["2028-10-03"] = ("中秋节", ThemeKind.Firefly),
        ["2029-09-22"] = ("中秋节", ThemeKind.Firefly),
        ["2030-09-12"] = ("中秋节", ThemeKind.Firefly),
    };
    private bool _visible = true;
    private bool _fallbackOverlay;
    private int _fallbackRetrySeconds;
    private bool _rotationInitialized;
    private string _weatherSceneKey = string.Empty;
    private bool _applyingScene;
    private DateTime _temporaryPauseUntil = DateTime.MinValue;
    private bool _temporaryPaused;
    private bool _highResolutionTimer;
    private bool _disposed;

    private int _lastTimeThemeSlot = -1;
    private bool _focusActive;
    private ScenePresetDefinition? _focusSnapshot;
    private ScenePreset _focusPrevPreset;
    private DateTime _focusEndUtc;

    private double _lastTick;
    private int _frameCounter;
    private double _fpsWindowStart;
    private double _lastRenderedAt;
    private int _effectiveFps = 60;

    public AppSettings Settings => _settings;

    /// <summary>最近一秒实际渲染帧率。</summary>
    public double ActualFps { get; private set; }

    /// <summary>经过刷新率/省电/设置面板限制后的目标帧率。</summary>
    public int EffectiveFps => _effectiveFps;

    public bool BatterySaverActive => _batterySaverActive;

    public bool LowSpecActive => _settings.LowSpecMode;

    public bool FocusActive => _focusActive;

    /// <summary>定时关机是否已发出、正在 60 秒缓冲期内。</summary>
    public bool ShutdownPending => _shutdownPending;

    /// <summary>距离实际关机还剩多久。</summary>
    public TimeSpan ShutdownPendingRemaining => _shutdownPending ? _shutdownPendingAt - DateTime.Now : TimeSpan.Zero;

    /// <summary>距离下次久坐提醒还剩多久。</summary>
    public TimeSpan SedentaryReminderRemaining =>
        _settings.SedentaryReminderEnabled && _nextSedentaryUtc != default
            ? _nextSedentaryUtc - DateTime.UtcNow
            : TimeSpan.Zero;

    /// <summary>距离下次喝水提醒还剩多久。</summary>
    public TimeSpan WaterReminderRemaining =>
        _settings.WaterReminderEnabled && _nextWaterUtc != default
            ? _nextWaterUtc - DateTime.UtcNow
            : TimeSpan.Zero;

    public TimeSpan FocusRemaining => _focusActive ? _focusEndUtc - DateTime.UtcNow : TimeSpan.Zero;

    public SpriteStore Sprites => _sprites;

    public string AudioStatus => _settings.MusicReactive
        ? (_audio.IsAvailable ? "已就绪,正在监听系统声音" : _audio.Status)
        : "未启用";

    /// <summary>当前壁纸检测结果,用于设置页提示。</summary>
    public string WallpaperStatus
    {
        get
        {
            if (!_wallpaperInfo.Valid) return string.Empty;
            string tone = _wallpaperInfo.Luminance < 0.40 ? "深色"
                : _wallpaperInfo.Luminance > 0.55 ? "浅色" : "中性";
            return $"当前壁纸:{tone}(亮度 {_wallpaperInfo.Luminance * 100:0}%)";
        }
    }

    public string BuiltinWallpaperStatus => _builtinWallpaper.Status;

    public string WindowsAccentStatus => _windowsAccent.Status;

    public AccentColor? WindowsAccentColor => _windowsAccent.CurrentColor;

    public string AmbientSoundStatus => DescribeAmbientSound();

    public void RefreshWallpaperAdaptation() => UpdateWallpaperAnalysis(force: true);

    public void RefreshBuiltinWallpaper() => UpdateBuiltinWallpaper();

    public void RefreshWindowsAccent(bool force = false) => UpdateWindowsAccent(force);

    public void SelectBuiltinWallpaper(int index)
    {
        if (_disposed || _wallpaperCatalogUpdating) return;
        _settings.BuiltinWallpaperIndex = Math.Clamp(index, 0, BuiltinWallpaperCatalog.Count - 1);
        UpdateBuiltinWallpaper(force: true);
        SaveNow();
    }

    public async Task<bool> DeleteLocalWallpaperAsync(string key)
    {
        if (_disposed || _wallpaperCatalogUpdating || !key.StartsWith("local/", StringComparison.Ordinal)) return false;
        _wallpaperCatalogUpdating = true;
        string selectedKey = BuiltinWallpaperCatalog.Key(Math.Clamp(_settings.BuiltinWallpaperIndex, 0, BuiltinWallpaperCatalog.Count - 1));
        try
        {
            _wallpaperRequest?.Cancel();
            if (!await _builtinWallpaper.RemoveLocalWallpaperAsync(key)) return false;
            BuiltinWallpaperCatalog.ReloadLocalWallpapers();
            _settings.FavoriteWallpapers.Remove(key);
            _settings.ExcludedWallpapers.Remove(key);
            _settings.BuiltinWallpaperIndex = Enumerable.Range(0, BuiltinWallpaperCatalog.Count)
                .FirstOrDefault(i => BuiltinWallpaperCatalog.Key(i) == selectedKey, 1);
            _settingsWindow?.RebuildLocalWallpaperCards();
            SaveNow();
            return true;
        }
        finally
        {
            _wallpaperCatalogUpdating = false;
            if (!_disposed)
            {
                UpdateBuiltinWallpaper(force: true);
                _settingsWindow?.RefreshBuiltinWallpaperUi();
            }
        }
    }

    private void UpdateBuiltinWallpaper(bool force = false)
    {
        if (_wallpaperCatalogUpdating) return;
        bool enabled = _settings.ThemeWallpaperEnabled;
        bool stopWallpaperEngine = enabled && _settings.StopWallpaperEngineForBuiltinWallpaper;
        if (stopWallpaperEngine != _wallpaperEngineStoppedDesired ||
            (stopWallpaperEngine && DateTime.UtcNow >= _nextWallpaperEngineCheckUtc))
        {
            _wallpaperEngineStoppedDesired = stopWallpaperEngine;
            _nextWallpaperEngineCheckUtc = DateTime.UtcNow.AddSeconds(15);
            _ = _wallpaperEngine.SetStoppedAsync(stopWallpaperEngine);
        }
        bool autoRotate = _settings.BuiltinWallpaperAutoRotate;
        int index = Math.Clamp(_settings.BuiltinWallpaperIndex, 0, BuiltinWallpaperCatalog.Count - 1);
        if (!_wallpaperSelectionSynced ||
            enabled != _appliedBuiltinWallpaperEnabled ||
            autoRotate != _appliedBuiltinWallpaperAutoRotate)
        {
            _nextBuiltinWallpaperUtc = enabled && autoRotate
                ? DateTime.UtcNow.AddMinutes(30)
                : DateTime.MinValue;
            if (_activeApplicationRule?.PauseWallpaperRotation == true)
                _wallpaperRotationRemaining = TimeSpan.FromMinutes(30);
        }

        if (!force && _wallpaperSelectionSynced &&
            enabled == _appliedBuiltinWallpaperEnabled &&
            index == _appliedBuiltinWallpaperIndex)
        {
            _appliedBuiltinWallpaperAutoRotate = autoRotate;
            return;
        }

        _wallpaperSelectionSynced = true;
        _appliedBuiltinWallpaperEnabled = enabled;
        _appliedBuiltinWallpaperAutoRotate = autoRotate;
        _appliedBuiltinWallpaperIndex = index;
        if (enabled && index == 0) _lastBingCheckDate = DateTime.Today;

        _wallpaperRequest?.Cancel();
        var request = new CancellationTokenSource();
        _wallpaperRequest = request;
        _ = ApplyBuiltinWallpaperAsync(enabled, index, request);
    }

    private async Task ApplyBuiltinWallpaperAsync(bool enabled, int index, CancellationTokenSource request)
    {
        try
        {
            bool changed = await _builtinWallpaper.ApplyAsync(enabled, index, request.Token);
            if (_disposed || !ReferenceEquals(request, _wallpaperRequest)) return;
            if (changed)
            {
                UpdateWallpaperAnalysis(force: true);
                UpdateWindowsAccent(force: true);
                _compositor?.EnsureDesktopZOrder();

                // Explorer 处理壁纸变更通知后可能再次调整 WorkerW 顺序。
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    if (!_disposed) _compositor?.EnsureDesktopZOrder();
                };
                timer.Start();
            }
            _settingsWindow?.RefreshBuiltinWallpaperUi();
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception ex) { Log.Write(ex); }
        finally
        {
            if (ReferenceEquals(request, _wallpaperRequest)) _wallpaperRequest = null;
            request.Dispose();
        }
    }

    private void CheckBuiltinWallpaperRotation()
    {
        if (_activeApplicationRule?.PauseWallpaperRotation == true) return;
        if (_wallpaperCatalogUpdating) return;
        if (!_settings.ThemeWallpaperEnabled) return;

        if (_settings.BuiltinWallpaperIndex == 0 && _lastBingCheckDate != DateTime.Today)
            UpdateBuiltinWallpaper(force: true);

        if (!_settings.BuiltinWallpaperAutoRotate) return;
        if (_nextBuiltinWallpaperUtc == DateTime.MinValue)
            _nextBuiltinWallpaperUtc = DateTime.UtcNow.AddMinutes(30);
        if (DateTime.UtcNow < _nextBuiltinWallpaperUtc) return;

        _nextBuiltinWallpaperUtc = DateTime.UtcNow.AddMinutes(30);
        NextBuiltinWallpaper();
    }

    public void NextBuiltinWallpaper()
    {
        if (_disposed || _wallpaperCatalogUpdating) return;
        int? next = BuiltinWallpaperCatalog.NextIndex(_settings.BuiltinWallpaperIndex,
            _settings.ExcludedWallpapers, _settings.FavoriteWallpapers,
            _settings.BuiltinWallpaperFavoritesOnly, _settings.BuiltinWallpaperRandomOrder);
        if (!next.HasValue) return;
        SelectBuiltinWallpaper(next.Value);
        _settingsWindow?.RefreshBuiltinWallpaperUi();
    }

    public void RefreshAmbientSound() => UpdateAmbientSound();

    public void ReloadSprites()
    {
        _sprites.Reload();
        foreach (MonitorEffect effect in _monitorEffects)
        {
            effect.Engine.SetSprites(_sprites.Sprites);
            effect.Engine.Reset(effect.Theme);
        }
    }

    public void ImportSettings(AppSettings imported)
    {
        _settings.CopyFrom(imported);
        _settings.AutoStart = AutostartService.IsEnabled();
        ApplySettings();
        BuildMonitorEffects();
        UpdateVisibility();
        _settingsWindow?.RefreshFromSettings();
        SaveNow();
    }

    public EffectHost()
    {
        _dispatcher = Dispatcher.CurrentDispatcher;
        _settings = SettingsStore.Load();
        _settings.AutoStart = AutostartService.IsEnabled();
        _settings.ApplyThemeProfile(_settings.Theme);
        SynchronizeDisplayLayout(MonitorLayout.GetMonitors());

        _appliedMode = _settings.Mode;
        _appliedEnabled = _settings.Enabled;
        _appliedTrailEnabled = _settings.TrailEnabled;
        _appliedClickEffects = _settings.ClickEffects;
        _appliedCustomParticles = _settings.UseCustomParticles;
        _appliedMusicReactive = _settings.MusicReactive;
        _appliedPetEnabled = _settings.PetEnabled;

        _sprites.Reload();

        if (_settings.MusicReactive)
        {
            _audio.Start();
        }

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            SaveNow();
        };

        _watchTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _watchTimer.Tick += (_, _) => Watch();

        _trimTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(5) };
        _trimTimer.Tick += (_, _) =>
        {
            if (_settingsWindow == null) TrimWorkingSet();
        };

        _weatherRefreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(30) };
        _weatherRefreshTimer.Tick += (_, _) => _ = RefreshWeatherSilentlyAsync();

        _systemMonitorTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _systemMonitorTimer.Tick += (_, _) =>
        {
            UpdateSystemMonitor();
            if (_settings.WeatherOnTaskbar) UpdateTaskbarWeather();
        };

        _focusTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _focusTimer.Tick += (_, _) => UpdateFocusTimer();

        _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _countdownTimer.Tick += (_, _) =>
        {
            UpdateCountdown();
            UpdateAutoShutdown();
            UpdateReminders();
        };

        _frameTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(1000.0 / Math.Clamp(_settings.Fps, 15, 240)),
        };
        _frameTimer.Tick += (_, _) => Tick();

        _tray = new TrayService();
        _tray.ShowSettingsRequested += () => _dispatcher.BeginInvoke(new Action(ShowSettings));
        _tray.CleanupRequested += () => _dispatcher.BeginInvoke(new Action(RequestMemoryCleanup));
        _tray.ToggleTemporaryPauseRequested += () => _dispatcher.BeginInvoke(new Action(ToggleTemporaryPause));
        _tray.QuickPanelRequested += () => _dispatcher.BeginInvoke(new Action(ToggleQuickPanel));
        _tray.EditWidgetsRequested += () => _dispatcher.BeginInvoke(new Action(StartWidgetEditing));
        _tray.ToggleDesktopHiddenRequested += () => _dispatcher.BeginInvoke(new Action(ToggleDesktopHidden));
        _tray.ToggleRequested += () => _dispatcher.BeginInvoke(new Action(ToggleEnabled));
        _tray.ThemeSelected += kind => _dispatcher.BeginInvoke(new Action(() => SetTheme(kind)));
        _tray.ExitRequested += () => _dispatcher.BeginInvoke(new Action(RequestExit));
        _tray.SetPaused(!_settings.Enabled);
        _tray.SetCurrentTheme(_settings.Theme);
        _tray.SetIcon(_settings.TrayIcon);
        _tray.SetUiTheme(_settings.UiTheme);

        _hotkeySource = CreateHotkeySource();

        _wheelHook = new WheelHook();
        _wheelHook.WheelScrolled += delta =>
        {
            if (_disposed) return;
            _dispatcher.BeginInvoke(new Action(() => OnGlobalWheel(delta)));
        };

        _keyboardHook = new KeyboardHook();
        _keyboardHook.KeyPressed += vk =>
        {
            if (_disposed) return;
            _dispatcher.BeginInvoke(new Action(() =>
            {
                OnGlobalKeyPressed(vk);
                _catPetWindow?.HandleKey(vk);
            }));
        };

        try
        {
            Microsoft.Win32.SystemEvents.SessionSwitch += OnSystemSessionSwitch;
            Microsoft.Win32.SystemEvents.PowerModeChanged += OnSystemPowerModeChanged;
        }
        catch
        {
            // 某些精简环境不支持系统事件
        }
    }

    private void OnSystemSessionSwitch(object sender, Microsoft.Win32.SessionSwitchEventArgs e)
    {
        bool locked = e.Reason switch
        {
            Microsoft.Win32.SessionSwitchReason.SessionLock => true,
            Microsoft.Win32.SessionSwitchReason.RemoteDisconnect => true,
            Microsoft.Win32.SessionSwitchReason.ConsoleDisconnect => true,
            Microsoft.Win32.SessionSwitchReason.SessionUnlock => false,
            Microsoft.Win32.SessionSwitchReason.RemoteConnect => false,
            Microsoft.Win32.SessionSwitchReason.ConsoleConnect => false,
            _ => _sessionLocked,
        };

        if (locked == _sessionLocked) return;
        _sessionLocked = locked;
        if (_disposed) return;
        _dispatcher.BeginInvoke(new Action(UpdateScenarios));
    }

    private void OnSystemPowerModeChanged(object sender, Microsoft.Win32.PowerModeChangedEventArgs e)
    {
        if (e.Mode == Microsoft.Win32.PowerModes.Suspend) _systemSuspended = true;
        else if (e.Mode == Microsoft.Win32.PowerModes.Resume) _systemSuspended = false;
        else return;

        if (_disposed) return;
        _dispatcher.BeginInvoke(new Action(UpdateScenarios));
    }

    public void Start()
    {
        RefreshCursorStyle();
        UpdateBuiltinWallpaper(force: true);
        UpdateWallpaperAnalysis(force: true);
        UpdateWindowsAccent(force: true);
        BuildWindow();
        ApplyPowerProfile();
        CheckFestival();
        CheckTimeTheme();
        _fpsWindowStart = Now;
        _lastRenderedAt = Now;
        _weatherRefreshTimer.Start();
        if (_settings.WeatherEnabled) _ = RefreshWeatherSilentlyAsync();
        UpdateWeatherWindow();
        _systemMonitorTimer.Start();
        UpdateSystemMonitor();
        _lastShutdownCheck = DateTime.Now;
        ResetReminderTimers();
        _countdownTimer.Start();
        UpdateCountdown();
        UpdateAutoShutdown();
        UpdateReminders();
        RefreshApplicationRules(force: true);
        UpdateDesktopNotes();
        UpdateCatPetWindow();
        _watchTimer.Start();
        _trimTimer.Start();
        ScheduleWorkingSetTrim(TimeSpan.FromSeconds(10));
        UpdateAmbientSound();
        _lastTick = Now;
    }

    private void UpdateWindowsAccent(bool force = false)
    {
        if (_disposed) return;
        bool enabled = _settings.WallpaperAccentSyncEnabled;
        bool transparency = _settings.WallpaperAccentTransparency;
        if (!enabled)
        {
            _lastAccentWallpaperKey = string.Empty;
            _accentLastTransparency = transparency;
            if (force || _windowsAccent.HasActiveBackup)
                QueueAccentWork(AccentWorkKind.Restore, transparency, null, string.Empty);
            return;
        }

        string? path = WallpaperAnalyzer.FindWallpaperPath();
        string key;
        if (path == null)
        {
            key = "solid";
        }
        else
        {
            long stamp = 0;
            try { stamp = File.GetLastWriteTimeUtc(path).Ticks; } catch { }
            key = path + "|" + stamp;
        }

        if (!force && key == _lastAccentWallpaperKey && _windowsAccent.HasActiveBackup)
        {
            if (_accentLastTransparency != transparency)
            {
                _accentLastTransparency = transparency;
                QueueAccentWork(AccentWorkKind.SetTransparency, transparency, null, string.Empty);
            }
            return;
        }

        _accentLastTransparency = transparency;
        QueueAccentWork(AccentWorkKind.Apply, transparency, path, key);
    }

    /// <summary>把取色、写注册表和广播系统通知放到后台线程，避免切换壁纸或开关时界面卡顿。</summary>
    private void QueueAccentWork(AccentWorkKind kind, bool transparency, string? path, string key)
    {
        lock (_accentSync)
        {
            if (_accentQueued && _accentQueuedKind == kind &&
                _accentQueuedTransparency == transparency && _accentQueuedKey == key)
                return;
            _accentQueued = true;
            _accentQueuedKind = kind;
            _accentQueuedTransparency = transparency;
            _accentQueuedPath = path;
            _accentQueuedKey = key;
            if (_accentWorkerRunning) return;
            _accentWorkerRunning = true;
        }

        _accentWorker = Task.Run(AccentWorkerLoop);
    }

    private const int AccentApplyDebounceMs = 200;

    private void AccentWorkerLoop()
    {
        ThreadPriority previousPriority = Thread.CurrentThread.Priority;
        try
        {
            try { Thread.CurrentThread.Priority = ThreadPriority.BelowNormal; } catch { }
            while (true)
            {
                AccentWorkKind kind;
                bool transparency;
                string? path;
                string key;
                lock (_accentSync)
                {
                    if (!_accentQueued || _disposed)
                    {
                        _accentWorkerRunning = false;
                        return;
                    }

                    _accentQueued = false;
                    kind = _accentQueuedKind;
                    transparency = _accentQueuedTransparency;
                    path = _accentQueuedPath;
                    key = _accentQueuedKey;
                }

                if (kind == AccentWorkKind.Apply)
                {
                    // 防抖：连续切换壁纸时只应用最后一张的颜色，避免多次系统广播造成卡顿
                    bool discard = false;
                    for (int waited = 0; waited < AccentApplyDebounceMs && !_disposed; waited += 50)
                    {
                        Thread.Sleep(50);
                        lock (_accentSync)
                        {
                            if (!_accentQueued) continue;
                            if (_accentQueuedKind == AccentWorkKind.SetTransparency)
                            {
                                transparency = _accentQueuedTransparency;
                                _accentQueued = false;
                            }
                            else
                            {
                                discard = true;
                                break;
                            }
                        }
                    }

                    if (discard || _disposed) continue;
                }

                try
                {
                    switch (kind)
                    {
                        case AccentWorkKind.Apply:
                            if (_windowsAccent.ApplyFromWallpaper(path, transparency))
                                _lastAccentWallpaperKey = key;
                            break;
                        case AccentWorkKind.Restore:
                            _windowsAccent.Restore();
                            _lastAccentWallpaperKey = string.Empty;
                            break;
                        case AccentWorkKind.SetTransparency:
                            _windowsAccent.SetTransparency(transparency);
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Log.Write(ex);
                }

                if (!_disposed && !_dispatcher.HasShutdownStarted)
                {
                    try
                    {
                        _dispatcher.BeginInvoke(new Action(() => _settingsWindow?.RefreshWindowsAccentUi()));
                    }
                    catch
                    {
                        // 窗口关闭过程中忽略
                    }
                }
            }
        }
        finally
        {
            try { Thread.CurrentThread.Priority = previousPriority; } catch { }
        }
    }

    private void WaitAccentWorker()
    {
        Task? worker;
        lock (_accentSync)
        {
            _accentQueued = false;
            worker = _accentWorker;
        }

        if (worker == null) return;
        try { worker.Wait(1500); } catch { }
    }

    private void UpdateWallpaperAnalysis(bool force = false)
    {
        if (_wallpaperAnalysisRunning)
        {
            if (force) _wallpaperAnalysisRequested = true;
            return;
        }

        _wallpaperAnalysisRunning = true;
        _ = AnalyzeWallpaperAsync(force);
    }

    private async Task AnalyzeWallpaperAsync(bool force)
    {
        try
        {
            WallpaperInfo info = await Task.Run(() => WallpaperAnalyzer.Get(force));
            if (!_disposed) _wallpaperInfo = info;
        }
        catch (Exception ex) { Log.Write(ex); }
        finally
        {
            _wallpaperAnalysisRunning = false;
            if (_wallpaperAnalysisRequested && !_disposed)
            {
                _wallpaperAnalysisRequested = false;
                UpdateWallpaperAnalysis(force: true);
            }
        }
    }

    private double ComputeWallpaperOpacity(ThemeDefinition theme, WallpaperInfo info) =>
        _settings.WallpaperAdaptive && info.Valid
            ? WallpaperContrast.OpacityMultiplier(theme, info.Luminance)
            : 1.0;

    private HotkeyWindow? CreateHotkeySource()
    {
        try
        {
            var source = new HotkeyWindow();
            source.HotkeyPressed += OnHotkeyPressed;
            DesktopHideHotkeyAvailable = NativeMethods.RegisterHotKey(source.Handle, 20,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, 0x48);
            QuickPanelHotkeyAvailable = NativeMethods.RegisterHotKey(source.Handle, 21,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, 0x51);
            NativeMethods.RegisterHotKey(
                source.Handle,
                1,
                NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
                NativeMethods.VK_S);

            // Ctrl+Alt+1..9、0 切换前 10 个主题
            int hotkeyCount = Math.Min(ThemeCatalog.Order.Length, 10);
            for (int i = 0; i < hotkeyCount; i++)
            {
                uint virtualKey = i < 9 ? (uint)(0x31 + i) : 0x30;
                NativeMethods.RegisterHotKey(
                    source.Handle,
                    2 + i,
                    NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT,
                    virtualKey);
            }

            return source;
        }
        catch
        {
            return null;
        }
    }

    private void OnHotkeyPressed(int id)
    {
        if (id == 20) { ToggleDesktopHidden(); return; }
        if (id == 21) { ToggleQuickPanel(); return; }
        if (id == 1)
        {
            ToggleEnabled();
        }
        else if (id >= 2 && id < 2 + Math.Min(ThemeCatalog.Order.Length, 10))
        {
            SetTheme(ThemeCatalog.Order[id - 2]);
        }
    }

    private void BuildWindow()
    {
        CloseWindow();
        BuildMonitorEffects();
        _fallbackOverlay = false;
        _fallbackRetrySeconds = 0;

        if (_settings.Mode == DisplayMode.DesktopLayer && DesktopLayer.IsRaisedDesktop())
        {
            // Windows 11 24H2+ 新拓扑:用 DirectComposition 渲染到 Progman 的子窗口
            if (TryCreateCompositor())
            {
                UpdateVisibility();
                return;
            }

            _fallbackOverlay = true;
            try
            {
                _window = CreateOverlayWindow();
            }
            catch (Exception ex)
            {
                Log.Write(ex);
                _window = null;
            }

            ShowNotification("桌面层异常", "桌面层初始化失败,已临时切换到覆盖层。", NotificationCardMode.Acknowledge);
            _tray.ShowBalloon("拾光桌", "桌面层初始化失败,已临时切换到覆盖层。");
            UpdateVisibility();
            return;
        }

        try
        {
            if (_settings.Mode == DisplayMode.DesktopLayer)
            {
                var layer = new EffectWindow(desktopLayer: true);
                layer.Show();

                if (layer.LayerAttached)
                {
                    _window = layer;
                }
                else
                {
                    TryClose(layer);
                    _fallbackOverlay = true;
                    _window = CreateOverlayWindow();
                    ShowNotification("桌面层异常", "挂载桌面层失败,已临时切换到覆盖模式。", NotificationCardMode.Acknowledge);
                    _tray.ShowBalloon("拾光桌", "挂载桌面层失败,已临时切换到覆盖模式。");
                }
            }
            else
            {
                _window = CreateOverlayWindow();
            }
        }
        catch (Exception ex)
        {
            Log.Write(ex);
            _fallbackOverlay = true;
            try
            {
                _window = CreateOverlayWindow();
            }
            catch (Exception inner)
            {
                Log.Write(inner);
                _window = null;
            }
        }

        UpdateVisibility();
    }

    private bool TryCreateCompositor()
    {
        try
        {
            var renderer = new DesktopCompositionRenderer(_settings.LowSpecMode);
            if (renderer.Attached)
            {
                _compositor = renderer;
                return true;
            }

            renderer.Dispose();
        }
        catch (Exception ex)
        {
            Log.Write(ex);
        }

        return false;
    }

    private static EffectWindow CreateOverlayWindow()
    {
        var window = new EffectWindow(desktopLayer: false);
        window.Show();
        return window;
    }

    private void CloseWindow()
    {
        var compositor = _compositor;
        _compositor = null;
        if (compositor != null)
        {
            try
            {
                compositor.Dispose();
            }
            catch
            {
                // 忽略
            }
        }

        EffectWindow? window = _window;
        _window = null;
        if (window == null) return;
        TryClose(window);
    }

    private static void TryClose(Window window)
    {
        try
        {
            window.Close();
        }
        catch
        {
            // 挂到 WorkerW 的窗口在 Explorer 重启时可能已被销毁
        }
    }

    private void BuildMonitorEffects()
    {
        List<MonitorInfo> monitors = MonitorLayout.GetMonitors();
        _monitorSignature = MonitorLayout.Signature(monitors);

        _monitorEffects.Clear();

        foreach (MonitorInfo info in monitors)
        {
            MonitorConfig config = GetOrCreateMonitorConfig(info.DeviceName);
            var effect = new MonitorEffect
            {
                Info = info,
                Theme = config.Theme ?? _settings.Theme,
                Enabled = config.Enabled,
                Scale = info.Scale,
                WidthDip = info.Width / info.Scale,
                HeightDip = info.Height / info.Scale,
                DensityScale = config.DensityScale,
            };

            effect.Engine.SetSprites(_sprites.Sprites);
            effect.Engine.Reset(effect.Theme);
            effect.Engine.DensityOverride = ComputeDensity(effect);
            effect.Engine.DensityScale = CurrentDensityScale();
            effect.Engine.LowSpecMode = _settings.LowSpecMode;
            _monitorEffects.Add(effect);
        }
    }

    private MonitorConfig GetOrCreateMonitorConfig(string deviceName)
    {
        MonitorConfig? config = _settings.Monitors
            .FirstOrDefault(m => m.DeviceName == deviceName);

        if (config == null)
        {
            config = new MonitorConfig { DeviceName = deviceName };
            _settings.Monitors.Add(config);
        }

        return config;
    }

    private int ComputeDensity(MonitorEffect effect)
    {
        double value = _settings.Density * Math.Clamp(effect.DensityScale, 0.1, 3.0);
        return Math.Clamp((int)Math.Round(value), 0, 800);
    }

    private void UpdateMonitorEffects()
    {
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            MonitorConfig? config = _settings.Monitors
                .FirstOrDefault(m => m.DeviceName == effect.Info.DeviceName);

            if (config != null)
            {
                effect.Enabled = config.Enabled;
                effect.DensityScale = config.DensityScale;
            }

            ThemeKind theme = config?.Theme ?? _settings.Theme;
            if (effect.Theme != theme)
            {
                // Keep the outgoing simulation and its own parameters while the new theme fades in.
                effect.PreviousEngine = effect.Engine;
                var previous = new AppSettings();
                previous.CopyFrom(_settings);
                previous.ApplyThemeProfile(effect.Theme);
                previous.Theme = effect.Theme;
                effect.PreviousSettings = previous;
                effect.TransitionStart = Now;
                effect.Engine = new ParticleEngine();
                effect.Engine.SetSprites(_sprites.Sprites);
                effect.Theme = theme;
                effect.Engine.Reset(theme);
            }

            effect.Engine.DensityOverride = ComputeDensity(effect);
            effect.Engine.DensityScale = CurrentDensityScale();
            effect.Engine.LowSpecMode = _settings.LowSpecMode;
        }
    }

    private void Tick()
    {
        if (_disposed) return;

        double now = Now;
        double dt = now - _lastTick;
        _lastTick = now;

        if (!_visible || dt <= 0) return;
        if (dt > 0.12) dt = 0.12;

        if (_compositor == null && _window == null) return;

        bool hasCursor = NativeMethods.GetCursorPos(out POINT point);
        int cursorX = point.X;
        int cursorY = point.Y;

        bool wallpaperAdaptive = _settings.WallpaperAdaptive && _wallpaperInfo.Valid;
        bool darkBackdrop = wallpaperAdaptive && _wallpaperInfo.Luminance < 0.40;
        bool brightBackdrop = wallpaperAdaptive && _wallpaperInfo.Luminance > 0.50;

        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            if (!effect.Enabled) continue;

            BuiltInSpriteSet spriteSet = effect.Engine.Theme.BuiltInSprites;
            effect.Engine.LightBackdrop = darkBackdrop && spriteSet == BuiltInSpriteSet.Ink;
            effect.Engine.BrightBackdrop = brightBackdrop &&
                                           spriteSet != BuiltInSpriteSet.None &&
                                           spriteSet != BuiltInSpriteSet.Ink;

            bool inside = hasCursor &&
                          cursorX >= effect.Info.Left &&
                          cursorX < effect.Info.Left + effect.Info.Width &&
                          cursorY >= effect.Info.Top &&
                          cursorY < effect.Info.Top + effect.Info.Height;

            CursorInfo local = inside
                ? new CursorInfo(
                    true,
                    (cursorX - effect.Info.Left) / effect.Scale,
                    (cursorY - effect.Info.Top) / effect.Scale)
                : default;

            effect.Engine.Update(dt, _settings, effect.WidthDip, effect.HeightDip, local);
            if (effect.PreviousEngine != null && effect.PreviousSettings != null)
                effect.PreviousEngine.Update(dt, effect.PreviousSettings, effect.WidthDip, effect.HeightDip, default);
        }

        if (hasCursor)
        {
            PollClicks(cursorX, cursorY);
        }

        ApplyAudioPulse();

        List<EffectLayer> layers = BuildLayers();
        if (_compositor != null)
        {
            try
            {
                _compositor.Render(layers);
            }
            catch (Exception ex)
            {
                Log.Write(ex);
                HandleCompositorFailure();
                return;
            }
        }
        else if (_window != null)
        {
            _window.Canvas.RenderFrame(layers);
        }

        _frameCounter++;
        _lastRenderedAt = Now;
        double fpsElapsed = _lastRenderedAt - _fpsWindowStart;
        if (fpsElapsed >= 1.0)
        {
            ActualFps = _frameCounter / fpsElapsed;
            _frameCounter = 0;
            _fpsWindowStart = _lastRenderedAt;
        }
    }

    private double _lastCompositorFailure;

    private void HandleCompositorFailure()
    {
        // 短时间内连续失败时直接落到覆盖层,避免反复重建 DirectComposition。
        bool repeated = Now - _lastCompositorFailure < 5;
        _lastCompositorFailure = Now;
        if (!repeated)
        {
            BuildWindow();
            return;
        }

        var compositor = _compositor;
        _compositor = null;
        try
        {
            compositor?.Dispose();
        }
        catch
        {
            // 忽略
        }

        _fallbackOverlay = true;
        if (_window == null)
        {
            try
            {
                _window = CreateOverlayWindow();
            }
            catch (Exception ex)
            {
                Log.Write(ex);
                _window = null;
            }
        }

        ShowNotification("桌面层异常", "DirectComposition 桌面层渲染失败，已临时切换到覆盖层。", NotificationCardMode.Acknowledge);
        UpdateVisibility();
    }

    private List<EffectLayer> BuildLayers()
    {
        var layers = new List<EffectLayer>(_monitorEffects.Count);
        if (_monitorEffects.Count == 0) return layers;

        IntPtr hwnd = _compositor?.Handle ?? _window?.Handle ?? IntPtr.Zero;
        int originX = 0;
        int originY = 0;
        if (hwnd != IntPtr.Zero && NativeMethods.GetWindowRect(hwnd, out RECT rect))
        {
            originX = rect.Left;
            originY = rect.Top;
        }

        GetTimeMood(out double tintR, out double tintG, out double tintB, out double opacityMultiplier);
        ApplyWallpaperTint(ref tintR, ref tintG, ref tintB);

        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            if (!effect.Enabled) continue;

            double wallpaperOpacity = ComputeWallpaperOpacity(effect.Engine.Theme, _wallpaperInfo);
            double progress = Math.Clamp((Now - effect.TransitionStart) / .8, 0, 1);
            double fade = progress * progress * (3 - 2 * progress);
            if (effect.PreviousEngine != null && effect.PreviousSettings != null)
            {
                if (progress < 1)
                {
                    AppSettings previous = effect.PreviousSettings;
                    layers.Add(new EffectLayer(effect.PreviousEngine, previous,
                        effect.Info.Left - originX, effect.Info.Top - originY, effect.Scale,
                        tintR, tintG, tintB,
                        opacityMultiplier * ComputeWallpaperOpacity(effect.PreviousEngine.Theme, _wallpaperInfo) * (1 - fade),
                        _settings.WallpaperAdaptive && _wallpaperInfo.Valid ? _wallpaperInfo.Luminance : -1,
                        ThemeColorCatalog.Get(previous.Theme, previous.ColorVariantFor(previous.Theme))));
                }
                else
                {
                    effect.PreviousEngine = null;
                    effect.PreviousSettings = null;
                }
            }
            layers.Add(new EffectLayer(
                effect.Engine,
                _settings,
                effect.Info.Left - originX,
                effect.Info.Top - originY,
                effect.Scale,
                tintR,
                tintG,
                tintB,
                opacityMultiplier * wallpaperOpacity * (effect.PreviousEngine != null ? fade : 1),
                _settings.WallpaperAdaptive && _wallpaperInfo.Valid ? _wallpaperInfo.Luminance : -1,
                ThemeColorCatalog.Get(effect.Theme, _settings.ColorVariantFor(effect.Theme))));
        }

        return layers;
    }

    private void ApplyWallpaperTint(ref double r, ref double g, ref double b)
    {
        if (!_settings.WallpaperTintEnabled) return;
        WallpaperInfo info = _wallpaperInfo;
        if (!info.Valid) return;

        int ar = info.AccentR;
        int ag = info.AccentG;
        int ab = info.AccentB;
        int max = Math.Max(ar, Math.Max(ag, ab));
        int min = Math.Min(ar, Math.Min(ag, ab));
        if (max < 20) return;

        double chroma = (max - min) / (double)max;
        if (chroma < 0.08) return;

        // 归一化到最大通道=1,只做轻微色相偏移,保持粒子亮度
        double k = Math.Clamp(0.20 + chroma * 0.30, 0.20, 0.40);
        r *= 1.0 - k * (1.0 - ar / (double)max);
        g *= 1.0 - k * (1.0 - ag / (double)max);
        b *= 1.0 - k * (1.0 - ab / (double)max);
    }

    private void GetTimeMood(out double r, out double g, out double b, out double opacity)
    {
        r = g = b = opacity = 1.0;
        if (_focusActive)
        {
            // 专注模式:偏暖色调并稍微降低存在感
            r = 1.0; g = 0.95; b = 0.88; opacity = 0.90;
            return;
        }

        if (!_settings.TimeMood) return;

        int hour = DateTime.Now.Hour;
        if (hour >= 5 && hour < 8)
        {
            r = 1.0; g = 0.98; b = 0.93;
        }
        else if (hour >= 8 && hour < 17)
        {
            // 白天保持原色
        }
        else if (hour >= 17 && hour < 20)
        {
            r = 1.0; g = 0.92; b = 0.78;
        }
        else if (hour >= 20)
        {
            r = 0.82; g = 0.88; b = 1.0; opacity = 0.88;
        }
        else
        {
            r = 0.72; g = 0.80; b = 1.0; opacity = 0.78;
        }
    }

    /// <summary>更新天气数据并刷新桌面天气浮窗。</summary>
    public void UpdateWeatherReport(WeatherReport? report)
    {
        _weatherReport = report;
        _petWeather = report == null
            ? CatPetWeather.None
            : WeatherThemeScene.Categorize(report.Now.Text) switch
            {
                WeatherThemeScene.SceneCategory.Rain => CatPetWeather.Rain,
                WeatherThemeScene.SceneCategory.Thunder => CatPetWeather.Thunder,
                WeatherThemeScene.SceneCategory.Snow => CatPetWeather.Snow,
                _ => CatPetWeather.None,
            };
        _catPetWindow?.SetWeather(_petWeather);
        UpdateWeatherWindow();
        ApplyWeatherThemeIfNeeded(force: false);
    }

    /// <summary>重新应用天气联动主题(设置开关变化时调用)。</summary>
    public void RefreshWeatherTheme()
    {
        _weatherSceneKey = string.Empty;
        ApplyWeatherThemeIfNeeded(force: true);
    }

    /// <summary>重新检查智能时段主题(设置变化时调用)。</summary>
    public void RefreshTimeTheme()
    {
        _lastTimeThemeSlot = -1;
        CheckTimeTheme();
    }

    private void CheckTimeTheme()
    {
        if (!_settings.TimeThemeEnabled ||
            _settings.ThemeRotationEnabled ||
            _settings.ScenePreset != ScenePreset.None ||
            _focusActive ||
            IsFestivalThemeActiveToday() ||
            (_settings.WeatherThemeEnabled && _weatherReport != null))
        {
            _lastTimeThemeSlot = -1;
            return;
        }

        int hour = DateTime.Now.Hour;
        int slot = hour >= 5 && hour < 9 ? 0
            : hour >= 9 && hour < 17 ? 1
            : hour >= 17 && hour < 20 ? 2
            : 3;
        if (slot == _lastTimeThemeSlot) return;
        _lastTimeThemeSlot = slot;

        ThemeKind target = slot switch
        {
            0 => _settings.TimeThemeMorning,
            1 => _settings.TimeThemeDay,
            2 => _settings.TimeThemeEvening,
            _ => _settings.TimeThemeNight,
        };
        if (!Enum.IsDefined(typeof(ThemeKind), target) || target == _settings.Theme) return;

        SwitchTheme(target);
        _settingsWindow?.RefreshFromSettings();
    }

    /// <summary>开始专注模式:套用「专注」场景(星旋)并开始倒计时。</summary>
    public void StartFocusSession()
    {
        if (_disposed || _focusActive) return;

        int minutes = _settings.FocusMinutes is 15 or 25 or 45 or 60 ? _settings.FocusMinutes : 25;
        _focusPrevPreset = _settings.ScenePreset;
        _focusSnapshot = CaptureSceneDefinition();
        _focusEndUtc = DateTime.UtcNow.AddMinutes(minutes);
        _focusActive = true;

        _settings.SaveThemeProfile(_settings.Theme);
        ApplySceneDefinition(GetScenePreset(ScenePreset.Focus), ScenePreset.Focus);
        UpdateAmbientSound();
        _focusTimer.Start();
        SaveNow();
        ShowAppNotification("专注模式", $"已开始 {minutes} 分钟专注，结束后会恢复原来的主题。");
        _settingsWindow?.RefreshFromSettings();
    }

    /// <summary>停止专注模式并恢复之前的主题与参数。</summary>
    public void StopFocusSession(bool celebrate = true)
    {
        if (!_focusActive) return;

        _focusActive = false;
        _focusTimer.Stop();
        if (_focusSnapshot != null)
        {
            ApplySceneDefinition(_focusSnapshot, _focusPrevPreset);
            _focusSnapshot = null;
        }

        UpdateAmbientSound();
        SaveNow();
        _settingsWindow?.RefreshFromSettings();

        if (celebrate)
        {
            ShowAppNotification("专注结束", "时间到，已恢复原来的主题，休息一下吧。");
            CelebrateFocusComplete();
        }
    }

    private void UpdateFocusTimer()
    {
        if (!_focusActive)
        {
            _focusTimer.Stop();
            return;
        }

        if (DateTime.UtcNow >= _focusEndUtc)
        {
            StopFocusSession(true);
        }
    }

    private void CelebrateFocusComplete()
    {
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            if (!effect.Enabled) continue;

            var local = new CursorInfo(true, effect.WidthDip * 0.5, effect.HeightDip * 0.5);
            effect.Engine.SpawnDoubleClickBurst(local, _settings);
            effect.Engine.SpawnRightClickRipple(local, _settings);
            break;
        }
    }

    /// <summary>根据实时天气与昼夜自动切换主题。</summary>
    private void ApplyWeatherThemeIfNeeded(bool force)
    {
        if (!_settings.WeatherThemeEnabled) return;
        if (_settings.ThemeRotationEnabled) return;
        if (_settings.ScenePreset != ScenePreset.None) return;
        if (_weatherReport == null) return;
        if (IsFestivalThemeActiveToday()) return;

        DateTime now = DateTime.Now;
        string text = _weatherReport.Now.Text;
        string key = WeatherThemeScene.GetSceneKey(text, now);
        if (string.IsNullOrEmpty(key)) return;
        if (!force && key == _weatherSceneKey) return;

        _weatherSceneKey = key;
        ThemeKind? target = WeatherThemeScene.Resolve(text, now);
        if (!target.HasValue || _settings.Theme == target.Value) return;

        SwitchTheme(target.Value);
        _settingsWindow?.RefreshFromSettings();
    }

    private bool IsFestivalThemeActiveToday()
    {
        if (!_settings.FestivalMode) return false;
        DateTime today = DateTime.Today;
        if (_settings.FestivalLastDate != today.ToString("yyyy-MM-dd")) return false;
        return TryGetFestival(today, out _, out _);
    }

    /// <summary>重新应用桌面天气浮窗的开关与位置。</summary>
    public void RefreshWeatherWindow() => UpdateWeatherWindow();

    /// <summary>立即刷新任务栏系统监控的显示与位置。</summary>
    public void RefreshSystemMonitor() => UpdateSystemMonitor();

    /// <summary>重新检测刷新率并应用帧率上限。</summary>
    public void RefreshFrameRate() => ApplyPowerProfile();

    private bool _cleanupRunning;

    /// <summary>
    /// 点击任务栏监控小条时执行内存清理。
    /// 先做一次无需管理员权限的工作集回收,再启动管理员助手做系统级深度清理;
    /// 清理完成后在任务栏小条内显示前后对比,不再弹托盘通知。
    /// </summary>
    private async void RequestMemoryCleanup()
    {
        if (_cleanupRunning) return;
        _cleanupRunning = true;

        try
        {
            var before = new SystemMetrics();
            before.Refresh();
            double beforePercent = before.MemoryPercent;
            double beforeUsed = before.UsedGb;
            double totalGb = before.TotalGb;

            _systemMonitorWindow?.ShowCleaning();

            bool helperStarted = false;
            try
            {
                string exe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "Glimmer.exe");
                var startInfo = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = "--memclean-helper",
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden,
                };

                // ShellExecute/runas 放到后台线程,避免阻塞 UI 线程造成特效掉帧。
                Process? process = await Task.Run(() => Process.Start(startInfo));
                if (process != null)
                {
                    helperStarted = true;
                    await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(20));
                }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // UAC 被取消:回退到基础清理。
            }
            catch (TimeoutException)
            {
                // 助手超时不阻塞结果展示。
            }
            catch (Exception ex)
            {
                Log.Write(ex);
            }

            if (!helperStarted)
            {
                try { await Task.Run(() => MemoryCleanup.TrimWorkingSets()); }
                catch { }
            }

            // 清理效果会持续几秒,采样一段时间取最低值作为"清理后"。
            var sampler = new SystemMetrics();
            double bestUsed = double.MaxValue;
            for (int i = 0; i < 20; i++)
            {
                await Task.Delay(350);
                sampler.Refresh();
                if (sampler.TotalGb > 0 && sampler.UsedGb < bestUsed)
                {
                    bestUsed = sampler.UsedGb;
                    totalGb = sampler.TotalGb;
                }
            }

            if (bestUsed == double.MaxValue) bestUsed = beforeUsed;
            double afterPercent = totalGb > 0 ? bestUsed / totalGb * 100.0 : beforePercent;
            double freed = Math.Max(0, beforeUsed - bestUsed);
            _systemMonitorWindow?.ShowCleanupResult(beforePercent, afterPercent, freed);
        }
        catch (Exception ex)
        {
            Log.Write(ex);
            _systemMonitorWindow?.CancelCleanup();
        }
        finally
        {
            _cleanupRunning = false;
        }
    }

    private void UpdateSystemMonitor()
    {
        _tray.SetFps(ActualFps);

        // 全屏应用(游戏/视频)前台时隐藏任务栏小条,避免置顶挡住全屏内容。
        if (WidgetsHidden || !_settings.SystemMonitorEnabled || FullscreenDetector.IsFullscreenActive())
        {
            _systemMonitorWindow?.Hide();
            return;
        }

        _systemMetrics.Refresh();

        if (_systemMonitorWindow == null)
        {
            _systemMonitorWindow = new SystemMonitorWindow();
            _systemMonitorWindow.IsSharedContextMenuOpen = () => _tray.ContextMenuOpen;
            _systemMonitorWindow.CleanupRequested += () =>
                _dispatcher.BeginInvoke(new Action(RequestMemoryCleanup));
            _systemMonitorWindow.ContextMenuRequested += () => _tray.ShowContextMenuAtCursor();
            _systemMonitorWindow.OffsetChanged += offset =>
                _dispatcher.BeginInvoke(new Action(() => OnMonitorOffsetChanged(offset)));
        }

        _systemMonitorWindow.SetHistoryLayout(_settings.MonitorHistoryLayout);
        _systemMonitorWindow.SetHistoryEnabled(_settings.SystemMonitorHistoryEnabled);
        _systemMonitorWindow.ApplySkin(_settings.SystemMonitorSkin);
        _systemMonitorWindow.ApplyScale(_settings.SystemMonitorScale);
        _systemMonitorWindow.SetValues(
            _systemMetrics.CpuPercent,
            _systemMetrics.MemoryPercent,
            _systemMetrics.UsedGb,
            _systemMetrics.TotalGb);

        _systemMonitorWindow.ApplyPosition(_settings.SystemMonitorOffsetX);

        if (!_systemMonitorWindow.IsVisible)
        {
            _systemMonitorWindow.Show();
        }

        _systemMonitorWindow.EnsureTopmost();
    }

    /// <summary>解析倒计时目标日期,支持 yyyy-MM-dd 与 yyyy-MM-dd HH:mm。</summary>
    public static bool TryParseCountdownTarget(string? text, out DateTime target, out bool hasTime)
    {
        target = default;
        hasTime = false;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string t = text.Trim().Replace('/', '-').Replace('T', ' ');
        string[] formats =
        {
            "yyyy-MM-dd HH:mm", "yyyy-M-d H:mm", "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd", "yyyy-M-d",
        };

        if (!DateTime.TryParseExact(t, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out target))
        {
            return false;
        }

        hasTime = t.Contains(':');
        return true;
    }

    /// <summary>立即刷新桌面倒计时挂件(设置变化时调用)。</summary>
    public void RefreshCountdown() => UpdateCountdown();

    /// <summary>解析 HH:mm 格式的关机时间。</summary>
    public static bool TryParseShutdownTime(string? text, out int hour, out int minute)
    {
        hour = 0;
        minute = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string[] parts = text.Trim().Split(':');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], out hour) || hour is < 0 or > 23) return false;
        if (!int.TryParse(parts[1], out minute) || minute is < 0 or > 59) return false;
        return true;
    }

    /// <summary>设置变化后重新检查定时关机(不会重复触发已经过的时间点)。</summary>
    public void RefreshAutoShutdown() => UpdateAutoShutdown();

    /// <summary>重新开始久坐/喝水提醒的计时(设置变化时调用)。</summary>
    public void RefreshReminders() => ResetReminderTimers();

    private void ResetReminderTimers()
    {
        DateTime now = DateTime.UtcNow;
        _nextSedentaryUtc = _settings.SedentaryReminderEnabled
            ? now.AddMinutes(Math.Clamp(_settings.SedentaryIntervalMinutes, 5, 240))
            : default;
        _nextWaterUtc = _settings.WaterReminderEnabled
            ? now.AddMinutes(Math.Clamp(_settings.WaterIntervalMinutes, 5, 240))
            : default;
    }

    private void UpdateReminders()
    {
        if (_disposed) return;
        UpdateCustomReminder();

        DateTime now = DateTime.UtcNow;
        bool sedentaryDue = false;
        bool waterDue = false;

        if (_settings.SedentaryReminderEnabled)
        {
            int minutes = Math.Clamp(_settings.SedentaryIntervalMinutes, 5, 240);
            if (_nextSedentaryUtc == default)
            {
                _nextSedentaryUtc = now.AddMinutes(minutes);
            }
            else if (now >= _nextSedentaryUtc)
            {
                _nextSedentaryUtc = now.AddMinutes(minutes);
                sedentaryDue = true;
            }
        }
        else
        {
            _nextSedentaryUtc = default;
        }

        if (_settings.WaterReminderEnabled)
        {
            int minutes = Math.Clamp(_settings.WaterIntervalMinutes, 5, 240);
            if (_nextWaterUtc == default)
            {
                _nextWaterUtc = now.AddMinutes(minutes);
            }
            else if (now >= _nextWaterUtc)
            {
                _nextWaterUtc = now.AddMinutes(minutes);
                waterDue = true;
            }
        }
        else
        {
            _nextWaterUtc = default;
        }

        if (!sedentaryDue && !waterDue) return;

        if (sedentaryDue && waterDue)
        {
            ShowAppNotification("久坐与喝水提醒", "该起来活动一下，也别忘了喝口水。");
            return;
        }

        if (sedentaryDue)
        {
            ShowAppNotification("久坐提醒", $"已经坐了 {_settings.SedentaryIntervalMinutes} 分钟，起来活动一下、伸个懒腰吧。");
        }

        if (waterDue)
        {
            ShowAppNotification("喝水提醒", "该喝水啦，补充一点水分吧。");
        }
    }

    private void UpdateAutoShutdown()
    {
        if (_disposed) return;

        DateTime now = DateTime.Now;
        DateTime previous = _lastShutdownCheck;
        _lastShutdownCheck = now;

        if (previous == default || !_settings.AutoShutdownEnabled || _shutdownPending) return;
        if (!TryParseShutdownTime(_settings.AutoShutdownTime, out int hour, out int minute)) return;

        // 计算上一次检查之后最近的一个设定时刻(支持跨午夜)
        DateTime occurrence = new(previous.Year, previous.Month, previous.Day, hour, minute, 0);
        if (occurrence <= previous) occurrence = occurrence.AddDays(1);
        if (now < occurrence) return;

        // 休眠/长时间挂起后恢复时,若已错过设定时间较久则不再补触发
        if (now - occurrence > TimeSpan.FromSeconds(60)) return;

        string key = occurrence.ToString("yyyy-MM-dd HH:mm");
        if (_shutdownLastTriggerKey == key) return;
        TriggerAutoShutdown(key);
    }

    private void TriggerAutoShutdown(string key)
    {
        _shutdownLastTriggerKey = key;

        if (!_settings.AutoShutdownRepeatDaily)
        {
            // 仅一次:触发后自动关闭开关,下次启动不会再次生效
            _settings.AutoShutdownEnabled = false;
            SaveNow();
        }

        try
        {
            var psi = new ProcessStartInfo("shutdown.exe")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            psi.ArgumentList.Add("/s");
            psi.ArgumentList.Add("/t");
            psi.ArgumentList.Add("60");
            psi.ArgumentList.Add("/c");
            psi.ArgumentList.Add("拾光桌定时关机:60 秒后关闭电脑");
            Process.Start(psi)?.Dispose();

            _shutdownPending = true;
            _shutdownPendingAt = DateTime.Now.AddSeconds(60);
            ShowNotification("定时关机", "60 秒后关闭电脑,可在 设置 → 定时 中点击「取消关机」。", NotificationCardMode.Acknowledge);
            _tray.ShowBalloon("定时关机", "60 秒后关闭电脑,可在 设置 → 定时 中点击「取消关机」。");
        }
        catch (Exception ex)
        {
            Log.Write(ex);
            ShowNotification("定时关机失败", "无法执行关机命令。", NotificationCardMode.Acknowledge);
            _tray.ShowBalloon("定时关机失败", "无法执行关机命令。");
        }

        _settingsWindow?.RefreshShutdownUi();
    }

    /// <summary>取消已发出、尚在缓冲期内的定时关机。</summary>
    public void CancelPendingShutdown(bool silent = false)
    {
        if (!_shutdownPending) return;

        _shutdownPending = false;
        try
        {
            var psi = new ProcessStartInfo("shutdown.exe")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                WindowStyle = ProcessWindowStyle.Hidden,
            };
            psi.ArgumentList.Add("/a");
            Process.Start(psi)?.Dispose();
        }
        catch (Exception ex)
        {
            Log.Write(ex);
        }

        if (!silent)
        {
            ShowNotification("已取消关机", "定时关机已取消。", NotificationCardMode.Acknowledge);
            _tray.ShowBalloon("已取消关机", "定时关机已取消。");
        }
        _settingsWindow?.RefreshShutdownUi();
    }

    private void UpdateCountdown()
    {
        if (_disposed) return;
        if (WidgetsHidden) { _countdownWindow?.Hide(); return; }

        var entries = new List<(CountdownItem Item, DateTime Target, bool HasTime)>();
        if (_settings.CountdownEnabled)
        {
            List<CountdownItem> items = _settings.Countdowns;
            for (int i = 0; i < items.Count; i++)
            {
                CountdownItem item = items[i];
                if (item == null) continue;
                if (TryParseCountdownTarget(item.Target, out DateTime parsed, out bool parsedHasTime))
                {
                    entries.Add((item, parsed, parsedHasTime));
                }
            }
        }

        if (entries.Count == 0)
        {
            _countdownWindow?.Hide();
            return;
        }

        DateTime now = DateTime.Now;
        int selectedIndex = SelectCountdownEntry(entries, now);
        (CountdownItem selected, DateTime target, bool hasTime) = entries[selectedIndex];

        TimeSpan diff = target - now;
        bool past = diff.TotalSeconds < 0;
        bool isToday = now.Date == target.Date;
        string dateText = hasTime ? target.ToString("yyyy-MM-dd HH:mm") : target.ToString("yyyy-MM-dd");
        string weekday = "星期" + "日一二三四五六"[(int)target.DayOfWeek];
        string itemTitle = string.IsNullOrWhiteSpace(selected.Title) ? "重要日子" : selected.Title;

        string title;
        string value;
        string unit;
        string detail = $"{dateText} · {weekday}";

        if (hasTime && diff.TotalSeconds > 0 && diff.TotalSeconds < 86400)
        {
            title = $"距离 {itemTitle} 还有";
            value = $"{(int)diff.TotalHours:00}:{diff.Minutes:00}:{diff.Seconds:00}";
            unit = string.Empty;
        }
        else if (hasTime && diff.TotalSeconds <= 0 && diff.TotalSeconds > -86400)
        {
            TimeSpan elapsed = -diff;
            title = $"{itemTitle} 已过去";
            value = $"{(int)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
            unit = string.Empty;
        }
        else if (isToday && !hasTime)
        {
            title = itemTitle;
            value = "就是今天";
            unit = string.Empty;
        }
        else
        {
            int days = hasTime
                ? (int)Math.Ceiling(Math.Abs(diff.TotalSeconds) / 86400.0)
                : Math.Abs((target.Date - now.Date).Days);
            if (past)
            {
                title = $"{itemTitle} 已过去";
                value = days.ToString();
                unit = "天";
            }
            else
            {
                title = $"距离 {itemTitle} 还有";
                value = days.ToString();
                unit = "天";
            }
        }

        if (_countdownWindow == null)
        {
            _countdownWindow = new CountdownWindow();
        }

        _countdownWindow.ApplyAppearance(_settings.CountdownSkin, _settings.CountdownOpacity);
        _countdownWindow.ApplyScale(_settings.CountdownScale);
        _countdownWindow.SetContent(title, value, unit, detail, past);
        _countdownWindow.ApplyPosition(_settings.CountdownDesktopX, _settings.CountdownDesktopY);

        if (!_countdownWindow.IsVisible)
        {
            _countdownWindow.Show();
            _countdownWindow.SendToBottom();
        }

        CheckCountdownCelebrations(entries, now);
    }

    private int SelectCountdownEntry(List<(CountdownItem Item, DateTime Target, bool HasTime)> entries, DateTime now)
    {
        if (entries.Count == 1) return 0;

        int cycle = _settings.CountdownCycleSeconds;
        if (cycle > 0)
        {
            long seconds = DateTimeOffset.Now.ToUnixTimeSeconds();
            return (int)((seconds / cycle) % entries.Count);
        }

        // 最近的一个:优先即将到来的最近日子;全部已过去时显示最近刚过去的一个
        int bestUpcomingIndex = 0;
        double bestUpcoming = double.MaxValue;
        bool hasUpcoming = false;
        int bestPastIndex = 0;
        double bestPast = double.MaxValue;

        for (int i = 0; i < entries.Count; i++)
        {
            double seconds = (entries[i].Target - now).TotalSeconds;
            if (seconds >= 0)
            {
                if (seconds < bestUpcoming)
                {
                    bestUpcoming = seconds;
                    bestUpcomingIndex = i;
                    hasUpcoming = true;
                }
            }
            else if (-seconds < bestPast)
            {
                bestPast = -seconds;
                bestPastIndex = i;
            }
        }

        return hasUpcoming ? bestUpcomingIndex : bestPastIndex;
    }

    private void CheckCountdownCelebrations(
        List<(CountdownItem Item, DateTime Target, bool HasTime)> entries, DateTime now)
    {
        bool settingsChanged = false;

        for (int i = 0; i < entries.Count; i++)
        {
            (CountdownItem item, DateTime target, bool hasTime) = entries[i];
            string key = target.ToString(hasTime ? "yyyy-MM-dd HH:mm" : "yyyy-MM-dd");
            bool reached = hasTime
                ? now >= target && now - target < TimeSpan.FromHours(24)
                : now.Date == target.Date;

            if (item.Theme.HasValue && item.ThemeKey != key && reached && _settings.Theme != item.Theme.Value)
            {
                item.ThemeKey = key;
                SwitchTheme(item.Theme.Value);
                settingsChanged = true;
            }

            if (item.Celebrate && item.CelebratedKey != key && reached)
            {
                item.CelebratedKey = key;
                CelebrateCountdown(item.Title);
                settingsChanged = true;
            }
        }

        if (!settingsChanged) return;
        SaveNow();
        _settingsWindow?.RefreshFromSettings();
    }

    private void CelebrateCountdown(string itemTitle)
    {
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            if (!effect.Enabled) continue;

            var local = new CursorInfo(true, effect.WidthDip * 0.5, effect.HeightDip * 0.5);
            effect.Engine.SpawnDoubleClickBurst(local, _settings);
            effect.Engine.SpawnRightClickRipple(local, _settings);
            break;
        }

        string title = string.IsNullOrWhiteSpace(itemTitle) ? "重要日子" : itemTitle;
        ShowNotification("倒计时／纪念日", $"「{title}」到啦!", NotificationCardMode.Snoozable);
        _tray.ShowBalloon("倒计时", $"「{title}」到啦!");
    }

    private void OnGlobalKeyPressed(int vk)
    {
        if (_disposed || !_visible || !_settings.Enabled || !_settings.TypingParticlesEnabled) return;

        // 忽略修饰键、锁定键与系统键
        switch (vk)
        {
            case 0x10: case 0x11: case 0x12: // Shift / Ctrl / Alt
            case 0x5B: case 0x5C:            // Win
            case 0x14: case 0x90: case 0x91: // CapsLock / NumLock / ScrollLock
            case 0xA0: case 0xA1: case 0xA2: case 0xA3: case 0xA4: case 0xA5:
                return;
        }

        // 在拾光桌自己的设置窗口内打字时不触发
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        if (foreground != IntPtr.Zero)
        {
            NativeMethods.GetWindowThreadProcessId(foreground, out uint pid);
            if (pid == (uint)Environment.ProcessId) return;
        }

        double now = Now;
        if (now - _lastTypingParticleTime < 0.025) return;
        _lastTypingParticleTime = now;

        bool hasCursor = NativeMethods.GetCursorPos(out POINT point);
        TypingParticlePosition position = _settings.TypingParticlePosition;

        if (position == TypingParticlePosition.Random)
        {
            int enabledCount = 0;
            for (int i = 0; i < _monitorEffects.Count; i++)
            {
                if (_monitorEffects[i].Enabled) enabledCount++;
            }
            if (enabledCount == 0) return;

            int pick = _typingRng.Next(enabledCount);
            int seen = 0;
            for (int i = 0; i < _monitorEffects.Count; i++)
            {
                MonitorEffect effect = _monitorEffects[i];
                if (!effect.Enabled) continue;
                if (seen++ != pick) continue;
                effect.Engine.SpawnTypingParticlesRandom(_settings);
                return;
            }
            return;
        }

        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            if (!effect.Enabled) continue;

            double x;
            double y;

            if (position == TypingParticlePosition.Cursor)
            {
                if (!hasCursor) continue;
                if (point.X < effect.Info.Left || point.X >= effect.Info.Left + effect.Info.Width ||
                    point.Y < effect.Info.Top || point.Y >= effect.Info.Top + effect.Info.Height)
                {
                    continue;
                }

                x = (point.X - effect.Info.Left) / effect.Scale;
                y = (point.Y - effect.Info.Top) / effect.Scale;
            }
            else
            {
                if (!effect.Info.Primary) continue;
                x = effect.WidthDip * 0.5;
                y = effect.HeightDip - 8;
            }

            effect.Engine.SpawnTypingParticles(x, y, _settings);
            return;
        }
    }

    private void UpdateWeatherWindow()
    {
        bool show = !WidgetsHidden && _activeApplicationRule?.HideWeather != true && _settings.WeatherEnabled && _settings.WeatherOnDesktop && _weatherReport != null;

        if (_settings.WeatherOnTaskbar)
        {
            _weatherWindow?.Hide();
            UpdateTaskbarWeather();
            return;
        }

        _taskbarWeatherWindow?.Hide();
        if (!show)
        {
            _weatherWindow?.Hide();
            return;
        }

        if (_weatherWindow == null)
        {
            _weatherWindow = new WeatherWindow();
        }

        _weatherWindow.SetReport(_weatherReport!, _settings.WeatherWidgetLayout);
        _weatherWindow.SetForecastHoverEnabled(_widgetEditor == null && _settings.WeatherForecastOnHover);
        _weatherWindow.ApplyAppearance(_settings.WeatherDesktopSkin, _settings.WeatherDesktopOpacity);
        _weatherWindow.ApplyScale(_settings.WeatherDesktopScale);
        _weatherWindow.ApplyPosition(_settings.WeatherDesktopX, _settings.WeatherDesktopY);

        if (!_weatherWindow.IsVisible)
        {
            _weatherWindow.Show();
            _weatherWindow.SendToBottom();
        }
    }

    private void UpdateCatPetWindow()
    {
        if (!_settings.CatPetEnabled)
        {
            _catPetWindow?.Close();
            _catPetWindow = null;
            return;
        }

        if (_catPetWindow == null)
        {
            _catPetWindow = new CatPetWindow();
            _catPetWindow.PositionChanged += OnCatPetPositionChanged;
            _catPetWindow.ResetPositionRequested += OnCatPetResetPosition;
            _catPetWindow.StatsChanged += OnCatPetStatsChanged;
            _catPetWindow.SkinChangeRequested += OnCatPetSkinChangeRequested;
        }

        CatPetSkin mainSkin = NormalizePetSkin(_settings.CatPetSkin);
        _catPetWindow.ApplyConfig(_settings.CatPetSize, _settings.CatPetPosition,
            _settings.CatPetShowKeyNames, _settings.LowSpecMode, mainSkin,
            _settings.CatPetCustomPosition, _settings.CatPetCustomLeft, _settings.CatPetCustomTop,
            _settings.UiTheme, _settings.CatPetIntimacy, _settings.CatPetLastFeedUtc, _settings.CatPetLastInteractUtc,
            _settings.CatPetWanderEnabled, _settings.CatPetMoodEnabled, _settings.CatPetPropsEnabled,
            _settings.CatPetOutfitsEnabled, _settings.CatPetIdleActionsEnabled, _settings.CatPetSceneEventsEnabled,
            _settings.CatPetTypingAnimationEnabled);
        _catPetWindow.SetWeather(_petWeather);
    }

    private void OnCatPetStatsChanged(int intimacy, DateTime? lastFeedUtc, DateTime? lastInteractUtc)
    {
        _settings.CatPetIntimacy = intimacy;
        _settings.CatPetLastFeedUtc = lastFeedUtc;
        _settings.CatPetLastInteractUtc = lastInteractUtc;
        ScheduleSave();
    }

    private void OnCatPetSkinChangeRequested(CatPetSkin skin)
    {
        _settings.CatPetSkin = skin;
        UpdateCatPetWindow();
        _settingsWindow?.RefreshFromSettings();
        SaveNow();
    }

    private static CatPetSkin NormalizePetSkin(CatPetSkin skin) =>
        CatPetView.IsCompanionSkin(skin) ? skin : CatPetSkin.CompanionCat;

    private void OnCatPetPositionChanged(double left, double top)
    {
        _settings.CatPetCustomPosition = true;
        _settings.CatPetCustomLeft = left;
        _settings.CatPetCustomTop = top;
        SaveNow();
    }

    private void OnCatPetResetPosition()
    {
        _settings.CatPetCustomPosition = false;
        _settings.CatPetCustomLeft = 0;
        _settings.CatPetCustomTop = 0;
        UpdateCatPetWindow();
        SaveNow();
    }

    private void UpdateTaskbarWeather()
    {
        if (WidgetsHidden || _activeApplicationRule?.HideWeather == true ||
            !_settings.WeatherEnabled || !_settings.WeatherOnDesktop || _weatherReport == null ||
            FullscreenDetector.IsFullscreenActive() || !WeatherWindow.TryGetTaskbar(out var taskbar))
        {
            _taskbarWeatherWindow?.Hide();
            return;
        }

        if (_taskbarWeatherWindow == null)
        {
            _taskbarWeatherWindow = new WeatherWindow(onTaskbar: true);
            _taskbarWeatherWindow.TaskbarOffsetChanged += OnTaskbarWeatherOffsetChanged;
        }

        _taskbarWeatherWindow.SetTaskbarReport(_weatherReport);
        _taskbarWeatherWindow.SetForecastHoverEnabled(_settings.WeatherForecastOnHover && !_tray.ContextMenuOpen);
        _taskbarWeatherWindow.ApplyAppearance(_settings.WeatherDesktopSkin, _settings.WeatherDesktopOpacity);
        if (_taskbarWeatherWindow.IsDraggingTaskbar) return;
        _taskbarWeatherWindow.PlaceOnTaskbar(taskbar, _settings.WeatherTaskbarOffsetX,
            _settings.WeatherTaskbarScale, !_tray.ContextMenuOpen);
    }

    private void OnTaskbarWeatherOffsetChanged(double offset)
    {
        _settings.WeatherTaskbarOffsetX = Math.Clamp(Math.Round(offset), 0, 2000);
        _settingsWindow?.RefreshTaskbarWeatherPosition();
        UpdateTaskbarWeather();
        SaveNow();
    }

    private async Task RefreshWeatherSilentlyAsync()
    {
        if (!_settings.WeatherEnabled) return;
        if (string.IsNullOrWhiteSpace(_settings.WeatherApiKey) ||
            string.IsNullOrWhiteSpace(_settings.WeatherProvince) ||
            string.IsNullOrWhiteSpace(_settings.WeatherCity) ||
            string.IsNullOrWhiteSpace(_settings.WeatherDistrict))
        {
            return;
        }

        try
        {
            WeatherReport report = await WeatherService.FetchAsync(
                _settings.WeatherApiKey,
                _settings.WeatherProvince,
                _settings.WeatherCity,
                _settings.WeatherDistrict,
                CancellationToken.None);

            UpdateWeatherReport(report);
        }
        catch
        {
            // 后台刷新失败时保留上一次的天气
        }
    }

    /// <summary>在每块显示器中央用粒子拼出文字。</summary>
    public void ShowParticleText(string text)
    {
        if (_desktopHidden || _activeApplicationRule?.PauseEffects == true) return;
        if (string.IsNullOrWhiteSpace(text)) return;

        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            if (!effect.Enabled) continue;

            effect.Engine.SpawnText(text, _settings, effect.WidthDip, effect.HeightDip);
        }
    }

    public void ShowSettings()
    {
        if (_disposed) return;
        if (_widgetEditor != null) FinishWidgetEditing(true);
        _quickControl?.Close();

        if (_settingsWindow != null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
                _settingsWindow.WindowState = WindowState.Normal;
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow(this);
        _settingsWindow.Closed += (_, _) =>
        {
            _settingsWindow = null;
            ApplyPowerProfile();
            ScheduleWorkingSetTrim(TimeSpan.FromSeconds(3));
        };
        _settingsWindow.Show();
        _settingsWindow.Activate();
        ApplyPowerProfile();
    }

    public void ApplySettings()
    {
        if (_cursorStyle != null) RefreshCursorStyle();
        // 手动修改任何参数/主题后,场景预设回到"自定义"。
        if (!_applyingScene && _settings.ScenePreset != ScenePreset.None)
        {
            _settings.ScenePreset = ScenePreset.None;
            _settingsWindow?.RefreshScenePresetUi();
        }

        UpdateBuiltinWallpaper();
        UpdateWindowsAccent();

        bool modeChanged = _settings.Mode != _appliedMode;
        bool enabledChanged = _settings.Enabled != _appliedEnabled;
        bool trailChanged = _settings.TrailEnabled != _appliedTrailEnabled;
        bool clickChanged = _settings.ClickEffects != _appliedClickEffects;
        bool customChanged = _settings.UseCustomParticles != _appliedCustomParticles;
        bool musicChanged = _settings.MusicReactive != _appliedMusicReactive;
        bool petChanged = _settings.PetEnabled != _appliedPetEnabled;
        bool lowSpecChanged = _settings.LowSpecMode != _appliedLowSpec;

        _appliedMode = _settings.Mode;
        _appliedEnabled = _settings.Enabled;
        _appliedTrailEnabled = _settings.TrailEnabled;
        _appliedClickEffects = _settings.ClickEffects;
        _appliedCustomParticles = _settings.UseCustomParticles;
        _appliedMusicReactive = _settings.MusicReactive;
        _appliedPetEnabled = _settings.PetEnabled;
        _appliedLowSpec = _settings.LowSpecMode;

        if (customChanged)
        {
            ReloadSprites();
        }

        UpdateMonitorEffects();

        RefreshApplicationRules(force: true);
        UpdateDesktopNotes();
        UpdateCatPetWindow();

        if (musicChanged)
        {
            if (_settings.MusicReactive) _audio.Start();
            else _audio.Stop();
        }

        UpdateScenarios();
        ApplyPowerProfile();

        if (modeChanged || lowSpecChanged)
        {
            BuildWindow();
        }
        else if (enabledChanged || trailChanged || clickChanged || musicChanged || petChanged)
        {
            UpdateVisibility();
        }
        else
        {
            // 显示器配置/主题/密度变化后也要刷新可见性
            UpdateVisibility();
        }

        _tray.SetPaused(!_settings.Enabled || _temporaryPaused);
        _tray.SetCurrentTheme(_settings.Theme);
        _tray.SetIcon(_settings.TrayIcon);
        _tray.SetUiTheme(_settings.UiTheme);
        _tray.SetTemporaryPause(_temporaryPaused);

        // 当前生效的参数始终同步到当前主题,切换主题时再取回对应配置
        _settings.SaveThemeProfile(_settings.Theme);
        ScheduleSave();
    }

    /// <summary>切换主题,并保存/恢复该主题独立的粒子与轨迹参数。</summary>
    public void SwitchTheme(ThemeKind kind)
    {
        if (_settings.Theme == kind) return;

        _settings.SaveThemeProfile(_settings.Theme);
        _settings.Theme = kind;
        _settings.ApplyThemeProfile(kind);
        ApplySettings();
        _tray.SetCurrentTheme(kind);
    }

    public void PlayThemeSurprise()
    {
        foreach (var effect in _monitorEffects)
            if (effect.Enabled) effect.Engine.TriggerSurprise(_settings, effect.WidthDip, effect.HeightDip);
    }

    private sealed record ScenePresetDefinition(
        ThemeKind Theme,
        double SizeScale,
        int Density,
        double Speed,
        double Opacity,
        int Fps,
        bool TrailEnabled,
        double TrailSize,
        double TrailDensity,
        double TrailLife,
        double TrailOpacity,
        bool ClickEffects,
        double ClickBurstSize,
        double ClickBurstCount,
        double ClickBurstSpeed,
        double ClickBurstLife,
        bool MusicReactive,
        bool PetEnabled);

    private static ScenePresetDefinition GetScenePreset(ScenePreset preset) => preset switch
    {
        ScenePreset.Focus => new ScenePresetDefinition(
            ThemeKind.Vortex, 1.6, 140, 0.8, 0.85, 60,
            true, 0.9, 0.8, 1.0, 0.7,
            false, 1, 1, 1, 1,
            false, false),

        ScenePreset.Night => new ScenePresetDefinition(
            ThemeKind.StarTrails, 1.0, 110, 0.8, 0.75, 60,
            true, 0.9, 0.9, 1.2, 0.8,
            true, 1, 1, 1, 1,
            false, false),

        ScenePreset.Party => new ScenePresetDefinition(
            ThemeKind.Fireworks, 1.2, 230, 1.3, 0.95, 120,
            true, 1.2, 1.2, 1.0, 1.0,
            true, 1.5, 1.6, 1.3, 1.2,
            true, false),

        ScenePreset.Rainy => new ScenePresetDefinition(
            ThemeKind.Rain, 1.0, 180, 1.1, 0.85, 60,
            true, 1.0, 1.0, 1.0, 0.9,
            true, 1, 1, 1, 1,
            false, false),

        ScenePreset.Minimal => new ScenePresetDefinition(
            ThemeKind.Starlight, 0.8, 45, 0.7, 0.5, 60,
            false, 0.8, 0.5, 1.0, 0.5,
            false, 1, 1, 1, 1,
            false, false),

        _ => new ScenePresetDefinition(
            ThemeKind.Snow, 1.0, 140, 1.0, 0.9, 60,
            true, 1.0, 1.0, 1.0, 1.0,
            true, 1, 1, 1, 1,
            false, false),
    };

    private ScenePresetDefinition CaptureSceneDefinition() => new(
        _settings.Theme, _settings.SizeScale, _settings.Density, _settings.Speed, _settings.Opacity, _settings.Fps,
        _settings.TrailEnabled, _settings.TrailSize, _settings.TrailDensity, _settings.TrailLife, _settings.TrailOpacity,
        _settings.ClickEffects, _settings.ClickBurstSize, _settings.ClickBurstCount,
        _settings.ClickBurstSpeed, _settings.ClickBurstLife,
        _settings.MusicReactive, _settings.PetEnabled);

    private void ApplySceneDefinition(ScenePresetDefinition p, ScenePreset preset)
    {
        _applyingScene = true;
        try
        {
            _settings.Theme = p.Theme;
            _settings.SizeScale = p.SizeScale;
            _settings.Density = p.Density;
            _settings.Speed = p.Speed;
            _settings.Opacity = p.Opacity;
            _settings.Fps = p.Fps;
            _settings.TrailEnabled = p.TrailEnabled;
            _settings.TrailSize = p.TrailSize;
            _settings.TrailDensity = p.TrailDensity;
            _settings.TrailLife = p.TrailLife;
            _settings.TrailOpacity = p.TrailOpacity;
            _settings.ClickEffects = p.ClickEffects;
            _settings.ClickBurstSize = p.ClickBurstSize;
            _settings.ClickBurstCount = p.ClickBurstCount;
            _settings.ClickBurstSpeed = p.ClickBurstSpeed;
            _settings.ClickBurstLife = p.ClickBurstLife;
            _settings.MusicReactive = p.MusicReactive;
            _settings.PetEnabled = p.PetEnabled;
            _settings.ScenePreset = preset;

            ApplySettings();
        }
        finally
        {
            _applyingScene = false;
        }
    }

    /// <summary>套用一键场景预设(主题 + 粒子 + 轨迹 + 点击 + 帧率)。</summary>
    public void ApplyScenePreset(ScenePreset preset)
    {
        if (preset == ScenePreset.None)
        {
            _settings.ScenePreset = ScenePreset.None;
            SaveNow();
            _settingsWindow?.RefreshScenePresetUi();
            return;
        }

        _settings.SaveThemeProfile(_settings.Theme);
        ApplySceneDefinition(GetScenePreset(preset), preset);
        SaveNow();
        _settingsWindow?.RefreshFromSettings();
    }

    private double CurrentDensityScale()
    {
        double scale = _lowBatteryActive ? 0.35 : _batterySaverActive ? 0.55 : 1.0;
        if (_settings.LowSpecMode) scale = Math.Min(scale, 0.55);
        return scale;
    }

    private void ApplyPowerProfile()
    {
        double density = CurrentDensityScale();
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            _monitorEffects[i].Engine.DensityScale = density;
            _monitorEffects[i].Engine.LowSpecMode = _settings.LowSpecMode;
        }

        // 按用户选择的帧率运行,不再按屏幕刷新率或设置面板状态封顶
        int fps = Math.Clamp(_settings.Fps, 15, 240);
        if (_activeApplicationRule?.FpsLimit is > 0) fps = Math.Min(fps, _activeApplicationRule.FpsLimit);

        if (_lowBatteryActive)
        {
            // 低电量(≤20%):进一步降到 15 帧并降低粒子密度
            fps = Math.Min(fps, 15);
        }
        else if (_batterySaverActive)
        {
            fps = Math.Min(fps, 30);
        }

        if (_settings.LowSpecMode)
        {
            // 低耗能模式:不修改用户选择的帧率,只把实际运行上限压到 60 帧
            fps = Math.Min(fps, 60);
        }

        _effectiveFps = fps;
        StartFrameClock(fps);
        SetHighResolutionTimer(fps > 60);
    }

    /// <summary>
    /// 用多媒体定时器驱动渲染。DispatcherTimer 基于 WM_TIMER,
    /// 实际只有约 30-60Hz,无法稳定跑满 120/240 帧。
    /// </summary>
    private void StartFrameClock(int fps)
    {
        double interval = 1.0 / Math.Max(1, fps);
        if (Math.Abs(interval - _frameInterval) < 1e-9) return;

        StopFrameClock();
        _frameInterval = interval;
        _nextFrameDue = Now;
        _frameTimerCallback = OnFrameTimer;

        // 用 1ms 周期回调 + 精确时间戳累积来调度帧:
        // timeSetEvent 的周期只能是整数毫秒,120 帧若直接用 8ms 会变成 125Hz,
        // 与 120Hz 屏幕产生约每秒 5 次的丢步/跳帧,慢速粒子(飘雪)会明显看出卡顿。
        _frameTimerId = NativeMethods.timeSetEvent(
            1, 1, _frameTimerCallback, IntPtr.Zero, NativeMethods.TIME_PERIODIC);

        if (_frameTimerId == 0)
        {
            // 极端情况下的回退:旧的可变间隔定时器
            _frameTimer.Interval = TimeSpan.FromSeconds(interval);
            _frameTimer.Start();
        }
    }

    private void StopFrameClock()
    {
        _frameInterval = 0;
        _nextFrameDue = 0;

        if (_frameTimerId != 0)
        {
            try { NativeMethods.timeKillEvent(_frameTimerId); } catch { }
            _frameTimerId = 0;
        }

        _frameTimer.Stop();
    }

    private void OnFrameTimer(uint id, uint msg, IntPtr user, IntPtr param1, IntPtr param2)
    {
        if (_disposed || !_visible) return;

        double interval = _frameInterval;
        if (interval <= 0) return;

        double now = Now;
        if (now < _nextFrameDue) return;

        _nextFrameDue += interval;
        if (_nextFrameDue < now - interval)
        {
            // 长时间卡顿后不追帧,直接从当前时刻重新排期
            _nextFrameDue = now + interval;
        }

        if (Interlocked.Exchange(ref _tickQueued, 1) != 0) return;

        try
        {
            // 用 Background 优先级:渲染不能压过鼠标/键盘输入,
            // 否则设置界面拖动、点选时会有明显延迟。
            _dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                Interlocked.Exchange(ref _tickQueued, 0);
                Tick();
            }));
        }
        catch
        {
            Interlocked.Exchange(ref _tickQueued, 0);
        }
    }

    /// <summary>
    /// 高帧率(120/240)下把系统定时器精度提到 1ms,
    /// 否则 DispatcherTimer 实际只能跑到约 64Hz。
    /// </summary>
    private void SetHighResolutionTimer(bool enabled)
    {
        if (_highResolutionTimer == enabled) return;
        _highResolutionTimer = enabled;

        try
        {
            if (enabled) NativeMethods.timeBeginPeriod(1);
            else NativeMethods.timeEndPeriod(1);
        }
        catch
        {
            // 忽略
        }
    }

    private void UpdateScenarios()
    {
        bool night = false;
        if (_settings.NightPauseEnabled &&
            TryParseMinutes(_settings.NightStart, out int start) &&
            TryParseMinutes(_settings.NightEnd, out int end) &&
            start != end)
        {
            int nowMinutes = DateTime.Now.Hour * 60 + DateTime.Now.Minute;
            night = start < end
                ? nowMinutes >= start && nowMinutes < end
                : nowMinutes >= start || nowMinutes < end;
        }

        bool remote = NativeMethods.GetSystemMetrics(NativeMethods.SM_REMOTESESSION) != 0;
        bool sessionPaused = _settings.PauseOnLock && (_sessionLocked || _systemSuspended || remote);

        bool battery = false;
        bool lowBattery = false;
        if (_settings.BatterySaver &&
            NativeMethods.GetSystemPowerStatus(out NativeMethods.SYSTEM_POWER_STATUS power) &&
            power.ACLineStatus == 0)
        {
            battery = true;
            lowBattery = power.BatteryLifePercent != 255 && power.BatteryLifePercent <= 20;
        }

        bool powerChanged = battery != _batterySaverActive || lowBattery != _lowBatteryActive;
        bool visibilityChanged = night != _nightPaused || sessionPaused != _sessionPaused;
        if (!powerChanged && !visibilityChanged) return;

        _nightPaused = night;
        _batterySaverActive = battery;
        _lowBatteryActive = lowBattery;
        _sessionPaused = sessionPaused;
        if (powerChanged) ApplyPowerProfile();
        if (visibilityChanged) UpdateVisibility();
    }

    private void CheckThemeRotation()
    {
        if (!_settings.ThemeRotationEnabled) return;

        List<ThemeKind> themes = _settings.RotationThemes;
        if (themes.Count == 0) return;

        DateTime now = DateTime.UtcNow;
        bool due;
        switch (_settings.RotationInterval)
        {
            case RotationInterval.Launch:
                due = !_rotationInitialized;
                break;
            case RotationInterval.Hourly:
                due = _settings.RotationLastUtc == default ||
                      now - _settings.RotationLastUtc >= TimeSpan.FromHours(1);
                break;
            case RotationInterval.Daily:
                due = _settings.RotationLastUtc == default ||
                      now.ToLocalTime().Date > _settings.RotationLastUtc.ToLocalTime().Date;
                break;
            default:
                due = false;
                break;
        }

        if (!due) return;

        int current = themes.IndexOf(_settings.Theme);
        int next = current >= 0 ? (current + 1) % themes.Count : 0;

        _rotationInitialized = true;
        _settings.RotationIndex = next;
        _settings.RotationLastUtc = now;

        SwitchTheme(themes[next]);
        _settingsWindow?.RefreshFromSettings();
    }

    private static bool TryParseMinutes(string? text, out int minutes)
    {
        minutes = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;

        string[] parts = text.Trim().Split(':');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], out int hour) || hour is < 0 or > 23) return false;
        if (!int.TryParse(parts[1], out int minute) || minute is < 0 or > 59) return false;

        minutes = hour * 60 + minute;
        return true;
    }

    /// <summary>暂停特效一段时间,到时自动恢复。</summary>
    public void PauseFor(TimeSpan duration)
    {
        _temporaryPauseUntil = DateTime.UtcNow + duration;
        UpdateTemporaryPauseState(force: true);
    }

    public void ResumeTemporaryPause()
    {
        _temporaryPauseUntil = DateTime.MinValue;
        UpdateTemporaryPauseState(force: true);
    }

    private void UpdateTemporaryPauseState(bool force = false)
    {
        bool paused = DateTime.UtcNow < _temporaryPauseUntil;
        if (!force && paused == _temporaryPaused) return;

        _temporaryPaused = paused;
        UpdateVisibility();
        _tray.SetTemporaryPause(paused);
    }

    private void ToggleEnabled()
    {
        if (_temporaryPaused)
        {
            ResumeTemporaryPause();
            return;
        }

        _settings.Enabled = !_settings.Enabled;
        _appliedEnabled = _settings.Enabled;
        UpdateVisibility();
        _tray.SetPaused(!_settings.Enabled);
        _settingsWindow?.RefreshFromSettings();
        ScheduleSave();
    }

    private void UpdateVisibility()
    {
        // 至少有一块显示器启用,且任意一种特效开着,窗口才需要可见
        bool anyMonitor = _monitorEffects.Any(effect => effect.Enabled);
        bool musicVisible = _settings.MusicReactive && _audio.IsAvailable;
        _visible = anyMonitor &&
                   (_settings.Enabled || _settings.TrailEnabled || _settings.ClickEffects ||
                    _settings.PetEnabled || musicVisible)
                   && !_fullscreenPaused && !_nightPaused && !_temporaryPaused && !_sessionPaused
                   && !_desktopHidden && _activeApplicationRule?.PauseEffects != true;
        _compositor?.SetVisible(_visible);
        _window?.SetVisible(_visible);
        _tray.SetPaused(!_settings.Enabled || _temporaryPaused);
        _lastTick = Now;
        UpdateAmbientSound();
    }

    private void PollClicks(int cursorX, int cursorY)
    {
        bool left = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) != 0;
        bool right = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_RBUTTON) & 0x8000) != 0;

        bool leftPressed = left && !_leftDown;
        bool rightPressed = right && !_rightDown;

        // 默认左键炸开、右键涟漪;开启"交换左右键特效"后对调。
        bool burstPressed = _settings.SwapClickEffects ? rightPressed : leftPressed;
        bool ripplePressed = _settings.SwapClickEffects ? leftPressed : rightPressed;

        // 主题专属点击互动(气泡戳破、蒲公英吹散、星河点亮、烟花直放)
        if (leftPressed && _settings.Enabled)
        {
            TriggerThemeClickAtCursor(cursorX, cursorY);
        }

        // “点击特效”是总开关:关闭后炸开、双击烟花、右键涟漪都不应再触发。
        if (burstPressed && _settings.ClickEffects)
        {
            double now = Now;
            bool isDouble = now - _lastLeftClickTime <= 0.35 &&
                            Math.Abs(cursorX - _lastClickX) <= 6 &&
                            Math.Abs(cursorY - _lastClickY) <= 6;

            _lastClickX = cursorX;
            _lastClickY = cursorY;
            _lastLeftClickTime = isDouble ? 0 : now;

            if (isDouble && _settings.GestureDoubleClick)
            {
                SpawnGestureAtCursor(cursorX, cursorY, firework: true);
            }
            else
            {
                SpawnClickAtCursor(cursorX, cursorY, 1.0);
            }
        }

        if (ripplePressed && _settings.ClickEffects)
        {
            if (_settings.GestureRightRipple)
            {
                SpawnGestureAtCursor(cursorX, cursorY, firework: false);
            }
            else
            {
                SpawnClickAtCursor(cursorX, cursorY, 1.4);
            }
        }

        _leftDown = left;
        _rightDown = right;

        // 拖拽光带仍然跟随物理左键,不受交换开关影响。
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            effect.Engine.TrailBoost = _settings.GestureDragRibbon && left && effect.Enabled;
            effect.Engine.CursorDown = left && effect.Enabled;
        }
    }

    /// <summary>
    /// 全局滚轮:按住 Ctrl 或 Shift 滚动时调整力度(速度倍率 ±0.1);普通滚动不处理。
    /// </summary>
    private void OnGlobalWheel(int delta)
    {
        if (_disposed || delta == 0 || !_settings.Enabled) return;

        double steps = delta / 120.0;
        bool fine = (NativeMethods.GetAsyncKeyState(NativeMethods.VK_CONTROL) & 0x8000) != 0 ||
                    (NativeMethods.GetAsyncKeyState(NativeMethods.VK_SHIFT) & 0x8000) != 0;
        if (!fine) return;

        _settings.Speed = Math.Clamp(Math.Round(_settings.Speed + steps * 0.1, 2), 0.2, 3.0);

        if (_settings.ScenePreset != ScenePreset.None)
        {
            _settings.ScenePreset = ScenePreset.None;
            _settingsWindow?.RefreshScenePresetUi();
        }

        _settings.SaveThemeProfile(_settings.Theme);
        ScheduleSave();
        _settingsWindow?.RefreshFromSettings();
    }

    private void SpawnGestureAtCursor(int x, int y, bool firework)
    {
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            if (!effect.Enabled) continue;
            if (x < effect.Info.Left || x >= effect.Info.Left + effect.Info.Width ||
                y < effect.Info.Top || y >= effect.Info.Top + effect.Info.Height)
            {
                continue;
            }

            var local = new CursorInfo(
                true,
                (x - effect.Info.Left) / effect.Scale,
                (y - effect.Info.Top) / effect.Scale);

            if (firework)
            {
                effect.Engine.SpawnDoubleClickBurst(local, _settings);
            }
            else
            {
                effect.Engine.SpawnRightClickRipple(local, _settings);
            }

            return;
        }
    }

    private void TriggerThemeClickAtCursor(int x, int y)
    {
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            if (!effect.Enabled) continue;
            if (x < effect.Info.Left || x >= effect.Info.Left + effect.Info.Width ||
                y < effect.Info.Top || y >= effect.Info.Top + effect.Info.Height)
            {
                continue;
            }

            var local = new CursorInfo(
                true,
                (x - effect.Info.Left) / effect.Scale,
                (y - effect.Info.Top) / effect.Scale);
            effect.Engine.HandleThemeClick(local, _settings);
            return;
        }
    }

    private void SpawnClickAtCursor(int x, int y, double strength)
    {
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            MonitorEffect effect = _monitorEffects[i];
            if (!effect.Enabled) continue;
            if (x < effect.Info.Left || x >= effect.Info.Left + effect.Info.Width ||
                y < effect.Info.Top || y >= effect.Info.Top + effect.Info.Height)
            {
                continue;
            }

            var local = new CursorInfo(
                true,
                (x - effect.Info.Left) / effect.Scale,
                (y - effect.Info.Top) / effect.Scale);
            effect.Engine.SpawnClickBurst(local, strength, _settings);
            return;
        }
    }

    private void ApplyAudioPulse()
    {
        bool active = _settings.MusicReactive && _audio.IsAvailable;
        double sensitivity = Math.Clamp(_settings.MusicSensitivity, 0.3, 3.0);
        double bass = active ? Math.Clamp(_audio.BassLevel * sensitivity, 0.0, 1.0) : 0.0;
        double treble = active ? Math.Clamp(_audio.TrebleLevel * sensitivity, 0.0, 1.0) : 0.0;

        // 全主题频谱律动:低音/高频能量驱动所有主题粒子的缩放、亮度与速度
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            if (_monitorEffects[i].Enabled)
            {
                _monitorEffects[i].Engine.SetSpectrum(bass, treble);
            }
        }

        if (!active) return;

        double beat = _audio.ConsumeBeat();
        if (beat <= 0.01) return;

        double strength = beat * sensitivity;
        for (int i = 0; i < _monitorEffects.Count; i++)
        {
            if (_monitorEffects[i].Enabled)
            {
                _monitorEffects[i].Engine.Pulse(strength, _settings);
            }
        }
    }

    private void SetTheme(ThemeKind kind)
    {
        SwitchTheme(kind);
        _settingsWindow?.RefreshFromSettings();
    }

    private void ToggleTemporaryPause()
    {
        if (_temporaryPaused) ResumeTemporaryPause();
        else PauseFor(TimeSpan.FromMinutes(30));
    }

    private void OnMonitorOffsetChanged(double offset)
    {
        _settings.SystemMonitorOffsetX = Math.Clamp(Math.Round(offset), 0, 2000);
        _systemMonitorWindow?.ApplyPosition(_settings.SystemMonitorOffsetX);
        _settingsWindow?.RefreshSystemMonitorPosition();
        SaveNow();
    }

    private void CheckFestival()
    {
        if (!_settings.FestivalMode) return;

        DateTime today = DateTime.Today;
        string key = today.ToString("yyyy-MM-dd");
        if (_settings.FestivalLastDate == key) return;
        if (!TryGetFestival(today, out string name, out ThemeKind theme)) return;

        _settings.FestivalLastDate = key;
        SwitchTheme(theme);
        ShowNotification("节日主题", $"今天是{name}，已切换到「{ThemeCatalog.Get(theme).Name}」。", NotificationCardMode.Snoozable);
        SaveNow();
    }

    private static bool TryGetFestival(DateTime date, out string name, out ThemeKind theme)
    {
        if (Festivals.TryGetValue(date.ToString("yyyy-MM-dd"), out var festival))
        {
            name = festival.Name;
            theme = festival.Theme;
            return true;
        }

        int month = date.Month;
        int day = date.Day;

        if (month == 1 && day == 1) { name = "元旦"; theme = ThemeKind.Fireworks; return true; }
        if (month == 2 && day == 14) { name = "情人节"; theme = ThemeKind.Sakura; return true; }
        if (month == 10 && day >= 1 && day <= 7) { name = "国庆节"; theme = ThemeKind.Fireworks; return true; }
        if (month == 10 && day == 31) { name = "万圣夜"; theme = ThemeKind.Ember; return true; }
        if (month == 12 && (day == 24 || day == 25)) { name = "圣诞节"; theme = ThemeKind.Snow; return true; }
        if (month == 12 && day == 31) { name = "跨年夜"; theme = ThemeKind.Fireworks; return true; }

        name = string.Empty;
        theme = default;
        return false;
    }

    private void Watch()
    {
        if (_disposed) return;
        RefreshApplicationRules();
        UpdateDesktopNotes();
        CheckDesktopNoteReminders();
        RefreshAppNotifications();

        // 超过 1.5 秒没有渲染(暂停/夜间/全屏)时把实际帧率归零
        if (Now - _lastRenderedAt > 1.5)
        {
            ActualFps = 0;
            _frameCounter = 0;
            _fpsWindowStart = Now;
        }

        CheckFestival();
        UpdateScenarios();
        CheckThemeRotation();
        CheckBuiltinWallpaperRotation();
        CheckTimeTheme();
        ApplyWeatherThemeIfNeeded(force: false);
        UpdateTemporaryPauseState();
        UpdateWallpaperAnalysis();
        UpdateWindowsAccent();
        UpdateAmbientSound();

        var monitors = MonitorLayout.GetMonitors();
        if (MonitorLayout.Signature(monitors) != _monitorSignature)
        {
            if (_widgetEditor != null) FinishWidgetEditing(false);
            SynchronizeDisplayLayout(monitors);
            BuildWindow();
            RefreshAfterDisplayChange();
            SaveNow();
            return;
        }

        if (_settings.PauseOnFullscreen)
        {
            // 连续两次(约 4 秒)确认后才切换,避免状态抖动导致闪烁
            bool fullscreen = FullscreenDetector.IsFullscreenActive();
            if (fullscreen)
            {
                _fullscreenTrueHits++;
                _fullscreenFalseHits = 0;
            }
            else
            {
                _fullscreenFalseHits++;
                _fullscreenTrueHits = 0;
            }

            if (!_fullscreenPaused && _fullscreenTrueHits >= 2)
            {
                _fullscreenPaused = true;
                _fullscreenTrueHits = 0;
                UpdateVisibility();
            }
            else if (_fullscreenPaused && _fullscreenFalseHits >= 2)
            {
                _fullscreenPaused = false;
                _fullscreenFalseHits = 0;
                UpdateVisibility();
            }
        }
        else
        {
            _fullscreenTrueHits = 0;
            _fullscreenFalseHits = 0;
            if (_fullscreenPaused)
            {
                _fullscreenPaused = false;
                UpdateVisibility();
            }
        }

        // 全屏游戏/看视频、锁屏或休眠时,让桌宠安静趴下
        bool petQuiet = _fullscreenPaused || _sessionLocked || _systemSuspended ||
                        FullscreenDetector.IsFullscreenActive();
        _catPetWindow?.SetQuiet(petQuiet);

        if (_settings.Mode != DisplayMode.DesktopLayer) return;

        if (DesktopLayer.IsRaisedDesktop())
        {
            if (_compositor != null)
            {
                if (!_compositor.Attached)
                {
                    BuildWindow();
                }
                else
                {
                    _compositor.EnsureDesktopZOrder();
                }

                return;
            }

            // 桌面层初始化失败,当前是覆盖层兜底,定期重试
            _fallbackRetrySeconds += 2;
            if (_fallbackRetrySeconds >= 30)
            {
                _fallbackRetrySeconds = 0;
                BuildWindow();
            }

            return;
        }

        if (_window == null)
        {
            BuildWindow();
            return;
        }

        if (!_fallbackOverlay)
        {
            if (!_window.LayerAttached || !NativeMethods.IsWindow(_window.Handle))
            {
                BuildWindow();
            }
        }
        else
        {
            // Explorer 启动得比程序晚等情况下,定期重试挂载桌面层
            _fallbackRetrySeconds += 2;
            if (_fallbackRetrySeconds >= 30)
            {
                _fallbackRetrySeconds = 0;
                BuildWindow();
            }
        }
    }

    public void ScheduleSave()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    public void SaveNow()
    {
        _saveTimer.Stop();
        if (_widgetEditor == null) RememberCurrentDisplayLayout();
        SettingsStore.Save(_settings);
    }

    private void ScheduleWorkingSetTrim(TimeSpan delay)
    {
        var timer = new DispatcherTimer { Interval = delay };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (_settingsWindow == null) TrimWorkingSet();
        };
        timer.Start();
    }

    private static void TrimWorkingSet()
    {
        try
        {
            using Process process = Process.GetCurrentProcess();
            NativeMethods.EmptyWorkingSet(process.Handle);
        }
        catch
        {
            // 忽略
        }
    }

    public void RequestExit()
    {
        if (_focusActive) StopFocusSession(celebrate: false);
        SaveNow();
        Dispose();
        Application.Current.Shutdown();
    }

    private static double Now => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;

    public void Dispose()
    {
        if (_widgetEditor != null) FinishWidgetEditing(true);
        DisposeQuickTools();
        if (_disposed) return;
        _disposed = true;
        _cursorStyle?.Dispose();
        _cursorHalo?.Close();
        _cursorHalo = null;
        StopAmbientPreview();
        DisposeAppNotifications();
        DisposeDesktopNotes();

        _wallpaperRequest?.Cancel();
        _builtinWallpaper.Restore();
        WaitAccentWorker();
        _windowsAccent.Restore();
        _wallpaperEngine.ResumeOnExit();

        if (_focusActive) StopFocusSession(celebrate: false);
        StopFrameClock();
        _focusTimer.Stop();
        _countdownTimer.Stop();
        _watchTimer.Stop();
        _saveTimer.Stop();
        _trimTimer.Stop();
        _weatherRefreshTimer.Stop();
        _systemMonitorTimer.Stop();
        SetHighResolutionTimer(false);

        _weatherWindow?.Close();
        _weatherWindow = null;
        _taskbarWeatherWindow?.Close();
        _taskbarWeatherWindow = null;

        _countdownWindow?.Close();
        _countdownWindow = null;

        _catPetWindow?.Close();
        _catPetWindow = null;

        try
        {
            Microsoft.Win32.SystemEvents.SessionSwitch -= OnSystemSessionSwitch;
            Microsoft.Win32.SystemEvents.PowerModeChanged -= OnSystemPowerModeChanged;
        }
        catch
        {
            // 忽略
        }

        _systemMonitorWindow?.Close();
        _systemMonitorWindow = null;

        if (_hotkeySource != null)
        {
            try
            {
                int hotkeyCount = Math.Min(ThemeCatalog.Order.Length, 10);
                NativeMethods.UnregisterHotKey(_hotkeySource.Handle, 20);
                NativeMethods.UnregisterHotKey(_hotkeySource.Handle, 21);
                for (int id = 1; id <= 1 + hotkeyCount; id++)
                {
                    NativeMethods.UnregisterHotKey(_hotkeySource.Handle, id);
                }
            }
            catch
            {
                // 忽略
            }

            try
            {
                _hotkeySource.Dispose();
            }
            catch
            {
                // 忽略
            }
        }

        CloseWindow();

        var settingsWindow = _settingsWindow;
        _settingsWindow = null;
        if (settingsWindow != null)
        {
            try
            {
                settingsWindow.Close();
            }
            catch
            {
                // 忽略
            }
        }

        try { _wheelHook?.Dispose(); } catch { }
        try { _keyboardHook?.Dispose(); } catch { }
        _ambientSound.Dispose();
        _audio.Dispose();
        _tray.Dispose();
        SettingsStore.Save(_settings);
    }
}
