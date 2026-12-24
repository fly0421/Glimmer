using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Glimmer.Engine;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private ThemeKind? _colorOptionsTheme;
    private int _colorOptionsSelected = -1;

    private void RefreshThemeColorOptions()
    {
        ThemeKind theme = _settings.Theme;
        int selected = _settings.ColorVariantFor(theme);
        if (_colorOptionsTheme == theme && _colorOptionsSelected == selected) return;
        _colorOptionsTheme = theme;
        _colorOptionsSelected = selected;
        ThemeColorPicker.Populate(ThemeColorOptions, theme, selected, index =>
        {
            _settings.ThemeColorVariants[_settings.Theme] = index;
            _host.ApplySettings();
            RefreshThemeColorOptions();
        });
    }

    private void ThemeGallery_PreviewRequested(object? sender, ThemeSelectionEventArgs e)
    {
        var preview = new ThemePreviewWindow(this, _settings, e.Theme);
        if (preview.ShowDialog() != true) return;
        _settings.ThemeColorVariants[e.Theme] = preview.SelectedVariant;
        _host.SwitchTheme(e.Theme);
        _host.ApplySettings();
        RefreshParticleTrailValues();
        UpdateThemeIntensityStatus();
        RefreshBuiltinWallpaperUi();
        UpdateWallpaperHint();
        ThemeGalleryView.SelectTheme(_settings.Theme);
    }
    private void ThemeGallery_FavoriteToggled(ThemeKind theme)
    {
        if (!_settings.FavoriteThemes.Remove(theme)) _settings.FavoriteThemes.Add(theme);
        _host.ScheduleSave();
    }

    private void ThemeIntensity_Click(object sender, RoutedEventArgs e)
    {
        if (_loading || sender is not Button { Tag: string preset }) return;
        (_settings.Density, _settings.SizeScale, _settings.Opacity) = preset switch
        {
            "Light" => (80, 0.8, 0.6),
            "Rich" => (220, 1.15, 1.0),
            "Extreme" => (320, 1.3, 1.0),
            _ => (140, 1.0, 0.9),
        };
        _host.ApplySettings();
        RefreshParticleTrailValues();
        UpdateThemeIntensityStatus();
        _host.SaveNow();
    }

    private void UpdateThemeIntensityStatus()
    {
        RefreshThemeColorOptions();
        RefreshThemeAmbienceOptions();
        string label = (_settings.Density, _settings.SizeScale, _settings.Opacity) switch
        {
            (80, 0.8, 0.6) => "轻盈",
            (140, 1.0, 0.9) => "标准",
            (220, 1.15, 1.0) => "浓郁",
            (320, 1.3, 1.0) => "极致",
            _ => "自定义",
        };
        ThemeIntensityStatus.Text = $"当前：{label} · 按主题记忆";
        ThemeIntensityStatus.ToolTip = $"密度 {_settings.Density} · 大小 {_settings.SizeScale:0.##}× · 不透明度 {_settings.Opacity:P0}；可在粒子页微调。";
        foreach (var button in new[] { ThemeIntensityLight, ThemeIntensityStandard, ThemeIntensityRich, ThemeIntensityExtreme })
        {
            bool selected = button.Content as string == label;
            button.SetResourceReference(Control.BackgroundProperty, selected ? "ChipSelectedBrush" : "ChipBrush");
            button.SetResourceReference(Control.BorderBrushProperty, selected ? "AccentBrush" : "ChipLineBrush");
            button.SetResourceReference(Control.ForegroundProperty, selected ? "AccentBrush" : "TextBrush");
            button.FontWeight = selected ? FontWeights.Bold : FontWeights.Normal;
        }
    }

    private void ThemeGallery_ThemeSelected(object? sender, ThemeSelectionEventArgs e)
    {
        if (_loading) return;
        _host.SwitchTheme(e.Theme);
        RefreshParticleTrailValues();
        UpdateThemeIntensityStatus();
        RefreshBuiltinWallpaperUi();
        UpdateWallpaperHint();
        ThemeGalleryView.SelectTheme(_settings.Theme);
    }

    private void BuildGroupedRotationChips()
    {
        RotationPanel.Children.Clear();
        var style = (Style)FindResource("ChipCheck");
        foreach (ThemeCategoryInfo group in ThemeCategoryCatalog.Groups)
        {
            var title = new TextBlock { Text = group.Symbol + "  " + group.Name, FontSize = 12, Margin = new Thickness(0, 6, 0, 8) };
            title.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            RotationPanel.Children.Add(title);
            var row = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) };
            foreach (ThemeKind kind in ThemeCategoryCatalog.ThemesIn(group.Id))
            {
                var chip = new CheckBox
                {
                    Style = style, Content = ThemeCatalog.Get(kind).Name, Tag = kind,
                    Margin = new Thickness(0, 0, 6, 6), IsChecked = _settings.RotationThemes.Contains(kind),
                };
                chip.Checked += RotationChip_Changed; chip.Unchecked += RotationChip_Changed;
                row.Children.Add(chip);
            }
            RotationPanel.Children.Add(row);
        }
    }
}

