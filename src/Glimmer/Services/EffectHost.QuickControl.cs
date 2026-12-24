using System;
using System.Windows;
using Glimmer.Engine;
using Glimmer.Windows;

namespace Glimmer.Services;

public sealed partial class EffectHost
{
    private QuickControlWindow? _quickControl;
    public bool QuickPanelHotkeyAvailable { get; private set; }

    public void ToggleQuickPanel()
    {
        if (_disposed) return;
        if (_quickControl != null) { _quickControl.Close(); return; }
        var panel = new QuickControlWindow(this);
        _quickControl = panel;
        panel.Closed += (_, _) =>
        {
            if (ReferenceEquals(_quickControl, panel)) _quickControl = null;
            if (!_disposed) _settingsWindow?.RefreshFromSettings();
        };
        panel.Show(); panel.Activate();
    }
    public void QuickSetTheme(ThemeKind theme) { SetTheme(theme); _quickControl?.Synchronize(); }
    public void QuickToggleEffects() { ToggleEnabled(); _quickControl?.Synchronize(); }
    public void QuickSetAudio(bool enabled, bool follow, AmbientScene scene, int volume)
    {
        _settings.AmbientSoundEnabled = enabled; _settings.AmbientFollowTheme = follow;
        if (Enum.IsDefined(scene) && scene != AmbientScene.None) _settings.AmbientFixedScene = scene;
        _settings.AmbientVolume = Math.Clamp(volume, 0, 100);
        StopAmbientPreview(); RefreshAmbientSound(); ScheduleSave();
    }
    public void QuickToggleFocus()
    {
        if (FocusActive) StopFocusSession(false); else StartFocusSession();
        _quickControl?.Synchronize();
    }
}
