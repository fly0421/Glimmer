using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

public enum NotificationCardMode { Timed, Snoozable, Acknowledge }

/// <summary>Non-activating application notification with configurable dismissal.</summary>
public sealed class NotificationCardWindow : Window
{
    public static readonly TimeSpan DisplayDuration = TimeSpan.FromSeconds(30);
    private readonly DispatcherTimer _timer;
    private readonly TextBlock _countdown;
    private DateTime _deadlineUtc;
    private readonly NotificationCardMode _mode;
    public event Action? PlacementChanged;
    public event Action? SnoozeRequested;

    public NotificationCardWindow(string title, string message, UiTheme theme,
        NotificationCardMode mode = NotificationCardMode.Timed)
    {
        _mode = mode;
        Title = "拾光桌 · " + title;
        Width = 360; SizeToContent = SizeToContent.Height; MaxHeight = 320;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        UiPalette palette = UiPaletteCatalog.Get(theme);
        Foreground = Brush(palette.Text);
        var panel = new StackPanel();
        var heading = new DockPanel();
        var close = new Button { Content = "×", ToolTip = "关闭提醒", Width = 25, Height = 25,
            Style = DesktopNoteWindow.NoteButtonStyle(), Background = Brush(palette.Chip),
            BorderBrush = Brush(palette.ChipLine), Foreground = Brush(palette.SubText), Margin = new Thickness(8, 0, 0, 0) };
        close.Click += (_, _) => Close(); DockPanel.SetDock(close, Dock.Right);
        if (mode == NotificationCardMode.Timed) heading.Children.Add(close);
        heading.Children.Add(new TextBlock { Text = title, FontSize = 16, FontWeight = FontWeights.SemiBold,
            Foreground = Brush(palette.Accent), TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
        panel.Children.Add(heading);
        panel.Children.Add(new ScrollViewer { MaxHeight = 170, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Margin = new Thickness(0, 10, 0, 14),
            Content = new TextBlock { Text = message, FontSize = 12, TextWrapping = TextWrapping.Wrap, LineHeight = 21 } });
        _countdown = new TextBlock { Text = "30 秒后自动关闭", FontSize = 10, Foreground = Brush(palette.SubText), HorizontalAlignment = HorizontalAlignment.Right };
        if (mode == NotificationCardMode.Timed) panel.Children.Add(_countdown);
        else
        {
            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Button ActionButton(string text) => new() { Content = text, MinWidth = 76, Height = 30,
                Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(8, 0, 0, 0),
                Style = DesktopNoteWindow.NoteButtonStyle(), Background = Brush(palette.Chip),
                BorderBrush = Brush(palette.ChipLine), Foreground = Brush(palette.Text) };
            if (mode == NotificationCardMode.Snoozable)
            {
                var snooze = ActionButton("稍后 5 分钟");
                snooze.Click += (_, _) => { SnoozeRequested?.Invoke(); Close(); };
                actions.Children.Add(snooze);
            }
            var acknowledge = ActionButton("知道了");
            acknowledge.Click += (_, _) => Close();
            actions.Children.Add(acknowledge); panel.Children.Add(actions);
        }
        Content = new Border { CornerRadius = new CornerRadius(14), Background = Brush(palette.Card),
            BorderBrush = Brush(palette.Accent), BorderThickness = new Thickness(1), Padding = new Thickness(18), Child = panel };
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => UpdateCountdown(DateTime.UtcNow);
        Loaded += (_, _) =>
        {
            if (_mode == NotificationCardMode.Timed && _deadlineUtc == default)
            { _deadlineUtc = DateTime.UtcNow + DisplayDuration; _timer.Start(); }
            PlacementChanged?.Invoke();
        };
        SizeChanged += (_, _) => PlacementChanged?.Invoke();
        Closed += (_, _) => _timer.Stop();
    }

    private void UpdateCountdown(DateTime nowUtc)
    {
        if (_mode != NotificationCardMode.Timed) return;
        int seconds = (int)Math.Ceiling((_deadlineUtc - nowUtc).TotalSeconds);
        if (seconds <= 0) { Close(); return; }
        _countdown.Text = $"{seconds} 秒后自动关闭";
    }

    public void PlaceAbove(double offset)
    {
        Rect area = SystemParameters.WorkArea;
        Left = Math.Max(area.Left, area.Right - Width - 18);
        Top = Math.Max(area.Top, area.Bottom - ActualHeight - 18 - offset);
    }
    private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
}
