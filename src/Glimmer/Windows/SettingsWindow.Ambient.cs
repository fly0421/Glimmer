using System.Windows;
using System.Windows.Controls;
using Glimmer.Services;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private void AmbientMode_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.AmbientFollowTheme = sender == AmbientFollowMode;
        _host.StopAmbientPreview();
        UpdateAmbientModeUi();
        UpdateAmbientSoundStatus();
        _host.SaveNow();
    }

    private void AmbientScene_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || AmbientSceneCombo.SelectedIndex < 0) return;
        _settings.AmbientFixedScene = (AmbientScene)(AmbientSceneCombo.SelectedIndex + 1);
        if (_host.AmbientPreviewActive) _host.PreviewAmbientSound(_settings.AmbientFixedScene);
        else _host.RefreshAmbientSound();
        UpdateAmbientSoundStatus();
        _host.SaveNow();
    }

    private void AmbientFocusRain_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.AmbientFocusRain = AmbientFocusRainToggle.IsChecked == true;
        _host.RefreshAmbientSound();
        UpdateAmbientSoundStatus();
        _host.SaveNow();
    }

    private void AmbientPreview_Click(object sender, RoutedEventArgs e)
    {
        if (_host.AmbientPreviewActive) _host.StopAmbientPreview();
        else _host.PreviewAmbientSound(_settings.AmbientFixedScene);
        UpdateAmbientSoundStatus();
    }

    private void UpdateAmbientModeUi()
    {
        AmbientModeHint.Text = _settings.AmbientFollowTheme
            ? "声音随当前主题自动变化，上方选择仅用于试听。"
            : "主题切换时保持所选声音，专注期间也保持不变。";
        AmbientFocusRainToggle.IsEnabled = _settings.AmbientFollowTheme;
    }
}
