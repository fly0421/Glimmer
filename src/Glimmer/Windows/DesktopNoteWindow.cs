using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Glimmer.Models;

namespace Glimmer.Windows;

public sealed class DesktopNoteWindow : Window
{
    public DesktopNote Note { get; }
    private readonly Action _save;
    private readonly StackPanel _tasks = new();
    private readonly Border _paper;
    private readonly TextBlock _dueStatus = new();
    private bool _ready;
    public bool PositionLocked { get; private set; }
    public void SetPositionLocked(bool locked)
    {
        PositionLocked = locked;
        ResizeMode = locked ? ResizeMode.NoResize : ResizeMode.CanResizeWithGrip;
    }
    private static readonly string[] Papers = { "#FFF3CD", "#DEF5E7", "#EAE2FF", "#DDEEFF" };
    private static Style? _noteButtonStyle;

    public DesktopNoteWindow(DesktopNote note, Action save)
    {
        Note = note; _save = save;
        DesktopWidgetStacking.Register(this);
        Title = "便签 · " + note.Title;
        Width = note.Width; Height = note.Height; MinWidth = 260; MinHeight = 260;
        MaxWidth = 700; MaxHeight = 900;
        Topmost = note.Topmost; Opacity = note.Opacity;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.CanResizeWithGrip; ShowInTaskbar = false; ShowActivated = false;
        FontFamily = new FontFamily("Microsoft YaHei UI"); FontSize = 12;
        Foreground = Brush("#293044");
        foreach (string key in new[] { "TextBrush", "SubTextBrush" }) Resources[key] = Foreground;
        Resources["AccentBrush"] = Brush("#7951C9");
        Resources["ChipBrush"] = Brush("#40FFFFFF"); Resources["ChipLineBrush"] = Brush("#20705A8A");
        Resources["ChipHoverBrush"] = Brush("#80FFFFFF"); Resources["ChipSelectedBrush"] = Brush("#609D7DE0");
        Resources["LineBrush"] = Brush("#20705A8A");
        _paper = new Border { CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(1), BorderBrush = Brush("#30705A8A"), Padding = new Thickness(13, 9, 13, 14) };
        SetPaper();
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition());
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var header = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 8), Cursor = Cursors.SizeAll };
        var hide = SmallButton("×", "收起便签，可在挂件页重新打开");
        hide.Click += (_, _) => { Note.Visible = false; Hide(); Changed(); };
        DockPanel.SetDock(hide, Dock.Right); header.Children.Add(hide);
        var pin = new CheckBox { Content = "置顶", IsChecked = note.Topmost, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Cursor = Cursors.Arrow };
        pin.Checked += (_, _) => { Note.Topmost = Topmost = true; Changed(); };
        pin.Unchecked += (_, _) => { Note.Topmost = Topmost = false; Changed(); };
        DockPanel.SetDock(pin, Dock.Right); header.Children.Add(pin);
        header.Children.Add(new TextBlock { Text = "便签 / 待办", FontSize = 10, VerticalAlignment = VerticalAlignment.Center, Opacity = .65 });
        header.MouseLeftButtonDown += (_, e) =>
        {
            if (PositionLocked) return;
            DependencyObject? target = e.OriginalSource as DependencyObject;
            while (target != null && !ReferenceEquals(target, header))
            { if (target is ButtonBase) return; target = VisualTreeHelper.GetParent(target); }
            if (e.LeftButton == MouseButtonState.Pressed) { DragMove(); e.Handled = true; }
        };
        root.Children.Add(header);

        var body = new StackPanel();
        var title = EditBox(note.Title, "便签标题"); title.FontSize = 16; title.FontWeight = FontWeights.SemiBold; title.MaxLength = 120;
        title.TextChanged += (_, _) => { note.Title = title.Text; Title = "便签 · " + note.Title; Changed(); };
        body.Children.Add(title);
        var text = EditBox(note.Text, "便签正文"); text.AcceptsReturn = true; text.TextWrapping = TextWrapping.Wrap;
        text.MinHeight = 62; text.MaxLength = 50000; text.Margin = new Thickness(0, 6, 0, 8);
        text.TextChanged += (_, _) => { note.Text = text.Text; Changed(); };
        body.Children.Add(text);
        body.Children.Add(_tasks); RebuildTasks();
        var addTask = SmallButton("＋ 添加待办", "添加一条可勾选的待办事项"); addTask.HorizontalAlignment = HorizontalAlignment.Left;
        addTask.Click += (_, _) => { note.Tasks.Add(new NoteTask()); RebuildTasks(); Changed(); };
        body.Children.Add(addTask);

        var reminder = new Expander { Header = "到期提醒", Margin = new Thickness(0, 10, 0, 4) };
        var reminderBody = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        DateTime defaultDue = note.DueAt?.LocalDateTime ?? DateTime.Now.AddHours(1);
        var date = new DatePicker { SelectedDate = defaultDue.Date, Width = 134, HorizontalAlignment = HorizontalAlignment.Left };
        var time = EditBox(defaultDue.ToString("HH:mm"), "提醒时间 HH:mm");
        time.Width = 64; time.MaxLength = 5;
        var dateRow = new WrapPanel(); dateRow.Children.Add(date); dateRow.Children.Add(time); reminderBody.Children.Add(dateRow);
        var reminderButtons = new WrapPanel();
        var setDue = SmallButton("保存提醒", "到达所选时间后提醒一次");
        setDue.Click += (_, _) =>
        {
            if (date.SelectedDate is not DateTime day || !TimeSpan.TryParseExact(time.Text.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var clock))
            { _dueStatus.Text = "请选择日期，时间填写为 HH:mm"; return; }
            note.DueAt = new DateTimeOffset(DateTime.SpecifyKind(day.Date + clock, DateTimeKind.Local));
            note.ReminderShown = false; UpdateDueStatus(); Changed();
        };
        reminderButtons.Children.Add(setDue);
        var clearDue = SmallButton("取消提醒", "清除这张便签的提醒");
        clearDue.Click += (_, _) => { note.DueAt = null; note.ReminderShown = false; UpdateDueStatus(); Changed(); };
        reminderButtons.Children.Add(clearDue); reminderBody.Children.Add(reminderButtons);
        reminder.Content = reminderBody; body.Children.Add(reminder);
        _dueStatus.FontSize = 10; _dueStatus.TextWrapping = TextWrapping.Wrap; _dueStatus.Opacity = .7;
        body.Children.Add(_dueStatus); UpdateDueStatus();
        var scroll = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetRow(scroll, 1); root.Children.Add(scroll);

        var footer = new DockPanel { Margin = new Thickness(0, 8, 9, 0) };
        var paper = new ComboBox { Width = 69, FontSize = 10, ItemsSource = new[] { "奶油黄", "薄荷绿", "丁香紫", "晴空蓝" }, SelectedIndex = note.Paper, Margin = new Thickness(0, 0, 8, 0) };
        paper.SelectionChanged += (_, _) => { note.Paper = Math.Max(0, paper.SelectedIndex); SetPaper(); Changed(); };
        footer.Children.Add(paper);
        footer.Children.Add(new TextBlock { Text = "透明度", FontSize = 10, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) });
        var opacity = new Slider { Minimum = 35, Maximum = 100, Value = note.Opacity * 100, VerticalAlignment = VerticalAlignment.Center, ToolTip = "便签透明度" };
        opacity.ValueChanged += (_, _) => { note.Opacity = Opacity = opacity.Value / 100; Changed(); };
        footer.Children.Add(opacity); Grid.SetRow(footer, 2); root.Children.Add(footer);
        _paper.Child = root; Content = _paper;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Rect area = SystemParameters.WorkArea;
        Left = note.Left ?? Math.Max(area.Left, area.Right - Width - 30);
        Top = note.Top ?? area.Top + 40;
        var virtualArea = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        if (!virtualArea.IntersectsWith(new Rect(Left, Top, Width, Height))) { Left = area.Left + 30; Top = area.Top + 40; }
        Loaded += (_, _) => { _ready = true; SaveBounds(); };
        LocationChanged += (_, _) => SaveBounds(); SizeChanged += (_, _) => SaveBounds();
    }

    private static SolidColorBrush Brush(string color) => new((Color)ColorConverter.ConvertFromString(color));
    private void SetPaper() => _paper.Background = Brush(Papers[Math.Clamp(Note.Paper, 0, 3)]);
    private TextBox EditBox(string text, string label)
    {
        var box = new TextBox { Text = text, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Foreground = Foreground, Padding = new Thickness(2, 4, 2, 4), CaretBrush = Foreground };
        System.Windows.Automation.AutomationProperties.SetName(box, label);
        return box;
    }
    internal static Style NoteButtonStyle()
    {
        if (_noteButtonStyle != null) return _noteButtonStyle;
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Button)) { VisualTree = border }));
        var hover = new Trigger { Property = IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(OpacityProperty, .72)); style.Triggers.Add(hover);
        _noteButtonStyle = style; return style;
    }
    private static Button SmallButton(string text, string tooltip) => new() { Content = text, ToolTip = tooltip, Style = NoteButtonStyle(), Padding = new Thickness(6, 4, 6, 4), Margin = new Thickness(0, 0, 4, 0), Background = Brush("#50FFFFFF"), BorderBrush = Brush("#20705A8A"), FontSize = 11, Cursor = Cursors.Hand };
    private void RebuildTasks()
    {
        _tasks.Children.Clear();
        foreach (var item in Note.Tasks)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            var done = new CheckBox { IsChecked = item.Done, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) };
            var remove = SmallButton("×", "删除这条待办"); DockPanel.SetDock(remove, Dock.Right); row.Children.Add(remove);
            row.Children.Add(done);
            var taskText = EditBox(item.Text, "待办内容"); taskText.MaxLength = 1000; taskText.Opacity = item.Done ? .45 : 1;
            done.Checked += (_, _) => { item.Done = true; taskText.Opacity = .45; Changed(); };
            done.Unchecked += (_, _) => { item.Done = false; taskText.Opacity = 1; Changed(); };
            taskText.TextChanged += (_, _) => { item.Text = taskText.Text; Changed(); };
            remove.Click += (_, _) => { Note.Tasks.Remove(item); RebuildTasks(); Changed(); };
            row.Children.Add(taskText); _tasks.Children.Add(row);
        }
    }
    public void RefreshReminderStatus() => UpdateDueStatus();
    private void UpdateDueStatus() => _dueStatus.Text = Note.DueAt is DateTimeOffset due
        ? (Note.ReminderShown ? "已确认提醒：" : due <= DateTimeOffset.Now ? "已到提醒时间：" : "提醒已保存：") + due.LocalDateTime.ToString("MM-dd HH:mm")
        : "未设置提醒";
    private void Changed() { if (_ready) _save(); }
    private void SaveBounds()
    {
        if (!_ready || !IsVisible || WindowState != WindowState.Normal) return;
        Note.Left = Left; Note.Top = Top; Note.Width = ActualWidth; Note.Height = ActualHeight; _save();
    }
}
