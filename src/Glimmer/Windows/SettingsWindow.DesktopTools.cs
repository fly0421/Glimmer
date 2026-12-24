using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Glimmer.Models;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private readonly StackPanel _desktopNotesList = new();
    private readonly StackPanel _applicationRulesList = new();
    private readonly CheckBox _notesEnabled = new() { Content = "显示桌面便签" };
    private readonly CheckBox _rulesEnabled = new() { Content = "启用软件规则" };
    private readonly TextBlock _desktopHideHint = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _activeRuleHint = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _ruleEditorHint = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button _desktopHideButton = new();
    private readonly Button _noteUndoButton = new() { Content = "撤销删除", Visibility = Visibility.Collapsed };
    private readonly TextBox _ruleName = new();
    private readonly TextBox _ruleProcess = new();
    private readonly CheckBox _rulePauseEffects = new() { Content = "暂停桌面特效" };
    private readonly CheckBox _ruleHideWeather = new() { Content = "隐藏天气浮窗" };
    private readonly CheckBox _rulePauseWallpaper = new() { Content = "暂停内置壁纸自动轮换" };
    private readonly ComboBox _ruleFps = new();
    private readonly ComboBox _runningApps = new();
    private string? _editingRuleId, _notesListState, _rulesListState;
    private DesktopNote? _lastDeletedNote;
    private bool _desktopToolsRefreshing;

    private void InitializeDesktopToolsPages()
    {
        if (PageWidgets.Content is StackPanel widgets)
        {
            var notes = ToolSection("便签与待办", "直接在桌面编辑文字、勾选待办；拖动顶部移动便签，支持置顶、透明度和到期提醒。");
            notes.Children.Add(_notesEnabled);
            var actions = new WrapPanel { Margin = new Thickness(0, 10, 0, 8) };
            var add = ToolButton("＋ 新增便签");
            add.Click += (_, _) => { _host.AddDesktopNote(); RefreshDesktopToolsUi(); };
            actions.Children.Add(add); StyleToolButton(_noteUndoButton);
            _noteUndoButton.Click += (_, _) =>
            {
                if (_lastDeletedNote == null) return;
                _settings.DesktopNotes.Add(_lastDeletedNote); _lastDeletedNote = null;
                _noteUndoButton.Visibility = Visibility.Collapsed; _host.RefreshDesktopTools(); RefreshDesktopToolsUi();
            };
            actions.Children.Add(_noteUndoButton); notes.Children.Add(actions); notes.Children.Add(_desktopNotesList);
            widgets.Children.Add(ToolCard(notes));
            _notesEnabled.Checked += NotesEnabled_Changed; _notesEnabled.Unchecked += NotesEnabled_Changed;

            var layout = ToolSection("挂件位置编辑", "进入编辑模式后，拖动蓝色框移动天气、倒计时和便签；支持靠边吸附和对齐参考线。完成并锁定后保存位置，取消可还原。");
            var editLayout = ToolButton("编辑挂件位置"); editLayout.HorizontalAlignment = HorizontalAlignment.Left;
            editLayout.Click += (_, _) => _host.StartWidgetEditing(); layout.Children.Add(editLayout);
            var quickPanel = ToolButton("打开快捷控制面板"); quickPanel.HorizontalAlignment = HorizontalAlignment.Left; quickPanel.Margin = new Thickness(0, 10, 0, 0);
            quickPanel.Click += (_, _) => _host.ToggleQuickPanel(); layout.Children.Add(quickPanel);
            widgets.Children.Add(ToolCard(layout));

            var hide = ToolSection("一键隐藏", "开会、录屏时临时隐藏特效、便签、天气、倒计时和任务栏监控，再按一次恢复原状态。");
            _desktopHideHint.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush");
            hide.Children.Add(_desktopHideHint); StyleToolButton(_desktopHideButton);
            _desktopHideButton.HorizontalAlignment = HorizontalAlignment.Left; _desktopHideButton.Margin = new Thickness(0, 12, 0, 0);
            _desktopHideButton.Click += (_, _) => _host.ToggleDesktopHidden(); hide.Children.Add(_desktopHideButton);
            widgets.Children.Add(ToolCard(hide));
        }
        if (PageAutomation.Content is StackPanel automation)
        {
            var rules = ToolSection("按软件自动切换设置", "对应软件位于前台时生效，离开后恢复原设置；每个软件可单独控制特效、天气、帧率和壁纸轮换。");
            rules.Children.Add(_rulesEnabled);
            _activeRuleHint.Margin = new Thickness(0, 8, 0, 8); _activeRuleHint.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush");
            rules.Children.Add(_activeRuleHint); rules.Children.Add(_applicationRulesList);
            var fresh = ToolButton("＋ 新建规则"); fresh.HorizontalAlignment = HorizontalAlignment.Left;
            fresh.Click += (_, _) => EditApplicationRule(null); rules.Children.Add(fresh);
            rules.Children.Add(new Separator { Margin = new Thickness(0, 10, 0, 10) });
            AddToolField(rules, "规则名称", _ruleName);
            var processRow = new DockPanel();
            var browse = ToolButton("选择软件…"); DockPanel.SetDock(browse, Dock.Right); processRow.Children.Add(browse); processRow.Children.Add(_ruleProcess);
            browse.Click += (_, _) =>
            {
                var picker = new Microsoft.Win32.OpenFileDialog { Title = "选择需要设置规则的软件", Filter = "应用程序 (*.exe)|*.exe", CheckFileExists = true };
                if (picker.ShowDialog(this) == true)
                { _ruleProcess.Text = ApplicationRule.NormalizeProcessName(picker.FileName) + ".exe"; if (string.IsNullOrWhiteSpace(_ruleName.Text)) _ruleName.Text = ApplicationRule.NormalizeProcessName(picker.FileName); }
            };
            AddToolField(rules, "程序名称", processRow);
            _ruleProcess.ToolTip = "例如：Code.exe；也可以点右侧选择程序文件";
            var runningRow = new DockPanel(); var refresh = ToolButton("刷新列表"); DockPanel.SetDock(refresh, Dock.Right); runningRow.Children.Add(refresh); runningRow.Children.Add(_runningApps);
            refresh.Click += (_, _) => RefreshRunningApps();
            _runningApps.SelectionChanged += (_, _) =>
            {
                if (_runningApps.SelectedItem is string name)
                { _ruleProcess.Text = name; if (string.IsNullOrWhiteSpace(_ruleName.Text)) _ruleName.Text = ApplicationRule.NormalizeProcessName(name); }
            };
            AddToolField(rules, "运行中的软件", runningRow);
            foreach (var check in new[] { _rulePauseEffects, _ruleHideWeather, _rulePauseWallpaper })
            { check.Margin = new Thickness(0, 7, 0, 3); rules.Children.Add(check); }
            foreach (var (label, value) in new[] { ("跟随全局", 0), ("15 FPS", 15), ("30 FPS", 30), ("60 FPS", 60), ("120 FPS", 120), ("240 FPS", 240) })
                _ruleFps.Items.Add(new ComboBoxItem { Content = label, Tag = value });
            _ruleFps.SelectedIndex = 0; AddToolField(rules, "特效帧率上限", _ruleFps);
            var save = ToolButton("保存规则"); save.HorizontalAlignment = HorizontalAlignment.Left;
            save.Click += (_, _) => SaveApplicationRule(); rules.Children.Add(save);
            _ruleEditorHint.Margin = new Thickness(0, 7, 0, 0); _ruleEditorHint.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush"); rules.Children.Add(_ruleEditorHint);
            automation.Children.Add(ToolCard(rules));
            _rulesEnabled.Checked += RulesEnabled_Changed; _rulesEnabled.Unchecked += RulesEnabled_Changed;
        }
        foreach (var box in new[] { _ruleName, _ruleProcess })
        {
            box.Padding = new Thickness(8, 5, 8, 5); box.MaxLength = 180;
            box.SetResourceReference(Control.BackgroundProperty, "ChipBrush"); box.SetResourceReference(Control.ForegroundProperty, "TextBrush");
            box.SetResourceReference(Control.BorderBrushProperty, "ChipLineBrush");
        }
        foreach (var combo in new[] { _ruleFps, _runningApps })
        { combo.SetResourceReference(FrameworkElement.StyleProperty, "ComboChip"); combo.SetResourceReference(ItemsControl.ItemContainerStyleProperty, "ComboItem"); }
        RefreshDesktopToolsUi();
    }

    private StackPanel ToolSection(string title, string description)
    {
        var panel = new StackPanel(); panel.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold });
        var hint = new TextBlock { Text = description, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 12) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush"); panel.Children.Add(hint); return panel;
    }
    private Border ToolCard(UIElement content) => new() { Style = (Style)FindResource("Card"), Child = content };
    private void StyleToolButton(Button button) { button.SetResourceReference(FrameworkElement.StyleProperty, "GhostButton"); button.Padding = new Thickness(10, 6, 10, 6); button.Margin = new Thickness(0, 0, 6, 4); }
    private Button ToolButton(string text) { var button = new Button { Content = text }; StyleToolButton(button); return button; }
    private void AddToolField(Panel parent, string name, UIElement control)
    {
        var row = new Grid { Margin = new Thickness(0, 6, 0, 6) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) }); row.ColumnDefinitions.Add(new ColumnDefinition());
        row.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetColumn(control, 1); row.Children.Add(control); parent.Children.Add(row);
    }

    public void RefreshDesktopToolsUi()
    {
        _desktopToolsRefreshing = true;
        try
        {
            _notesEnabled.IsChecked = _settings.DesktopNotesEnabled; _rulesEnabled.IsChecked = _settings.ApplicationRulesEnabled;
            _desktopHideButton.Content = _host.DesktopHidden ? "一键恢复" : "一键隐藏";
            _desktopHideHint.Text = _host.DesktopHideHotkeyAvailable ? "快捷键：Ctrl+Alt+H · 托盘菜单也可随时恢复" : "Ctrl+Alt+H 注册失败（可能已被占用），仍可使用下面的按钮或托盘菜单。";
            _activeRuleHint.Text = "当前生效：" + _host.ActiveApplicationRuleName;
            string noteState = string.Join("|", _settings.DesktopNotes.Select(n => $"{n.Id}/{n.Title}/{n.Visible}/{n.Tasks.Count}/{n.Tasks.Count(t => t.Done)}/{n.DueAt}"));
            if (noteState != _notesListState)
            {
                _notesListState = noteState; _desktopNotesList.Children.Clear();
                if (_settings.DesktopNotes.Count == 0) _desktopNotesList.Children.Add(new TextBlock { Text = "还没有便签，点击上方新增。", Margin = new Thickness(0, 8, 0, 8) });
                foreach (var note in _settings.DesktopNotes)
                {
                    var row = new DockPanel { Margin = new Thickness(0, 4, 0, 6) };
                    var buttons = new WrapPanel(); DockPanel.SetDock(buttons, Dock.Right); row.Children.Add(buttons);
                    var show = ToolButton(note.Visible ? "编辑" : "打开");
                    show.ToolTip = "打开桌面便签；若当前已一键隐藏，请先恢复所有挂件";
                    show.Click += (_, _) => _host.ShowDesktopNote(note); buttons.Children.Add(show);
                    var delete = ToolButton("删除"); delete.Click += (_, _) => { _lastDeletedNote = note; _host.DeleteDesktopNote(note); _noteUndoButton.Visibility = Visibility.Visible; RefreshDesktopToolsUi(); }; buttons.Children.Add(delete);
                    row.Children.Add(new TextBlock { Text = $"{note.Title}\n待办 {note.Tasks.Count(t => t.Done)}/{note.Tasks.Count}" + (note.DueAt is DateTimeOffset due ? $" · {due.LocalDateTime:MM-dd HH:mm}" : ""), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, FontSize = 11 });
                    _desktopNotesList.Children.Add(row);
                }
            }
            string ruleState = string.Join("|", _settings.ApplicationRules.Select(r => $"{r.Id}/{r.Name}/{r.ProcessName}/{r.Enabled}/{r.PauseEffects}/{r.HideWeather}/{r.PauseWallpaperRotation}/{r.FpsLimit}"));
            if (ruleState != _rulesListState)
            {
                _rulesListState = ruleState; _applicationRulesList.Children.Clear();
                if (_settings.ApplicationRules.Count == 0) _applicationRulesList.Children.Add(new TextBlock { Text = "还没有软件规则，在下方选择软件后保存。", Margin = new Thickness(0, 6, 0, 10) });
                foreach (var rule in _settings.ApplicationRules)
                {
                    var row = new DockPanel { Margin = new Thickness(0, 4, 0, 6) };
                    var buttons = new WrapPanel(); DockPanel.SetDock(buttons, Dock.Right); row.Children.Add(buttons);
                    var edit = ToolButton("编辑"); edit.Click += (_, _) => EditApplicationRule(rule); buttons.Children.Add(edit);
                    var remove = ToolButton("删除"); remove.Click += (_, _) => { _settings.ApplicationRules.Remove(rule); if (_editingRuleId == rule.Id) EditApplicationRule(null); _host.RefreshDesktopTools(); RefreshDesktopToolsUi(); }; buttons.Children.Add(remove);
                    var enabled = new CheckBox { Content = rule.Name + " · " + rule.ProcessName + ".exe", IsChecked = rule.Enabled, VerticalAlignment = VerticalAlignment.Center };
                    enabled.Checked += (_, _) => { rule.Enabled = true; _host.RefreshDesktopTools(); };
                    enabled.Unchecked += (_, _) => { rule.Enabled = false; _host.RefreshDesktopTools(); };
                    row.Children.Add(enabled); _applicationRulesList.Children.Add(row);
                }
            }
        }
        finally { _desktopToolsRefreshing = false; }
    }
    private void NotesEnabled_Changed(object sender, RoutedEventArgs e)
    { if (_loading || _desktopToolsRefreshing) return; _settings.DesktopNotesEnabled = _notesEnabled.IsChecked == true; _host.RefreshDesktopTools(); }
    private void RulesEnabled_Changed(object sender, RoutedEventArgs e)
    { if (_loading || _desktopToolsRefreshing) return; _settings.ApplicationRulesEnabled = _rulesEnabled.IsChecked == true; _host.RefreshDesktopTools(); }
    private void RefreshRunningApps()
    {
        var names = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var process in Process.GetProcesses())
            using (process) { try { if (process.Id > 4 && process.ProcessName != "Glimmer") names.Add(process.ProcessName + ".exe"); } catch { } }
        _runningApps.ItemsSource = names.OrderBy(n => n).ToArray();
    }
    private void EditApplicationRule(ApplicationRule? rule)
    {
        _editingRuleId = rule?.Id; _ruleName.Text = rule?.Name ?? ""; _ruleProcess.Text = rule?.ProcessName is string p ? p + ".exe" : "";
        _rulePauseEffects.IsChecked = rule?.PauseEffects ?? false; _ruleHideWeather.IsChecked = rule?.HideWeather ?? false;
        _rulePauseWallpaper.IsChecked = rule?.PauseWallpaperRotation ?? false;
        _ruleFps.SelectedItem = _ruleFps.Items.Cast<ComboBoxItem>().First(i => (int)i.Tag == (rule?.FpsLimit ?? 0));
        _ruleEditorHint.Text = rule == null ? "新建规则" : "正在编辑：" + rule.Name;
    }
    private void SaveApplicationRule()
    {
        string process = ApplicationRule.NormalizeProcessName(_ruleProcess.Text);
        if (process.Length == 0 || process.IndexOfAny(System.IO.Path.GetInvalidFileNameChars()) >= 0)
        { _ruleEditorHint.Text = "请填写有效程序名称，例如 Code.exe，或选择软件文件。"; return; }
        if (_settings.ApplicationRules.Any(r => r.Id != _editingRuleId && string.Equals(r.ProcessName, process, StringComparison.OrdinalIgnoreCase)))
        { _ruleEditorHint.Text = "这个软件已有规则，请编辑现有规则。"; return; }
        var rule = _settings.ApplicationRules.FirstOrDefault(r => r.Id == _editingRuleId);
        if (rule == null) { rule = new ApplicationRule(); _settings.ApplicationRules.Add(rule); }
        rule.Name = string.IsNullOrWhiteSpace(_ruleName.Text) ? process : _ruleName.Text.Trim(); rule.ProcessName = process;
        rule.PauseEffects = _rulePauseEffects.IsChecked == true; rule.HideWeather = _ruleHideWeather.IsChecked == true;
        rule.PauseWallpaperRotation = _rulePauseWallpaper.IsChecked == true; rule.FpsLimit = _ruleFps.SelectedItem is ComboBoxItem item ? (int)item.Tag : 0;
        _editingRuleId = rule.Id; _host.RefreshDesktopTools(); RefreshDesktopToolsUi(); _ruleEditorHint.Text = "已保存；切到对应软件后生效，离开后自动恢复。";
    }
}
