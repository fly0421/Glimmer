using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

public sealed record NoteReminderEntry(string Id, DateTimeOffset DueAt, string Title);

/// <summary>A persistent, non-activating reminder. Only an explicit acknowledgement consumes it.</summary>
public sealed class NoteReminderWindow : Window
{
    private readonly StackPanel _entries = new();
    private bool _closingFromHost;
    public event Action? AcknowledgeRequested;
    public event Action? SnoozeRequested;
    public event Action<string>? OpenNoteRequested;
    public IReadOnlyList<NoteReminderEntry> Entries { get; private set; } = Array.Empty<NoteReminderEntry>();

    public NoteReminderWindow(UiTheme theme)
    {
        Title = "便签到期提醒";
        Width = 360; SizeToContent = SizeToContent.Height; MaxHeight = 520;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        UiPalette palette = UiPaletteCatalog.Get(theme);
        Resources["TextBrush"] = Brush(palette.Text); Resources["AccentBrush"] = Brush(palette.Accent);
        Resources["ChipBrush"] = Brush(palette.Chip); Resources["ChipHoverBrush"] = Brush(palette.ChipHover);
        Resources["ChipLineBrush"] = Brush(palette.ChipLine); Resources["ChipSelectedBrush"] = Brush(palette.ChipSelected);
        Foreground = Brush(palette.Text);
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "便签到期了", FontSize = 17, FontWeight = FontWeights.SemiBold, Foreground = Brush(palette.Accent) });
        panel.Children.Add(new TextBlock { Text = "点击便签标题可打开查看；确认后不再重复提醒。", FontSize = 11, Foreground = Brush(palette.SubText), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12) });
        panel.Children.Add(new ScrollViewer { Content = _entries, MaxHeight = 270, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        var snooze = MakeButton("稍后 5 分钟", palette); snooze.Click += (_, _) => SnoozeRequested?.Invoke();
        var acknowledge = MakeButton("知道了", palette); acknowledge.Background = Brush(palette.ChipSelected); acknowledge.Foreground = Brush(palette.Accent);
        acknowledge.Click += (_, _) => AcknowledgeRequested?.Invoke(); actions.Children.Add(snooze); actions.Children.Add(acknowledge); panel.Children.Add(actions);
        Content = new Border { CornerRadius = new CornerRadius(14), Background = Brush(palette.Card), BorderBrush = Brush(palette.Accent), BorderThickness = new Thickness(1), Padding = new Thickness(18), Child = panel };
        Loaded += (_, _) => PlaceInWorkArea(); SizeChanged += (_, _) => { if (IsVisible) PlaceInWorkArea(); };
        Closing += (_, args) =>
        {
            if (_closingFromHost) return;
            args.Cancel = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => SnoozeRequested?.Invoke()));
        };
    }

    public void UpdateEntries(IReadOnlyList<NoteReminderEntry> entries)
    {
        if (Entries.SequenceEqual(entries)) return;
        Entries = entries.ToArray(); _entries.Children.Clear();
        foreach (var entry in Entries)
        {
            var open = new Button { Content = new TextBlock { Text = entry.Title, TextWrapping = TextWrapping.Wrap, FontSize = 13, FontWeight = FontWeights.SemiBold },
                Style = DesktopNoteWindow.NoteButtonStyle(),
                HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(9, 7, 9, 7), Margin = new Thickness(0, 3, 0, 0),
                Background = (Brush)Resources["ChipBrush"], Foreground = Foreground, BorderThickness = new Thickness(0), ToolTip = "打开这张便签" };
            open.Click += (_, _) => OpenNoteRequested?.Invoke(entry.Id);
            _entries.Children.Add(open);
            _entries.Children.Add(new TextBlock { Text = "提醒时间：" + entry.DueAt.LocalDateTime.ToString("MM-dd HH:mm"), FontSize = 10, Opacity = .7, Margin = new Thickness(9, 2, 0, 5) });
        }
    }

    public void CloseFromHost() { _closingFromHost = true; Close(); }
    private void PlaceInWorkArea()
    {
        Rect area = SystemParameters.WorkArea;
        Left = Math.Max(area.Left, area.Right - ActualWidth - 18);
        Top = Math.Max(area.Top, area.Bottom - ActualHeight - 18);
    }
    private static SolidColorBrush Brush(string hex) => new((Color)ColorConverter.ConvertFromString(hex));
    private static Button MakeButton(string text, UiPalette palette) => new()
    {
        Content = text, Style = DesktopNoteWindow.NoteButtonStyle(), Padding = new Thickness(12, 7, 12, 7), Margin = new Thickness(7, 0, 0, 0),
        Background = Brush(palette.Chip), Foreground = Brush(palette.Text), BorderBrush = Brush(palette.ChipLine), FontSize = 12,
    };
}
