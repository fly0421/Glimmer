using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Glimmer.Services;
using Microsoft.Win32;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private bool _backupBusy;

    private void DisplayMemory_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.RememberDisplayLayouts = DisplayMemoryToggle.IsChecked == true;
        _host.RefreshDisplayMemory();
    }

    private void DiagnoseDesktop_Click(object sender, RoutedEventArgs e) =>
        DesktopDiagnosisText.Text = _host.DiagnoseDesktop();

    private void ReconnectDesktop_Click(object sender, RoutedEventArgs e) =>
        DesktopDiagnosisText.Text = _host.ReconnectDesktop();

    private async void ExportBackup_Click(object sender, RoutedEventArgs e)
    {
        if (!CanUseBackup()) return;
        var dialog = new SaveFileDialog
        {
            Title = "创建拾光桌备份",
            Filter = "拾光桌备份|*.glimmerbackup",
            FileName = $"拾光桌-{DateTime.Today:yyyy-MM-dd}.glimmerbackup",
        };
        if (dialog.ShowDialog(this) != true) return;
        _backupBusy = true;
        BackupStatusText.Text = "正在打包…";
        try
        {
            var snapshot = _host.CaptureBackup();
            await Task.Run(() => ConfigurationBackup.Export(dialog.FileName, snapshot.Settings, snapshot.WallpaperKey));
            BackupStatusText.Text = "已创建备份。";
        }
        catch (Exception ex) { BackupStatusText.Text = "创建备份失败 · " + ex.Message; }
        finally { _backupBusy = false; }
    }

    private async void RestoreBackup_Click(object sender, RoutedEventArgs e)
    {
        if (!CanUseBackup()) return;
        var dialog = new OpenFileDialog { Title = "选择拾光桌备份", Filter = "拾光桌备份|*.glimmerbackup" };
        if (dialog.ShowDialog(this) != true) return;
        var selected = SelectRestoreContent();
        if (selected == 0 || !CanUseBackup()) return;
        _backupBusy = true;
        IsEnabled = false;
        BackupStatusText.Text = "正在检查并恢复备份…";
        try
        {
            var snapshot = _host.CaptureBackup();
            var restored = await Task.Run(() => ConfigurationBackup.Restore(dialog.FileName, snapshot.Settings, selected));
            _host.ApplyBackup(restored);
            UpdateSpriteCount();
            BackupStatusText.Text = "已恢复所选内容。";
        }
        catch (Exception ex) { BackupStatusText.Text = "恢复失败 · " + ex.Message; }
        finally { IsEnabled = true; _backupBusy = false; }
    }

    private bool CanUseBackup()
    {
        if (_backupBusy) return false;
        if (_host.BackupAvailable) return true;
        BackupStatusText.Text = "请先完成布局编辑或当前壁纸操作。";
        return false;
    }

    private BackupContent SelectRestoreContent()
    {
        var items = new[]
        {
            (BackupContent.Settings, "通用设置、主题参数和粒子素材"),
            (BackupContent.Favorites, "主题与壁纸收藏"),
            (BackupContent.Notes, "便签与待办"),
            (BackupContent.Reminders, "提醒与倒计时"),
            (BackupContent.Wallpapers, "本地壁纸和轮换设置"),
            (BackupContent.Layouts, "挂件位置与外接屏布局"),
        };
        var body = new StackPanel { Margin = new Thickness(20) };
        body.SetResourceReference(Panel.BackgroundProperty, "CardBrush");
        var dialog = new Window
        {
            Title = "选择要恢复的内容", Owner = this, Width = 365,
            SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = body,
        };
        // The dialog is a separate window and needs the settings window's palette.
        dialog.Resources = Resources;
        var options = items.Select(item =>
        {
            var box = new CheckBox { Content = item.Item2, IsChecked = true, Margin = new Thickness(0, 0, 0, 8) };
            box.Style = (Style)FindResource("ChipCheck");
            body.Children.Add(box);
            return (item.Item1, Box: box);
        }).ToArray();
        var hint = new TextBlock
        {
            Text = "恢复会替换选中类别的设置、便签和提醒。同名粒子素材会更新，本地壁纸会合并。",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 12),
            Style = (Style)FindResource("Hint"),
        };
        body.Children.Add(hint);
        var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
        var restore = new Button { Content = "恢复所选", IsDefault = true, Style = (Style)FindResource("GhostButton"), Margin = new Thickness(0, 0, 8, 0) };
        restore.Click += (_, _) => dialog.DialogResult = true;
        var cancel = new Button { Content = "取消", IsCancel = true, Style = (Style)FindResource("GhostButton") };
        buttons.Children.Add(restore);
        buttons.Children.Add(cancel);
        body.Children.Add(buttons);
        return dialog.ShowDialog() == true
            ? options.Where(option => option.Box.IsChecked == true).Aggregate((BackupContent)0, (value, option) => value | option.Item1)
            : 0;
    }
}
