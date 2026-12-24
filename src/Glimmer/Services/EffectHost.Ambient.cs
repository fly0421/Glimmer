using System;
using System.Windows.Threading;

namespace Glimmer.Services;

public sealed partial class EffectHost
{
    private AmbientScene _ambientPreviewScene;
    private DateTime _ambientPreviewUntilUtc;
    private DispatcherTimer? _ambientPreviewTimer;

    public bool AmbientPreviewActive => _ambientPreviewUntilUtc > DateTime.UtcNow;

    private AmbientScene ResolveAmbientScene() => !_settings.AmbientFollowTheme
        ? _settings.AmbientFixedScene
        : _focusActive && _settings.AmbientFocusRain ? AmbientScene.Rain
        : AmbientSoundService.ForTheme(_settings.Theme);

    public void PreviewAmbientSound(AmbientScene scene)
    {
        if (_disposed || !Enum.IsDefined(scene) || scene == AmbientScene.None) return;
        _ambientPreviewScene = scene;
        _ambientPreviewUntilUtc = DateTime.UtcNow.AddSeconds(10);
        if (_ambientPreviewTimer == null)
        {
            _ambientPreviewTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            _ambientPreviewTimer.Tick += (_, _) => StopAmbientPreview();
        }
        _ambientPreviewTimer.Stop();
        _ambientPreviewTimer.Start();
        UpdateAmbientSound();
    }

    public void StopAmbientPreview()
    {
        _ambientPreviewUntilUtc = default;
        _ambientPreviewTimer?.Stop();
        if (!_disposed) UpdateAmbientSound();
    }

    private string? AmbientPauseReason() => WidgetsHidden ? "一键隐藏或锁屏"
        : _fullscreenPaused ? "全屏暂停"
        : _nightPaused ? "夜间暂停"
        : _temporaryPaused ? "临时暂停"
        : _activeApplicationRule?.PauseEffects == true ? "软件规则暂停" : null;

    private void UpdateAmbientSound()
    {
        bool preview = AmbientPreviewActive;
        string? pauseReason = AmbientPauseReason();
        bool enabled = pauseReason == null && (preview ||
            (_settings.Enabled && _settings.AmbientSoundEnabled && _visible));
        string status = !_settings.AmbientSoundEnabled && !preview ? "未启用"
            : "已暂停 · " + (pauseReason ?? "桌面特效未开启或显示器未启用");
        _ambientSound.Update(preview ? _ambientPreviewScene : ResolveAmbientScene(), enabled,
            (float)Math.Clamp(_settings.AmbientVolume / 100.0, 0.0, 1.0), status);
    }

    private string DescribeAmbientSound()
    {
        if (AmbientPreviewActive)
        {
            int seconds = (int)Math.Ceiling((_ambientPreviewUntilUtc - DateTime.UtcNow).TotalSeconds);
            return $"试听 · {_ambientSound.Status} · 剩余 {seconds} 秒";
        }
        if (!_settings.AmbientSoundEnabled) return "未启用 · 可先试听再开启";
        string mode = !_settings.AmbientFollowTheme ? "固定声音"
            : _focusActive && _settings.AmbientFocusRain ? "专注雨声" : "跟随主题";
        return $"{mode} · {_ambientSound.Status}";
    }
}
