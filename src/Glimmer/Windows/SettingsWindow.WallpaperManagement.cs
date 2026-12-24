using System.Windows;
using Glimmer.Models;
using Glimmer.Services;
using System;
using System.Threading.Tasks;
using System.Linq;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private bool _localWallpaperBusy;

    public void RebuildLocalWallpaperCards()
    {
        foreach (int index in _wallpaperCards.Keys.Where(i => i > BuiltinWallpaperCatalog.Files.Count).ToArray())
        {
            BuiltinWallpaperGallery.Children.Remove(_wallpaperCards[index]);
            _wallpaperCards.Remove(index);
            _wallpaperFavoriteButtons.Remove(index);
            _wallpaperRotationChecks.Remove(index);
        }
        _wallpaperUiState = null;
        _wallpaperUiSelectedIndex = -1;
    }

    private async Task DeleteLocalWallpaperAsync(string key)
    {
        if (_localWallpaperBusy) return;
        _localWallpaperBusy = true;
        AddLocalWallpaperButton.IsEnabled = false;
        BuiltinWallpaperGallery.IsEnabled = false;
        try
        {
            bool removed = await _host.DeleteLocalWallpaperAsync(key);
            LocalWallpaperImportStatus.Text = removed
                ? "已删除本地壁纸，原始图片文件保留。"
                : "未找到这张本地壁纸，请重试。";
        }
        catch (Exception)
        {
            LocalWallpaperImportStatus.Text = "删除失败，请稍后重试。";
        }
        finally
        {
            _localWallpaperBusy = false;
            AddLocalWallpaperButton.IsEnabled = true;
            BuiltinWallpaperGallery.IsEnabled = true;
        }
    }

    private async void AddLocalWallpapers_Click(object sender, RoutedEventArgs e)
    {
        if (_localWallpaperBusy) return;
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "添加本地壁纸",
            Filter = "壁纸图片|*.jpg;*.jpeg;*.png;*.bmp",
            Multiselect = true,
        };
        if (dialog.ShowDialog(this) != true) return;
        _localWallpaperBusy = true;
        AddLocalWallpaperButton.IsEnabled = false;
        BuiltinWallpaperGallery.IsEnabled = false;
        LocalWallpaperImportStatus.Text = "正在导入并生成缩略图…";
        try
        {
            var result = await Task.Run(() => LocalWallpaperStore.Import(dialog.FileNames));
            BuiltinWallpaperCatalog.ReloadLocalWallpapers();
            RefreshBuiltinWallpaperUi();
            LocalWallpaperImportStatus.Text = $"已添加 {result.Added} 张 · 重复 {result.Duplicate} 张 · 失败 {result.Failed} 张";
            _host.ScheduleSave();
        }
        catch (Exception)
        {
            LocalWallpaperImportStatus.Text = "导入失败，请检查图片文件和存储目录是否可用。";
        }
        finally
        {
            _localWallpaperBusy = false;
            AddLocalWallpaperButton.IsEnabled = true;
            BuiltinWallpaperGallery.IsEnabled = true;
        }
    }

    private void WallpaperRotationSelectAll_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.ExcludedWallpapers.Clear();
        RefreshBuiltinWallpaperUi();
        _host.ScheduleSave();
    }

    private void WallpaperRotationClearAll_Click(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.ExcludedWallpapers.Clear();
        for (int index = 0; index < BuiltinWallpaperCatalog.Count; index++)
            _settings.ExcludedWallpapers.Add(BuiltinWallpaperCatalog.Key(index));
        RefreshBuiltinWallpaperUi();
        _host.ScheduleSave();
    }

    private void WallpaperOptions_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.BuiltinWallpaperRandomOrder = WallpaperRandomToggle.IsChecked == true;
        _settings.BuiltinWallpaperFavoritesOnly = WallpaperFavoriteRotationToggle.IsChecked == true;
        _host.SaveNow();
        RefreshBuiltinWallpaperUi();
    }

    private void WallpaperFilter_Changed(object sender, RoutedEventArgs e)
    {
        if (!_loading) RefreshBuiltinWallpaperUi();
    }

    private void WallpaperNext_Click(object sender, RoutedEventArgs e)
    {
        if (!_loading) _host.NextBuiltinWallpaper();
    }
}
