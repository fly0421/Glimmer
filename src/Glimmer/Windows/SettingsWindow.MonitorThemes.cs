using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Glimmer.Engine;
using Glimmer.Services;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private sealed record MonitorThemeChoice(ThemeKind? Theme, string Label);

    private static string MonitorThemeButtonLabel(ThemeKind? theme) =>
        $"主题：{(theme is { } kind ? ThemeCatalog.Get(kind).Name : "跟随全局")} ▾";

    private bool TryChooseMonitorTheme(MonitorInfo monitor, ThemeKind? current, out ThemeKind? selected)
    {
        var foreground = (Brush)FindResource("TextBrush");
        var background = (Brush)FindResource("CardBrush");
        var border = (Brush)FindResource("LineBrush");
        var body = new DockPanel { Margin = new Thickness(18) };
        var dialog = new Window
        {
            Title = $"选择主题 · {monitor.DisplayName}",
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 420,
            Height = 490,
            MinWidth = 330,
            MinHeight = 300,
            ShowInTaskbar = false,
            Background = background,
            Foreground = foreground,
            FontFamily = FontFamily,
            Content = body,
        };

        var header = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
        DockPanel.SetDock(header, Dock.Top);
        body.Children.Add(header);
        var globalChoice = new MonitorThemeChoice(null, "跟随全局");
        var global = new Button
        {
            Content = $"跟随全局 · {ThemeCatalog.Get(_settings.Theme).Name}",
            Style = (Style)FindResource("GhostButton"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 10),
        };
        header.Children.Add(global);
        header.Children.Add(new TextBlock { Text = "搜索主题名称或分类", Foreground = foreground, Margin = new Thickness(0, 0, 0, 5) });
        var search = new TextBox
        {
            Padding = new Thickness(8, 5, 8, 5),
            Foreground = foreground,
            Background = (Brush)FindResource("RowBrush"),
            BorderBrush = border,
            CaretBrush = foreground,
        };
        AutomationProperties.SetName(search, "搜索主题名称或分类");
        header.Children.Add(search);

        var footer = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(footer, Dock.Bottom);
        body.Children.Add(footer);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(buttons, Dock.Right);
        footer.Children.Add(buttons);
        var apply = new Button { Content = "应用到此屏", IsDefault = true, Style = (Style)FindResource("GhostButton"), Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "取消", IsCancel = true, Style = (Style)FindResource("GhostButton") };
        buttons.Children.Add(apply);
        buttons.Children.Add(cancel);
        var summary = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)FindResource("SubTextBrush") };
        footer.Children.Add(summary);

        var list = new ListBox
        {
            DisplayMemberPath = nameof(MonitorThemeChoice.Label),
            Background = background,
            Foreground = foreground,
            BorderBrush = border,
        };
        AutomationProperties.SetName(list, "主题列表");
        body.Children.Add(list);

        MonitorThemeChoice? choice = null;
        void Commit(MonitorThemeChoice? value)
        {
            if (value == null) return;
            choice = value;
            dialog.DialogResult = true;
        }

        void Filter()
        {
            var previous = (list.SelectedItem as MonitorThemeChoice)?.Theme ?? current;
            var matches = ThemeCategoryCatalog.Filter(null, search.Text)
                .Select(kind => new MonitorThemeChoice(kind, $"{ThemeCatalog.Get(kind).Name}  ·  {ThemeCategoryCatalog.InfoFor(kind).Name}"))
                .ToArray();
            list.ItemsSource = matches;
            list.SelectedItem = matches.FirstOrDefault(item => item.Theme == previous) ??
                (string.IsNullOrWhiteSpace(search.Text) ? null : matches.FirstOrDefault());
            if (list.SelectedItem is { } item) list.ScrollIntoView(item);
            summary.Text = matches.Length == 0 ? "没有匹配主题" : $"{matches.Length} 款主题";
            apply.IsEnabled = list.SelectedItem != null;
        }

        search.TextChanged += (_, _) => Filter();
        search.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != Key.Down || list.Items.Count == 0) return;
            if (list.SelectedIndex < 0) list.SelectedIndex = 0;
            list.ScrollIntoView(list.SelectedItem);
            list.UpdateLayout();
            (list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem) as ListBoxItem)?.Focus();
            e.Handled = true;
        };
        list.SelectionChanged += (_, _) => apply.IsEnabled = list.SelectedItem != null;
        list.MouseDoubleClick += (_, e) =>
        {
            if (e.OriginalSource is DependencyObject source &&
                ItemsControl.ContainerFromElement(list, source) is ListBoxItem { DataContext: MonitorThemeChoice item })
                Commit(item);
        };
        apply.Click += (_, _) => Commit(list.SelectedItem as MonitorThemeChoice);
        global.Click += (_, _) => Commit(globalChoice);
        Filter();
        dialog.Loaded += (_, _) => search.Focus();
        bool accepted = dialog.ShowDialog() == true && choice != null;
        selected = choice?.Theme;
        return accepted;
    }
}
