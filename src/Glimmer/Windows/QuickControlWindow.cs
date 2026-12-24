using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Glimmer.Engine;
using Glimmer.Services;

namespace Glimmer.Windows;

public sealed class QuickControlWindow : Window
{
    private readonly EffectHost _host;
    private readonly ComboBox _themes = new(), _sounds = new(), _focusLength = new();
    private readonly CheckBox _ambient = new() { Content = "播放环境音" }, _follow = new() { Content = "跟随主题" };
    private readonly Slider _volume = new() { Minimum = 0, Maximum = 100, TickFrequency = 1, IsSnapToTickEnabled = true };
    private readonly TextBlock _status = new(), _volumeText = new();
    private readonly Button _pause = new(), _hide = new(), _focus = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private bool _syncing;
    private string _palette = "";

    public QuickControlWindow(EffectHost host)
    {
        _host = host;
        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/Glimmer;component/Windows/QuickControlStyles.xaml", UriKind.Relative) });
        Title = "拾光桌 · 快捷控制"; Width = 370; SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true;
        FontFamily = new FontFamily("Microsoft YaHei UI"); FontSize = 12;
        var body = new StackPanel();
        var heading = new DockPanel();
        var close = MakeButton("×", Close); DockPanel.SetDock(close, Dock.Right); heading.Children.Add(close);
        heading.Children.Add(new TextBlock { Text = "快捷控制", FontSize = 19, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center });
        body.Children.Add(heading);
        var hint = new TextBlock { Text = "Ctrl+Alt+Q · 单击托盘打开", Margin = new Thickness(0, 3, 0, 14) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush"); body.Children.Add(hint);
        Label(body, "桌面主题");
        _themes.ItemsSource = ThemeCatalog.Order.Select(t => new ThemeChoice(t, ThemeCatalog.Get(t).Name)).ToArray();
        _themes.DisplayMemberPath = "Name"; _themes.SelectedValuePath = "Kind";
        StyleCombo(_themes); body.Children.Add(_themes);
        _themes.SelectionChanged += (_, _) => { if (!_syncing && _themes.SelectedItem is ThemeChoice choice) { host.QuickSetTheme(choice.Kind); Synchronize(); } };
        var actions = new UniformGridRow();
        SetupButton(_pause, () => { host.QuickToggleEffects(); Synchronize(); }); _pause.Margin = new Thickness(0, 0, 4, 0); actions.Children.Add(_pause);
        SetupButton(_hide, () => { host.ToggleDesktopHidden(); Synchronize(); }); _hide.Margin = new Thickness(4, 0, 0, 0); actions.Children.Add(_hide);
        body.Children.Add(actions);
        Label(body, "环境音");
        var soundFlags = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        _ambient.Margin = new Thickness(0, 0, 20, 0); soundFlags.Children.Add(_ambient); soundFlags.Children.Add(_follow); body.Children.Add(soundFlags);
        _ambient.Checked += (_, _) => ApplyAudio(); _ambient.Unchecked += (_, _) => ApplyAudio();
        _follow.Checked += (_, _) => ApplyAudio(); _follow.Unchecked += (_, _) => ApplyAudio();
        _sounds.ItemsSource = Enum.GetValues<AmbientScene>().Where(s => s != AmbientScene.None)
            .Select(s => new SoundChoice(s, AmbientSoundService.SceneName(s))).ToArray();
        _sounds.DisplayMemberPath = "Name"; _sounds.SelectedValuePath = "Scene";
        StyleCombo(_sounds); body.Children.Add(_sounds);
        _sounds.SelectionChanged += (_, _) => ApplyAudio();
        body.Children.Add(_volumeText); _volume.Margin = new Thickness(0, 4, 0, 8); body.Children.Add(_volume);
        _volume.ValueChanged += (_, _) => ApplyAudio();
        _status.TextWrapping = TextWrapping.Wrap; _status.FontSize = 11; _status.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush"); body.Children.Add(_status);
        Label(body, "专注计时");
        _focusLength.ItemsSource = new[] { 15, 25, 45, 60 }; StyleCombo(_focusLength); body.Children.Add(_focusLength);
        _focusLength.SelectionChanged += (_, _) => { if (!_syncing && _focusLength.SelectedItem is int minutes) { host.Settings.FocusMinutes = minutes; host.ScheduleSave(); } };
        SetupButton(_focus, () => { host.QuickToggleFocus(); Synchronize(); }); _focus.Margin = new Thickness(0, 8, 0, 0); body.Children.Add(_focus);
        var bottom = new UniformGridRow();
        bottom.Children.Add(MakeButton("编辑挂件位置", () => { Close(); host.StartWidgetEditing(); }));
        bottom.Children.Add(MakeButton("打开设置", () => { Close(); host.ShowSettings(); })); body.Children.Add(bottom);
        MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 24);
        var border = new Border { Child = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }, CornerRadius = new CornerRadius(15), BorderThickness = new Thickness(1), Padding = new Thickness(18) };
        border.SetResourceReference(Border.BackgroundProperty, "CardBrush"); border.SetResourceReference(Border.BorderBrushProperty, "ChipLineBrush"); Content = border;
        SetResourceReference(ForegroundProperty, "TextBrush");
        Synchronize();
        _timer.Tick += (_, _) => Synchronize();
        Loaded += (_, _) => { Place(); _timer.Start(); };
        Closed += (_, _) => _timer.Stop();
        PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { Close(); e.Handled = true; } };
    }

    private void Label(Panel parent, string text) => parent.Children.Add(new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 7) });
    private void StyleCombo(ComboBox combo)
    {
        combo.Style = (Style)FindResource("QuickCombo");
    }
    private Button MakeButton(string text, Action action) { var button = new Button { Content = text }; SetupButton(button, action); return button; }
    private void SetupButton(Button button, Action action)
    {
        button.Style = DesktopNoteWindow.NoteButtonStyle(); button.Padding = new Thickness(10, 7, 10, 7); button.MinHeight = 33;
        button.SetResourceReference(Control.BackgroundProperty, "ChipBrush"); button.SetResourceReference(Control.ForegroundProperty, "TextBrush"); button.SetResourceReference(Control.BorderBrushProperty, "ChipLineBrush");
        button.Click += (_, _) => action();
    }
    private void ApplyAudio()
    {
        if (_syncing) return;
        _host.QuickSetAudio(_ambient.IsChecked == true, _follow.IsChecked == true,
            _sounds.SelectedItem is SoundChoice choice ? choice.Scene : _host.Settings.AmbientFixedScene, (int)_volume.Value);
        Synchronize();
    }
    public void Synchronize()
    {
        _syncing = true;
        try
        {
            var settings = _host.Settings;
            string theme = settings.UiTheme.ToString();
            if (_palette != theme)
            {
                _palette = theme; var p = UiPaletteCatalog.Get(settings.UiTheme);
                foreach (var item in new[] { ("TextBrush", p.Text), ("SubTextBrush", p.SubText), ("CardBrush", p.Card), ("ChipBrush", p.Chip), ("ChipLineBrush", p.ChipLine), ("AccentBrush", p.Accent), ("ChipHoverBrush", p.ChipHover), ("ChipSelectedBrush", p.ChipSelected) })
                    Resources[item.Item1] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(item.Item2));
            }
            _themes.SelectedValue = settings.Theme;
            _ambient.IsChecked = settings.AmbientSoundEnabled; _follow.IsChecked = settings.AmbientFollowTheme;
            _sounds.SelectedValue = settings.AmbientFixedScene; _sounds.IsEnabled = !settings.AmbientFollowTheme;
            _volume.Value = settings.AmbientVolume; _volumeText.Text = $"音量 {settings.AmbientVolume}%";
            _status.Text = _host.AmbientSoundStatus;
            _pause.Content = settings.Enabled ? "暂停特效" : "恢复特效";
            _hide.Content = _host.DesktopHidden ? "一键恢复" : "一键隐藏";
            _focusLength.SelectedItem = settings.FocusMinutes; _focusLength.IsEnabled = !_host.FocusActive;
            _focus.Content = _host.FocusActive ? $"结束专注 · 剩余 {Math.Max(0, (int)_host.FocusRemaining.TotalMinutes):00}:{Math.Max(0, _host.FocusRemaining.Seconds):00}" : "开始专注";
        }
        finally { _syncing = false; }
    }
    private void Place()
    {
        var work = SystemParameters.WorkArea;
        MaxHeight = Math.Max(300, work.Height - 24);
        Left = Math.Max(work.Left + 12, work.Right - ActualWidth - 16); Top = Math.Max(work.Top + 12, work.Bottom - ActualHeight - 16);
    }
    private sealed record ThemeChoice(ThemeKind Kind, string Name) { public override string ToString() => Name; }
    private sealed record SoundChoice(AmbientScene Scene, string Name) { public override string ToString() => Name; }
    private sealed class UniformGridRow : System.Windows.Controls.Primitives.UniformGrid
    { public UniformGridRow() { Columns = 2; Margin = new Thickness(0, 10, 0, 0); } }
}
