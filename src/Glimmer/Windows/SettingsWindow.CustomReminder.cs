using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Glimmer.Models;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private bool _customReminderDateLoading;
    private string? _editingCustomReminderId;
    private string? _customReminderListState;

    private void InitializeCustomReminderDate()
    {
        CustomReminderMonth.ItemsSource = Enumerable.Range(1, 12);
        CustomReminderHour.ItemsSource = Enumerable.Range(0, 24);
        CustomReminderMinute.ItemsSource = Enumerable.Range(0, 60);
        CustomReminderSecond.ItemsSource = Enumerable.Range(0, 60);
    }

    private void RefreshCustomReminderList()
    {
        if (CustomReminderList == null) return;
        string state = string.Join("|", _settings.CustomReminders.Select(r => $"{r.Id}:{r.Title}:{r.Text}:{r.DueAt:O}:{r.Enabled}:{r.Delivered}"));
        if (_customReminderListState == state) return;
        _customReminderListState = state;
        CustomReminderList.Children.Clear();
        CustomReminderEmpty.Visibility = _settings.CustomReminders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var reminder in _settings.CustomReminders.OrderBy(r => r.Delivered).ThenBy(r => r.DueAt))
        {
            var body = new StackPanel();
            var heading = new Grid();
            heading.ColumnDefinitions.Add(new ColumnDefinition());
            heading.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var title = new TextBlock { Text = reminder.Title, FontSize = 14, FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            heading.Children.Add(title);
            var actions = new StackPanel { Orientation = Orientation.Horizontal };
            var enabled = new CheckBox { IsChecked = reminder.Enabled, Style = (Style)FindResource("Switch"),
                ToolTip = "启用此提醒", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            enabled.Checked += (_, _) => SetCustomReminderEnabled(reminder, true);
            enabled.Unchecked += (_, _) => SetCustomReminderEnabled(reminder, false);
            actions.Children.Add(enabled);
            Button Action(string label) => new() { Content = label, Style = (Style)FindResource("GhostButton"),
                Padding = new Thickness(9, 4, 9, 4), Margin = new Thickness(4, 0, 0, 0) };
            var edit = Action("编辑");
            edit.Click += (_, _) => OpenCustomReminderEditor(reminder);
            actions.Children.Add(edit);
            var delete = Action("删除");
            delete.Click += (_, _) =>
            {
                _settings.CustomReminders.Remove(reminder);
                if (_editingCustomReminderId == reminder.Id) CustomReminderEditor.Visibility = Visibility.Collapsed;
                _host.SaveNow();
                RefreshCustomReminderList();
            };
            actions.Children.Add(delete);
            Grid.SetColumn(actions, 1); heading.Children.Add(actions); body.Children.Add(heading);
            var content = new TextBlock { Text = reminder.Text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 7, 0, 5) };
            content.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush"); body.Children.Add(content);
            var status = new TextBlock { Text = $"{reminder.DueAt.LocalDateTime:yyyy年M月d日 HH:mm:ss} · {(reminder.Delivered ? "已提醒" : reminder.Enabled ? "待提醒" : "已关闭")}", FontSize = 11.5 };
            status.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush"); body.Children.Add(status);
            var row = new Border { Child = body, CornerRadius = new CornerRadius(9), Padding = new Thickness(12),
                BorderThickness = new Thickness(1), Margin = new Thickness(0, 10, 0, 0) };
            row.SetResourceReference(Border.BackgroundProperty, "RowBrush");
            row.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
            CustomReminderList.Children.Add(row);
        }
    }

    private void SetCustomReminderEnabled(CustomReminder reminder, bool enabled)
    {
        reminder.Enabled = enabled;
        _host.SaveNow();
        RefreshCustomReminderList();
    }

    private void CustomReminderAdd_Click(object sender, RoutedEventArgs e) => OpenCustomReminderEditor(null);

    private void OpenCustomReminderEditor(CustomReminder? reminder)
    {
        _editingCustomReminderId = reminder?.Id;
        _customReminderDateLoading = true;
        CustomReminderEditorHeading.Text = reminder == null ? "新增提醒" : "编辑提醒";
        CustomReminderTitleBox.Text = reminder?.Title ?? "";
        CustomReminderTextBox.Text = reminder?.Text ?? "";
        CustomReminderToggle.IsChecked = reminder?.Enabled ?? true;
        var date = reminder?.DueAt.LocalDateTime ?? DateTime.Now.AddHours(1);
        int year = DateTime.Now.Year;
        CustomReminderYear.ItemsSource = Enumerable.Range(Math.Min(year, date.Year), Math.Max(year + 10, date.Year) - Math.Min(year, date.Year) + 1);
        CustomReminderYear.SelectedItem = date.Year;
        CustomReminderMonth.SelectedItem = date.Month;
        CustomReminderDay.ItemsSource = Enumerable.Range(1, DateTime.DaysInMonth(date.Year, date.Month));
        CustomReminderDay.SelectedItem = date.Day;
        CustomReminderHour.SelectedItem = date.Hour;
        CustomReminderMinute.SelectedItem = date.Minute;
        CustomReminderSecond.SelectedItem = date.Second;
        _customReminderDateLoading = false;
        CustomReminderStatus.Text = "设置标题、内容和日期时间后，点击保存提醒";
        CustomReminderEditor.Visibility = Visibility.Visible;
        CustomReminderTitleBox.Focus();
        CustomReminderEditor.BringIntoView();
    }

    private void CustomReminderDate_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || _customReminderDateLoading) return;
        if ((ReferenceEquals(sender, CustomReminderYear) || ReferenceEquals(sender, CustomReminderMonth))
            && CustomReminderYear.SelectedItem is int year && CustomReminderMonth.SelectedItem is int month)
        {
            _customReminderDateLoading = true;
            int day = CustomReminderDay.SelectedItem is int selected ? selected : 1;
            int days = DateTime.DaysInMonth(year, month);
            CustomReminderDay.ItemsSource = Enumerable.Range(1, days);
            CustomReminderDay.SelectedItem = Math.Min(day, days);
            _customReminderDateLoading = false;
        }
    }

    private void CustomReminderCancel_Click(object sender, RoutedEventArgs e) => CustomReminderEditor.Visibility = Visibility.Collapsed;

    private void CustomReminderSave_Click(object sender, RoutedEventArgs e)
    {
        string title = CustomReminderTitleBox.Text.Trim(), text = CustomReminderTextBox.Text.Trim();
        if (title.Length == 0 || text.Length == 0) { CustomReminderStatus.Text = "请填写提醒标题和内容"; return; }
        if (CustomReminderYear.SelectedItem is not int year || CustomReminderMonth.SelectedItem is not int month
            || CustomReminderDay.SelectedItem is not int day || CustomReminderHour.SelectedItem is not int hour
            || CustomReminderMinute.SelectedItem is not int minute || CustomReminderSecond.SelectedItem is not int second)
        { CustomReminderStatus.Text = "请选择完整的日期时间"; return; }
        var date = new DateTimeOffset(new DateTime(year, month, day, hour, minute, second, DateTimeKind.Local));
        var existing = _settings.CustomReminders.FirstOrDefault(r => r.Id == _editingCustomReminderId);
        bool changedDate = existing == null || existing.DueAt != date;
        if (changedDate && date <= DateTimeOffset.Now) { CustomReminderStatus.Text = "请选择未来的日期和时间"; return; }
        var reminder = existing ?? new CustomReminder();
        reminder.Title = title; reminder.Text = text; reminder.DueAt = date;
        reminder.Enabled = CustomReminderToggle.IsChecked == true;
        if (changedDate) reminder.Delivered = false;
        if (existing == null) _settings.CustomReminders.Add(reminder);
        _host.SaveNow();
        CustomReminderEditor.Visibility = Visibility.Collapsed;
        RefreshCustomReminderList();
    }
}
