using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using Glimmer.Interop;
using Glimmer.Models;
using Glimmer.Windows;

namespace Glimmer.Services;

public sealed partial class EffectHost
{
    private readonly Dictionary<string, DesktopNoteWindow> _noteWindows = new();
    private bool _desktopHidden;
    private ApplicationRule? _activeApplicationRule;
    private string _applicationRuleState = "";
    private TimeSpan? _wallpaperRotationRemaining;
    private NoteReminderWindow? _noteReminderWindow;
    public bool DesktopHidden => _desktopHidden;
    public bool DesktopHideHotkeyAvailable { get; private set; }
    public string ActiveApplicationRuleName => _activeApplicationRule?.Name is { Length: > 0 } name
        ? name : _activeApplicationRule?.ProcessName ?? (_settings.ApplicationRulesEnabled ? "未匹配软件" : "软件规则已关闭");
    private bool WidgetsHidden => _desktopHidden || _sessionPaused;

    public void ToggleDesktopHidden()
    {
        if (_disposed) return;
        if (_widgetEditor != null) FinishWidgetEditing(true);
        _desktopHidden = !_desktopHidden;
        _tray.SetDesktopHidden(_desktopHidden);
        _tray.CloseContextMenuIfHidden(_desktopHidden);
        RefreshDesktopToolVisibility();
        _settingsWindow?.RefreshDesktopToolsUi();
    }

    private void RefreshDesktopToolVisibility()
    {
        if (WidgetsHidden && _widgetEditor != null) FinishWidgetEditing(true);
        UpdateVisibility();
        UpdateWeatherWindow();
        UpdateSystemMonitor();
        UpdateCountdown();
        UpdateDesktopNotes();
        CheckDesktopNoteReminders();
        RefreshAppNotifications();
    }

    public DesktopNote AddDesktopNote()
    {
        var note = new DesktopNote();
        Rect area = SystemParameters.WorkArea;
        int offset = _settings.DesktopNotes.Count % 6 * 24;
        note.Left = Math.Max(area.Left, area.Right - note.Width - 30 - offset);
        note.Top = Math.Min(Math.Max(area.Top, area.Bottom - note.Height), area.Top + 40 + offset);
        _settings.DesktopNotes.Add(note);
        _settings.DesktopNotesEnabled = true;
        UpdateDesktopNotes();
        ScheduleSave();
        return note;
    }

    public void ShowDesktopNote(DesktopNote note)
    {
        note.Visible = true;
        _settings.DesktopNotesEnabled = true;
        UpdateDesktopNotes();
        if (!_desktopHidden && _noteWindows.TryGetValue(note.Id, out var window) && window.IsVisible)
            window.Activate();
        ScheduleSave();
    }

    public void DeleteDesktopNote(DesktopNote note)
    {
        _settings.DesktopNotes.Remove(note);
        if (_noteWindows.Remove(note.Id, out var window)) window.Close();
        ScheduleSave();
    }

    private void UpdateDesktopNotes()
    {
        bool notesHidden = WidgetsHidden || (_settings.PauseOnFullscreen && FullscreenDetector.IsFullscreenActive());
        foreach (string id in _noteWindows.Keys.Where(id => !_settings.DesktopNotes.Any(n => n.Id == id)).ToArray())
        { _noteWindows[id].Close(); _noteWindows.Remove(id); }
        foreach (var note in _settings.DesktopNotes)
        {
            bool visible = _settings.DesktopNotesEnabled && note.Visible && !notesHidden;
            if (!_noteWindows.TryGetValue(note.Id, out var window))
            {
                if (!visible) continue;
                window = new DesktopNoteWindow(note, ScheduleSave);
                _noteWindows.Add(note.Id, window);
            }
            if (!ReferenceEquals(window.Note, note))
            {
                window.Close(); _noteWindows.Remove(note.Id);
                if (!visible) continue;
                window = new DesktopNoteWindow(note, ScheduleSave); _noteWindows.Add(note.Id, window);
            }
            window.SetPositionLocked(_settings.WidgetPositionsLocked);
            if (visible && !window.IsVisible) window.Show();
            else if (!visible && window.IsVisible) window.Hide();
        }
    }

    private void CheckDesktopNoteReminders()
    {
        // Older builds marked a tray balloon as consumed without an acknowledgement.
        if (_settings.DesktopReminderVersion < 1)
        {
            foreach (var note in _settings.DesktopNotes.Where(n => n.DueAt != null)) note.ReminderShown = false;
            _settings.DesktopReminderVersion = 1; ScheduleSave();
        }
        if (WidgetsHidden) { _noteReminderWindow?.Hide(); return; }
        // Reminders are independent of todo completion, particle pause and note visibility.
        var entries = _settings.DesktopNotes.Where(n => !n.ReminderShown && n.DueAt is DateTimeOffset due && due <= DateTimeOffset.Now)
            .Select(n => new NoteReminderEntry(n.Id, n.DueAt!.Value, string.IsNullOrWhiteSpace(n.Title) ? "未命名便签" : n.Title)).ToArray();
        if (entries.Length == 0) { CloseNoteReminder(); return; }
        if (_noteReminderWindow == null)
        {
            var window = new NoteReminderWindow(_settings.UiTheme);
            window.SizeChanged += (_, _) => ArrangeNotificationCards();
            window.IsVisibleChanged += (_, _) => ArrangeNotificationCards();
            window.AcknowledgeRequested += () => FinishNoteReminder(snooze: false);
            window.SnoozeRequested += () => FinishNoteReminder(snooze: true);
            window.OpenNoteRequested += id =>
            {
                var note = _settings.DesktopNotes.FirstOrDefault(n => n.Id == id);
                if (note != null) ShowDesktopNote(note);
            };
            _noteReminderWindow = window;
        }
        _noteReminderWindow.UpdateEntries(entries);
        if (!_noteReminderWindow.IsVisible) _noteReminderWindow.Show();
    }

    private void FinishNoteReminder(bool snooze)
    {
        if (_noteReminderWindow == null) return;
        foreach (var entry in _noteReminderWindow.Entries)
        {
            var note = _settings.DesktopNotes.FirstOrDefault(n => n.Id == entry.Id && n.DueAt == entry.DueAt);
            if (note == null) continue;
            note.ReminderShown = !snooze;
            if (snooze) note.DueAt = DateTimeOffset.Now.AddMinutes(5);
            if (_noteWindows.TryGetValue(note.Id, out var noteWindow)) noteWindow.RefreshReminderStatus();
        }
        CloseNoteReminder(); ScheduleSave();
        _settingsWindow?.RefreshDesktopToolsUi();
    }

    private void CloseNoteReminder()
    {
        var window = _noteReminderWindow; _noteReminderWindow = null;
        window?.CloseFromHost();
        ArrangeNotificationCards();
    }

    public void RefreshDesktopTools()
    {
        RefreshApplicationRules(force: true);
        UpdateDesktopNotes();
        ScheduleSave();
    }

    private void RefreshApplicationRules(bool force = false)
    {
        string processName = "";
        if (_settings.ApplicationRulesEnabled && _settings.ApplicationRules.Count > 0)
        {
            try
            {
                NativeMethods.GetWindowThreadProcessId(NativeMethods.GetForegroundWindow(), out uint pid);
                using var process = Process.GetProcessById((int)pid);
                processName = process.ProcessName;
            }
            catch { }
        }
        ApplyApplicationRuleForProcess(processName, force);
    }

    private void ApplyApplicationRuleForProcess(string processName, bool force = false)
    {
        var rule = _settings.ApplicationRulesEnabled ? ApplicationRule.Match(_settings.ApplicationRules, processName) : null;
        string state = rule == null ? "" : $"{rule.Id}/{rule.Name}/{rule.ProcessName}/{rule.PauseEffects}/{rule.HideWeather}/{rule.PauseWallpaperRotation}/{rule.FpsLimit}";
        if (!force && state == _applicationRuleState) return;
        bool wasRotationPaused = _activeApplicationRule?.PauseWallpaperRotation == true;
        _activeApplicationRule = rule?.Copy();
        _applicationRuleState = state;
        bool rotationPaused = _activeApplicationRule?.PauseWallpaperRotation == true;
        if (rotationPaused && !wasRotationPaused)
            _wallpaperRotationRemaining = _nextBuiltinWallpaperUtc == DateTime.MinValue
                ? TimeSpan.FromMinutes(30) : TimeSpan.FromTicks(Math.Max(0, (_nextBuiltinWallpaperUtc - DateTime.UtcNow).Ticks));
        else if (!rotationPaused && wasRotationPaused)
        {
            if (_settings.ThemeWallpaperEnabled && _settings.BuiltinWallpaperAutoRotate)
                _nextBuiltinWallpaperUtc = DateTime.UtcNow + (_wallpaperRotationRemaining ?? TimeSpan.FromMinutes(30));
            _wallpaperRotationRemaining = null;
        }
        ApplyPowerProfile();
        UpdateVisibility();
        UpdateWeatherWindow();
        _settingsWindow?.RefreshDesktopToolsUi();
    }

    private void DisposeDesktopNotes()
    {
        CloseNoteReminder();
        foreach (var window in _noteWindows.Values) window.Close();
        _noteWindows.Clear();
    }
}
