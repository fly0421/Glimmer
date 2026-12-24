using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Glimmer.Engine;
using Glimmer.Models;
using Glimmer.Rendering;

namespace Glimmer.Windows;

internal sealed class ThemePreviewWindow : Window
{
    private readonly ParticleEngine _engine = new();
    private readonly AppSettings _settings = new();
    private readonly EffectCanvas _canvas = new();
    private readonly WrapPanel _colors = new();
    private readonly DispatcherTimer _timer;
    private readonly Stopwatch _clock = new();
    private double _lastFrame;
    private bool _warmed;
    public int SelectedVariant { get; private set; }

    public ThemePreviewWindow(Window owner, AppSettings settings, ThemeKind theme)
    {
        Owner = owner;
        Resources.MergedDictionaries.Add(owner.Resources);
        Title = "主题预览 · " + ThemeCatalog.Get(theme).Name;
        Width = 640; Height = 440; MinWidth = 520; MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        SetResourceReference(BackgroundProperty, "WindowBgBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        _settings.CopyFrom(settings);
        _settings.ApplyThemeProfile(theme);
        _settings.Theme = theme;
        _settings.Enabled = true;
        _settings.UseCustomParticles = false;
        _settings.TrailEnabled = false;
        _settings.PetEnabled = false;
        _settings.MusicReactive = false;
        _settings.TimeMood = false;
        // Preserve the density per unit of virtual desktop area in the smaller preview.
        _settings.Density = Math.Clamp((int)Math.Round(_settings.Density * .45), 20, 180);
        SelectedVariant = settings.ColorVariantFor(theme);
        _engine.Reset(theme);
        _engine.LightBackdrop = _engine.Theme.BuiltInSprites == BuiltInSpriteSet.Ink;

        var layout = new Grid { Margin = new Thickness(18) };
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition());
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        layout.Children.Add(new TextBlock { Text = ThemeCatalog.Get(theme).Name + " · 动态预览", FontSize = 17, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 12) });
        var stage = new Border { Background = new SolidColorBrush(Color.FromRgb(16, 23, 37)), CornerRadius = new CornerRadius(12), ClipToBounds = true, Child = _canvas };
        Grid.SetRow(stage, 1); layout.Children.Add(stage);
        _colors.Margin = new Thickness(0, 12, 0, 10);
        Grid.SetRow(_colors, 2); layout.Children.Add(_colors);
        void RefreshColors() => ThemeColorPicker.Populate(_colors, theme, SelectedVariant, SetVariant);
        void SetVariant(int index) { SelectedVariant = index; RefreshColors(); }
        RefreshColors();
        var footer = new DockPanel();
        var actions = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(actions, Dock.Right); footer.Children.Add(actions);
        var cancel = new Button { Content = "关闭", Padding = new Thickness(14, 7, 14, 7), IsCancel = true, Margin = new Thickness(0, 0, 8, 0) };
        cancel.SetResourceReference(StyleProperty, "GhostButton"); actions.Children.Add(cancel);
        var apply = new Button { Content = "应用到桌面", Padding = new Thickness(14, 7, 14, 7) };
        apply.SetResourceReference(StyleProperty, "GhostButton");
        apply.SetResourceReference(Control.BackgroundProperty, "ChipSelectedBrush");
        apply.SetResourceReference(Control.ForegroundProperty, "AccentBrush");
        System.Windows.Automation.AutomationProperties.SetAutomationId(apply, "ApplyThemePreview");
        apply.Click += (_, _) => DialogResult = true;
        actions.Children.Add(apply);
        var surprise = new Button { Content = "预览随机动画", Padding = new Thickness(10, 7, 10, 7), Margin = new Thickness(0, 0, 8, 0) };
        surprise.SetResourceReference(StyleProperty, "GhostButton");
        surprise.Click += (_, _) =>
        {
            _settings.SurprisesEnabled = true;
            _engine.TriggerSurprise(_settings, _canvas.ActualWidth / .55, _canvas.ActualHeight / .55);
        };
        actions.Children.Insert(0, surprise);
        var note = new TextBlock { Text = "缩放预览 · 应用后在桌面完整呈现", FontSize = 10, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        note.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush"); footer.Children.Add(note);
        Grid.SetRow(footer, 3); layout.Children.Add(footer);
        Content = layout;
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1.0 / 30) };
        _timer.Tick += RenderPreview;
        Loaded += (_, _) => { _clock.Start(); _timer.Start(); };
        Closed += (_, _) => { _timer.Stop(); _timer.Tick -= RenderPreview; _clock.Stop(); };
    }

    private void RenderPreview(object? sender, EventArgs e)
    {
        double now = _clock.Elapsed.TotalSeconds, dt = Math.Clamp(now - _lastFrame, .001, .08);
        _lastFrame = now;
        if (!IsActive || WindowState == WindowState.Minimized || _canvas.ActualWidth <= 1 || _canvas.ActualHeight <= 1) return;
        const double scale = .55;
        double width = _canvas.ActualWidth / scale, height = _canvas.ActualHeight / scale;
        if (!_warmed)
        {
            for (int i = 0; i < 20; i++) _engine.Update(.05, _settings, width, height, default);
            _warmed = true;
        }
        _engine.Update(dt, _settings, width, height, default);
        var dpi = VisualTreeHelper.GetDpi(_canvas);
        _canvas.RenderFrame(new[] { new EffectLayer(_engine, _settings, 0, 0, scale * dpi.DpiScaleX,
            1, 1, 1, 1, -1, ThemeColorCatalog.Get(_settings.Theme, SelectedVariant)) });
    }
}
