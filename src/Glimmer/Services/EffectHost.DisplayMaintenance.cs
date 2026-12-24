using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Glimmer.Interop;
using Glimmer.Models;

namespace Glimmer.Services;

public sealed partial class EffectHost
{
    private static MonitorConfig CopyMonitor(MonitorConfig monitor) => new()
    {
        DeviceName = monitor.DeviceName,
        Enabled = monitor.Enabled,
        Theme = monitor.Theme,
        DensityScale = monitor.DensityScale,
    };

    private void RememberCurrentDisplayLayout()
    {
        if (!_settings.RememberDisplayLayouts || string.IsNullOrEmpty(_settings.ActiveDisplayLayout)) return;
        var profile = new DisplayLayoutProfile
        {
            Monitors = _settings.Monitors.Select(CopyMonitor).ToList(),
            WeatherX = _settings.WeatherDesktopX,
            WeatherY = _settings.WeatherDesktopY,
            CountdownX = _settings.CountdownDesktopX,
            CountdownY = _settings.CountdownDesktopY,
            MonitorOffset = _settings.SystemMonitorOffsetX,
            WeatherTaskbarOffset = _settings.WeatherTaskbarOffsetX,
        };
        foreach (var note in _settings.DesktopNotes)
            profile.Notes[note.Id] = new NotePlacement(note.Left, note.Top, note.Width, note.Height);
        _settings.DisplayLayouts[_settings.ActiveDisplayLayout] = profile;
    }

    private void SynchronizeDisplayLayout(IReadOnlyList<MonitorInfo> monitors)
    {
        string key = MonitorLayout.Signature(monitors);
        if (!_settings.RememberDisplayLayouts) return;
        string previous = _settings.ActiveDisplayLayout;
        if (previous == key) return;
        RememberCurrentDisplayLayout();
        _settings.ActiveDisplayLayout = key;

        bool hasProfile = _settings.DisplayLayouts.TryGetValue(key, out var profile);
        if (hasProfile && profile != null)
        {
            _settings.Monitors = profile.Monitors.Select(CopyMonitor).ToList();
            _settings.WeatherDesktopX = profile.WeatherX;
            _settings.WeatherDesktopY = profile.WeatherY;
            _settings.CountdownDesktopX = profile.CountdownX;
            _settings.CountdownDesktopY = profile.CountdownY;
            _settings.SystemMonitorOffsetX = profile.MonitorOffset;
            _settings.WeatherTaskbarOffsetX = profile.WeatherTaskbarOffset;
        }
        Rect work = SystemParameters.WorkArea;
        foreach (var note in _settings.DesktopNotes)
        {
            if (profile?.Notes.TryGetValue(note.Id, out var saved) == true)
            {
                note.Left = saved.Left;
                note.Top = saved.Top;
                note.Width = saved.Width;
                note.Height = saved.Height;
            }
            if (monitors.Count == 1 && note.Left is double left && note.Top is double top)
            {
                note.Left = Math.Clamp(left, work.Left, Math.Max(work.Left, work.Right - note.Width));
                note.Top = Math.Clamp(top, work.Top, Math.Max(work.Top, work.Bottom - note.Height));
            }
        }
    }

    public void RefreshDisplayMemory()
    {
        if (_settings.RememberDisplayLayouts)
        {
            _settings.ActiveDisplayLayout = MonitorLayout.Signature(MonitorLayout.GetMonitors());
            RememberCurrentDisplayLayout();
        }
        SaveNow();
    }

    private void RefreshAfterDisplayChange()
    {
        foreach (var window in _noteWindows.Values) window.Close();
        _noteWindows.Clear();
        RefreshDesktopToolVisibility();
        _settingsWindow?.RefreshFromSettings();
    }

    private bool RendererMissing => _compositor == null && (_window == null ||
        _window.Handle == IntPtr.Zero || !NativeMethods.IsWindow(_window.Handle));

    private bool DesktopConnectionLost => _settings.Mode == DisplayMode.DesktopLayer &&
        (_fallbackOverlay || (_compositor != null ? !_compositor.Attached :
            RendererMissing || _window?.LayerAttached != true));

    public string DiagnoseDesktop()
    {
        var reasons = new List<string>();
        if (_desktopHidden) reasons.Add("已开启一键隐藏。");
        if (_sessionPaused) reasons.Add("锁屏、远程会话或休眠触发了暂停。");
        if (_temporaryPaused) reasons.Add("特效处于临时暂停。");
        if (_nightPaused) reasons.Add("当前处于夜间暂停时段。");
        bool fullscreen = FullscreenDetector.IsFullscreenActive();
        if (_settings.PauseOnFullscreen && (fullscreen || _fullscreenPaused)) reasons.Add("全屏应用触发了特效暂停。");
        if (_activeApplicationRule?.PauseEffects == true) reasons.Add($"软件规则「{ActiveApplicationRuleName}」已暂停特效。");
        if (!_monitorEffects.Any(effect => effect.Enabled)) reasons.Add("当前显示器均未启用特效。");
        if (!_settings.Enabled && !_settings.TrailEnabled && !_settings.ClickEffects && !_settings.PetEnabled &&
            !(_settings.MusicReactive && _audio.IsAvailable)) reasons.Add("当前没有开启可显示的特效。");

        if (DesktopConnectionLost)
            reasons.Add(_fallbackOverlay && !RendererMissing ? "桌面层连接失败，当前使用覆盖层。可尝试重新连接。" : "桌面层连接异常。可尝试重新连接。");
        else if (RendererMissing) reasons.Add("渲染窗口不可用。可尝试重新连接。");
        else if (reasons.Count == 0) reasons.Add(_visible ? "特效渲染正常。" : "特效当前不可见。");

        string backend = _compositor != null
            ? $"DirectComposition（{_compositor.AdapterName}）"
            : _fallbackOverlay ? "覆盖层（桌面层失败后的兜底）"
            : _window != null ? "WPF 窗口" : "无";
        bool dwmOn = NativeMethods.DwmIsCompositionEnabled(out bool compositionEnabled) == 0 && compositionEnabled;
        reasons.Add($"渲染后端：{backend}；提升桌面：{(DesktopLayer.IsRaisedDesktop() ? "是" : "否")}；DWM 合成：{(dwmOn ? "开" : "关")}；系统版本：{Environment.OSVersion.Version}。");

        if (_settings.WeatherOnDesktop)
        {
            if (!_settings.WeatherEnabled) reasons.Add("天气挂件的预报服务未启用。");
            else if (_activeApplicationRule?.HideWeather == true) reasons.Add($"软件规则「{ActiveApplicationRuleName}」已隐藏天气。");
            else if (_weatherReport == null) reasons.Add("尚未收到天气数据，请检查地区与天气配置。");
            else if (!WidgetsHidden && _settings.WeatherOnTaskbar && fullscreen) reasons.Add("全屏应用期间隐藏任务栏天气。");
            else if (!WidgetsHidden && _weatherWindow?.IsVisible != true && _taskbarWeatherWindow?.IsVisible != true)
                reasons.Add("天气挂件当前不可见，请检查显示位置与任务栏状态。");
        }
        if (!WidgetsHidden && _settings.SystemMonitorEnabled && fullscreen) reasons.Add("全屏应用期间隐藏任务栏系统监控。");
        return string.Join(Environment.NewLine, reasons);
    }

    internal bool BackupAvailable => !_wallpaperCatalogUpdating && !WidgetEditing;

    internal (string Settings, string WallpaperKey) CaptureBackup()
    {
        SaveNow();
        int index = Math.Clamp(_settings.BuiltinWallpaperIndex, 0, BuiltinWallpaperCatalog.Count - 1);
        return (SettingsStore.ToJson(_settings), BuiltinWallpaperCatalog.Key(index));
    }

    internal void ApplyBackup(AppSettings restored)
    {
        foreach (var window in _noteWindows.Values) window.Close();
        _noteWindows.Clear();

        _settings.CopyFrom(restored);
        _settings.ScenePreset = restored.ScenePreset;
        _settings.WeatherEnabled = restored.WeatherEnabled;
        _settings.WeatherThemeEnabled = restored.WeatherThemeEnabled;
        _settings.WeatherProvince = restored.WeatherProvince;
        _settings.WeatherCity = restored.WeatherCity;
        _settings.WeatherDistrict = restored.WeatherDistrict;
        _settings.WeatherOnDesktop = restored.WeatherOnDesktop;
        _settings.WeatherDesktopX = restored.WeatherDesktopX;
        _settings.WeatherDesktopY = restored.WeatherDesktopY;
        _settings.WeatherDesktopOpacity = restored.WeatherDesktopOpacity;
        _settings.WeatherDesktopScale = restored.WeatherDesktopScale;
        _settings.WeatherDesktopSkin = restored.WeatherDesktopSkin;
        _settings.SystemMonitorEnabled = restored.SystemMonitorEnabled;
        _settings.SystemMonitorHistoryEnabled = restored.SystemMonitorHistoryEnabled;
        _settings.SystemMonitorOffsetX = restored.SystemMonitorOffsetX;
        _settings.SystemMonitorSkin = restored.SystemMonitorSkin;
        _settings.SystemMonitorScale = restored.SystemMonitorScale;
        _settings.WindowWidth = restored.WindowWidth;
        _settings.WindowHeight = restored.WindowHeight;
        _settings.WindowLeft = restored.WindowLeft;
        _settings.WindowTop = restored.WindowTop;
        _settings.WindowPage = restored.WindowPage;
        _settings.RememberDisplayLayouts = restored.RememberDisplayLayouts;
        _settings.ActiveDisplayLayout = restored.ActiveDisplayLayout;
        _settings.DisplayLayouts = restored.DisplayLayouts;

        SynchronizeDisplayLayout(MonitorLayout.GetMonitors());
        _weatherReport = null;
        _petWeather = CatPetWeather.None;
        ApplySettings();
        ReloadSprites();
        RefreshCursorStyle();
        RefreshDesktopToolVisibility();
        UpdateBuiltinWallpaper();
        _settingsWindow?.RebuildLocalWallpaperCards();
        _settingsWindow?.RefreshFromSettings();
        SaveNow();
        if (_settings.WeatherEnabled) _ = RefreshWeatherSilentlyAsync();
    }

    public string ReconnectDesktop()
    {
        BuildWindow();
        RefreshDesktopToolVisibility();
        return DiagnoseDesktop();
    }
}
