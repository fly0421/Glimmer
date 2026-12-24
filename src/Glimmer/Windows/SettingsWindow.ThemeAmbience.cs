using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Glimmer.Models;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private bool _refreshingAmbience;
    private string? _ambienceUiState;
    private static readonly string[] LayoutLabels = { "全屏", "顶部飘落", "左右两侧", "底部聚集", "四角装饰" };

    private void RefreshThemeAmbienceOptions()
    {
        string state = $"{_settings.Theme}/{_settings.Layout}/{_settings.Speed:R}/{_settings.SurprisesEnabled}/{_settings.SurpriseFrequency}/{_settings.Enabled}";
        if (_ambienceUiState == state) return;
        _ambienceUiState = state;
        _refreshingAmbience = true;
        try
        {
            ThemeLayoutOptions.Children.Clear();
            foreach (ThemeLayout layout in Enum.GetValues<ThemeLayout>())
            {
                var button = AmbienceChip(LayoutLabels[(int)layout], _settings.Layout == layout, "ThemeLayout" + layout);
                button.Click += (_, _) => { _settings.Layout = layout; SaveThemeAmbience(); };
                ThemeLayoutOptions.Children.Add(button);
            }
            ThemeSpeedOptions.Children.Clear();
            foreach (var (label, speed) in new[] { ("舒缓", .55), ("自然", 1d), ("灵动", 1.65) })
            {
                var button = AmbienceChip(label, Math.Abs(_settings.Speed - speed) < .001, "ThemeSpeed" + label);
                button.ToolTip = $"流动速度 {speed:0.##}×，不改变粒子密度";
                button.Click += (_, _) => { _settings.Speed = speed; SaveThemeAmbience(); RefreshParticleTrailValues(); };
                ThemeSpeedOptions.Children.Add(button);
            }
            ThemeSpeedValue.Text = $"{_settings.Speed:0.##}×";
            ThemeSurprisesToggle.IsChecked = _settings.SurprisesEnabled;
            ThemeSurpriseOptions.Children.Clear();
            foreach (var (label, frequency, hint) in new[]
            {
                ("稀少", SurpriseFrequency.Rare, "每 90–150 秒"),
                ("适中", SurpriseFrequency.Normal, "每 40–70 秒"),
                ("频繁", SurpriseFrequency.Frequent, "每 18–30 秒"),
            })
            {
                var button = AmbienceChip(label, _settings.SurpriseFrequency == frequency, "ThemeSurprise" + frequency);
                button.ToolTip = hint + "出现一次；暂停特效时停止计时";
                button.IsEnabled = _settings.SurprisesEnabled;
                button.Click += (_, _) => { _settings.SurpriseFrequency = frequency; SaveThemeAmbience(); };
                ThemeSurpriseOptions.Children.Add(button);
            }
            ThemeSurpriseTry.IsEnabled = _settings.SurprisesEnabled && _settings.Enabled;
            string speedLabel = Math.Abs(_settings.Speed - .55) < .001 ? "舒缓" : Math.Abs(_settings.Speed - 1) < .001 ? "自然" : Math.Abs(_settings.Speed - 1.65) < .001 ? "灵动" : "自定义速度";
            ThemeAmbienceSummary.Text = $"布局、速度与随机动画 · {LayoutLabels[(int)_settings.Layout]} / {speedLabel}";
        }
        finally { _refreshingAmbience = false; }
    }

    private Button AmbienceChip(string label, bool selected, string id)
    {
        var button = new Button { Content = label, Padding = new Thickness(9, 5, 9, 5),
            Margin = new Thickness(0, 0, 5, 4), FontSize = 11, FontWeight = selected ? FontWeights.Bold : FontWeights.Normal };
        button.SetResourceReference(FrameworkElement.StyleProperty, "GhostButton");
        button.SetResourceReference(Control.BackgroundProperty, selected ? "ChipSelectedBrush" : "ChipBrush");
        button.SetResourceReference(Control.BorderBrushProperty, selected ? "AccentBrush" : "ChipLineBrush");
        button.SetResourceReference(Control.ForegroundProperty, selected ? "AccentBrush" : "TextBrush");
        System.Windows.Automation.AutomationProperties.SetAutomationId(button, id);
        return button;
    }

    private void SaveThemeAmbience()
    {
        _host.ApplySettings();
        RefreshThemeAmbienceOptions();
    }

    private void ThemeSurprises_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading || _refreshingAmbience) return;
        _settings.SurprisesEnabled = ThemeSurprisesToggle.IsChecked == true;
        SaveThemeAmbience();
    }

    private void ThemeSurpriseTry_Click(object sender, RoutedEventArgs e) => _host.PlayThemeSurprise();
}
