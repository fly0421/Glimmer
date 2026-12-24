using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Resources;
using Glimmer.Engine;
using Glimmer.Interop;
using Glimmer.Models;

namespace Glimmer.Services;

/// <summary>轮换用户选定的内置壁纸，并记住开启前的桌面壁纸。</summary>
public sealed class BuiltinWallpaperService
{
    private readonly SemaphoreSlim _applyGate = new(1, 1);
    private const uint SpiSetDesktopWallpaper = 0x0014;
    private const uint SpiGetDesktopWallpaper = 0x0073;
    private const uint UpdateProfileAndBroadcast = 0x0003;

    private static string StatePath => Path.Combine(SettingsStore.Dir, "wallpaper-state.json");
    private static string ImageDirectory => Path.Combine(SettingsStore.Dir, "Wallpapers");

    private string? _originalPath;
    private string? _appliedPath;

    public string Status { get; private set; } = "未启用";

    public static string? BingPreviewPath => BingDailyWallpaperProvider.LatestCachedPath(ImageDirectory);

    public BuiltinWallpaperService()
    {
        try
        {
            if (!File.Exists(StatePath)) return;
            WallpaperState? state = JsonSerializer.Deserialize<WallpaperState>(File.ReadAllText(StatePath));
            _originalPath = state?.OriginalPath;
            _appliedPath = state?.AppliedPath;
        }
        catch
        {
            // 状态文件损坏时保留用户当前桌面，不猜测原壁纸。
        }
    }

    public async Task<bool> ApplyAsync(bool enabled, int index, CancellationToken cancellationToken)
    {
        await _applyGate.WaitAsync(cancellationToken);
        try
        {
            return await Task.Run(() => ApplyCoreAsync(enabled, index, cancellationToken), cancellationToken);
        }
        finally
        {
            _applyGate.Release();
        }
    }

    public async Task<bool> RemoveLocalWallpaperAsync(string key)
    {
        if (!key.StartsWith("local/", StringComparison.Ordinal)) return false;
        await _applyGate.WaitAsync();
        try
        {
            return await Task.Run(() =>
            {
                LocalWallpaper? item = Array.Find(LocalWallpaperStore.Load(), i => "local/" + i.FileName == key);
                if (item == null) return false;
                string path = LocalWallpaperStore.ImagePath(item);
                string? current = ReadCurrentWallpaper();
                if (current != null && SamePath(current, path))
                {
                    string? fallback = ExtractWallpaper(1);
                    if (fallback == null || !ApplyTarget(fallback, BuiltinWallpaperCatalog.DisplayName(1)))
                        throw new IOException("无法切换当前壁纸，请稍后重试删除。");
                }
                bool preserveImage = _originalPath != null && SamePath(_originalPath, path);
                return LocalWallpaperStore.Remove(item.FileName, preserveImage);
            });
        }
        finally { _applyGate.Release(); }
    }

    private async Task<bool> ApplyCoreAsync(bool enabled, int index, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!enabled) return Restore();

        index = Math.Clamp(index, 0, BuiltinWallpaperCatalog.Count - 1);
        if (index == 0)
        {
            Status = "正在获取 Bing 每日壁纸";
            BingDailyWallpaperProvider.Result? bing =
                await BingDailyWallpaperProvider.GetAsync(ImageDirectory, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (bing == null)
            {
                Status = "Bing 壁纸暂时无法获取，请选择内置图片";
                return false;
            }

            string label = bing.FromCache ? "Bing 每日壁纸（离线缓存）" : "Bing 每日壁纸";
            if (!string.IsNullOrWhiteSpace(bing.Credit)) label += $" · {bing.Credit}";
            return ApplyTarget(bing.Path, label);
        }

        string? target = ExtractWallpaper(index);
        if (target == null)
        {
            Status = "内置壁纸读取失败";
            return false;
        }

        cancellationToken.ThrowIfCancellationRequested();
        return ApplyTarget(target, BuiltinWallpaperCatalog.DisplayName(index));
    }

    private bool ApplyTarget(string target, string label)
    {

        string? current = ReadCurrentWallpaper();
        if (current == null)
        {
            Status = "无法读取 Windows 桌面壁纸";
            return false;
        }

        if (SamePath(current, target))
        {
            Status = $"正在显示：{label}";
            return false;
        }

        string? previousOriginal = _originalPath;
        string? previousApplied = _appliedPath;
        string migratedCurrent = ResolveMovedWallpaperPath(current);
        if (_appliedPath == null || !SamePath(migratedCurrent, _appliedPath))
            _originalPath = migratedCurrent;
        _appliedPath = target;

        try
        {
            Directory.CreateDirectory(SettingsStore.Dir);
            File.WriteAllText(StatePath, JsonSerializer.Serialize(new WallpaperState
            {
                OriginalPath = _originalPath,
                AppliedPath = _appliedPath,
            }));

            if (!NativeMethods.SetDesktopWallpaper(SpiSetDesktopWallpaper, 0, target, UpdateProfileAndBroadcast))
                throw new InvalidOperationException("Windows 拒绝设置桌面壁纸");

            DeleteRetiredWallpapers();
            Status = $"正在显示：{label}";
            return true;
        }
        catch
        {
            _originalPath = previousOriginal;
            _appliedPath = previousApplied;
            SavePreviousState();
            Status = "桌面壁纸设置失败";
            return false;
        }
    }

    public bool Restore()
    {
        if (_appliedPath == null || _originalPath == null)
        {
            Status = "未启用";
            return false;
        }

        string? current = ReadCurrentWallpaper();
        if (current == null)
        {
            Status = "无法读取 Windows 桌面壁纸";
            return false;
        }

        if (!SamePath(ResolveMovedWallpaperPath(current), _appliedPath))
        {
            ClearState();
            Status = "已保留手动设置的壁纸";
            return false;
        }

        if (_originalPath.Length > 0 && !File.Exists(_originalPath))
        {
            Status = "原壁纸文件已不存在";
            return false;
        }

        if (!NativeMethods.SetDesktopWallpaper(SpiSetDesktopWallpaper, 0, _originalPath, UpdateProfileAndBroadcast))
        {
            Status = "原壁纸恢复失败";
            return false;
        }

        ClearState();
        DeleteRetiredWallpapers();
        Status = "已恢复原壁纸";
        return true;
    }

    private static string? ExtractWallpaper(int index)
    {
        if (BuiltinWallpaperCatalog.IsLocal(index))
        {
            string? local = BuiltinWallpaperCatalog.LocalImagePath(index);
            return local != null && File.Exists(local) ? local : null;
        }
        string name = BuiltinWallpaperCatalog.Files[index - 1];

        try
        {
            StreamResourceInfo? resource = Application.GetResourceStream(BuiltinWallpaperCatalog.ResourceUri(index));
            if (resource == null) return null;

            using Stream source = resource.Stream;
            Directory.CreateDirectory(ImageDirectory);
            string path = Path.Combine(ImageDirectory, name);
            if (File.Exists(path) && new FileInfo(path).Length == source.Length) return path;

            using FileStream output = File.Create(path);
            source.CopyTo(output);
            return path;
        }
        catch
        {
            return null;
        }
    }

    private static string? ReadCurrentWallpaper()
    {
        var buffer = new StringBuilder(32768);
        return NativeMethods.SystemParametersInfo(SpiGetDesktopWallpaper, (uint)buffer.Capacity, buffer, 0)
            ? buffer.ToString()
            : null;
    }

    private static string ResolveMovedWallpaperPath(string path)
    {
        string legacy = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DesktopFX") + Path.DirectorySeparatorChar;
        if (!path.StartsWith(legacy, StringComparison.OrdinalIgnoreCase)) return path;
        string migrated = Path.Combine(SettingsStore.Dir, path[legacy.Length..]);
        return File.Exists(migrated) ? migrated : path;
    }

    private static bool SamePath(string first, string second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    private void ClearState()
    {
        _originalPath = null;
        _appliedPath = null;
        try { File.Delete(StatePath); } catch { }
    }

    private void DeleteRetiredWallpapers()
    {
        string? current = ReadCurrentWallpaper();
        foreach (string name in new[]
                 { "weather.jpg", "nature.jpg", "cosmos.jpg", "waterlight.jpg", "objects.jpg", "abstract.jpg",
                   "BBC675392F982B0230F65A263ABD2650.jpg", "wallhaven-2e73o6.jpg" })
        {
            string path = Path.Combine(ImageDirectory, name);
            if ((_originalPath != null && SamePath(path, _originalPath)) ||
                (_appliedPath != null && SamePath(path, _appliedPath)) ||
                (current != null && SamePath(path, current))) continue;
            try { File.Delete(path); } catch { }
        }
    }

    private void SavePreviousState()
    {
        try
        {
            if (_originalPath == null || _appliedPath == null) File.Delete(StatePath);
            else File.WriteAllText(StatePath, JsonSerializer.Serialize(new WallpaperState
            {
                OriginalPath = _originalPath,
                AppliedPath = _appliedPath,
            }));
        }
        catch { }
    }

    public sealed class WallpaperState
    {
        public string? OriginalPath { get; set; }
        public string? AppliedPath { get; set; }
    }
}
