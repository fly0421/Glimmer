using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Glimmer.Models;
using Glimmer.Windows;

namespace Glimmer.Services;

public sealed partial class EffectHost
{
    private WidgetLayoutEditor? _widgetEditor;
    private double _editWeatherX, _editWeatherY, _editCountdownX, _editCountdownY;
    private bool _editPreviousLock;
    private WindowState? _editSettingsWindowState;
    private readonly Dictionary<string, (double? Left, double? Top)> _editNotePositions = new();
    public bool WidgetEditing => _widgetEditor != null;

    public void StartWidgetEditing()
    {
        if (_disposed) return;
        if (_widgetEditor != null) { _widgetEditor.Toolbar.Activate(); return; }
        _quickControl?.Close();
        if (_desktopHidden) ToggleDesktopHidden();
        _editWeatherX = _settings.WeatherDesktopX; _editWeatherY = _settings.WeatherDesktopY;
        _editCountdownX = _settings.CountdownDesktopX; _editCountdownY = _settings.CountdownDesktopY;
        _editPreviousLock = _settings.WidgetPositionsLocked;
        _editNotePositions.Clear();
        foreach (var note in _settings.DesktopNotes) _editNotePositions[note.Id] = (note.Left, note.Top);
        _editSettingsWindowState = _settingsWindow?.WindowState;
        if (_settingsWindow != null) _settingsWindow.WindowState = WindowState.Minimized;
        _weatherWindow?.SetForecastHoverEnabled(false);
        _widgetEditor = new WidgetLayoutEditor(GetEditableWidgets, _settings.UiTheme, FinishWidgetEditing);
    }

    private IReadOnlyList<WidgetEditTarget> GetEditableWidgets()
    {
        var targets = new List<WidgetEditTarget>();
        if (_weatherWindow is { IsVisible: true } weather)
            targets.Add(new WidgetEditTarget("天气", weather, bounds =>
            {
                (_settings.WeatherDesktopX, _settings.WeatherDesktopY) = WidgetPositionFractions(bounds);
                weather.ApplyPosition(_settings.WeatherDesktopX, _settings.WeatherDesktopY);
            }));
        if (_countdownWindow is { IsVisible: true } countdown)
            targets.Add(new WidgetEditTarget("倒计时 / 纪念日", countdown, bounds =>
            {
                (_settings.CountdownDesktopX, _settings.CountdownDesktopY) = WidgetPositionFractions(bounds);
                countdown.ApplyPosition(_settings.CountdownDesktopX, _settings.CountdownDesktopY);
            }));
        foreach (var window in _noteWindows.Values.Where(w => w.IsVisible))
            targets.Add(new WidgetEditTarget(string.IsNullOrWhiteSpace(window.Note.Title) ? "便签" : window.Note.Title, window, bounds =>
            {
                window.Left = bounds.Left; window.Top = bounds.Top;
                window.Note.Left = bounds.Left; window.Note.Top = bounds.Top;
            }));
        return targets;
    }

    private static (double X, double Y) WidgetPositionFractions(Rect bounds)
    {
        var work = SystemParameters.WorkArea;
        return (Math.Clamp((bounds.Left - work.Left) / Math.Max(1, work.Width - bounds.Width), 0, 1),
            Math.Clamp((bounds.Top - work.Top) / Math.Max(1, work.Height - bounds.Height), 0, 1));
    }

    public void FinishWidgetEditing(bool save)
    {
        if (_widgetEditor == null) return;
        var editor = _widgetEditor; _widgetEditor = null; editor.Dispose();
        if (save) _settings.WidgetPositionsLocked = true;
        else
        {
            _settings.WidgetPositionsLocked = _editPreviousLock;
            _settings.WeatherDesktopX = _editWeatherX; _settings.WeatherDesktopY = _editWeatherY;
            _settings.CountdownDesktopX = _editCountdownX; _settings.CountdownDesktopY = _editCountdownY;
            foreach (var note in _settings.DesktopNotes)
            {
                if (!_editNotePositions.TryGetValue(note.Id, out var position)) continue;
                note.Left = position.Left; note.Top = position.Top;
                if (_noteWindows.TryGetValue(note.Id, out var window))
                {
                    if (position.Left is double left) window.Left = left;
                    if (position.Top is double top) window.Top = top;
                }
            }
        }
        _editNotePositions.Clear();
        UpdateWeatherWindow(); UpdateCountdown(); UpdateDesktopNotes(); ScheduleSave();
        if (_settingsWindow != null && _editSettingsWindowState is WindowState state)
        { _settingsWindow.WindowState = state; _settingsWindow.RefreshFromSettings(); }
        _editSettingsWindowState = null;
    }

    private void DisposeQuickTools()
    {
        _quickControl?.Close(); _quickControl = null;
        _widgetEditor?.Dispose(); _widgetEditor = null;
    }
}
