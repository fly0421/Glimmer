using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media.Imaging;
using Glimmer.Models;

namespace Glimmer.Services;

public sealed record LocalWallpaper(string FileName, string Name);

public static class LocalWallpaperStore
{
    private static readonly object MutationGate = new();
    public static string DirectoryPath => Path.Combine(SettingsStore.Dir, "UserWallpapers");
    private static string ManifestPath => Path.Combine(DirectoryPath, "catalog.json");
    public static string ImagePath(LocalWallpaper item) => Path.Combine(DirectoryPath, item.FileName);
    public static string ThumbnailPath(LocalWallpaper item) => Path.Combine(DirectoryPath, "thumbs", item.FileName + ".jpg");

    public static LocalWallpaper[] Load()
    {
        try
        {
            if (!File.Exists(ManifestPath)) return Array.Empty<LocalWallpaper>();
            return (JsonSerializer.Deserialize<LocalWallpaper[]>(File.ReadAllText(ManifestPath)) ?? Array.Empty<LocalWallpaper>())
                .Where(i => i != null && !string.IsNullOrWhiteSpace(i.FileName) &&
                    Path.GetFileName(i.FileName) == i.FileName && !string.IsNullOrWhiteSpace(i.Name))
                .DistinctBy(i => i.FileName).ToArray();
        }
        catch { return Array.Empty<LocalWallpaper>(); }
    }

    public static (int Added, int Duplicate, int Failed) Import(string[] paths)
    {
        lock (MutationGate) return ImportCore(paths);
    }

    public static bool Remove(string fileName, bool preserveImage = false)
    {
        lock (MutationGate)
        {
            LocalWallpaper[] items = Load();
            LocalWallpaper? item = items.FirstOrDefault(i => i.FileName == fileName);
            if (item == null) return false;
            string temp = ManifestPath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(items.Where(i => i.FileName != fileName).ToArray()));
            File.Move(temp, ManifestPath, true);
            // 原壁纸备份仍可能引用这张图片，此时只移出列表并保留恢复所需的副本。
            if (!preserveImage)
            {
                try { File.Delete(ImagePath(item)); } catch { }
            }
            try { File.Delete(ThumbnailPath(item)); } catch { }
            return true;
        }
    }

    private static (int Added, int Duplicate, int Failed) ImportCore(string[] paths)
    {
        Directory.CreateDirectory(DirectoryPath);
        Directory.CreateDirectory(Path.Combine(DirectoryPath, "thumbs"));
        var items = Load().ToList();
        int added = 0, duplicate = 0, failed = 0;
        foreach (string source in paths)
        {
            string? destination = null, thumbnail = null;
            bool committed = false;
            try
            {
                string extension = Path.GetExtension(source).ToLowerInvariant();
                if (extension is not (".jpg" or ".jpeg" or ".png" or ".bmp"))
                    throw new InvalidDataException("不支持的图片格式");
                using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read);
                string hash = Convert.ToHexString(SHA256.HashData(input));
                if (items.Any(i => Path.GetFileNameWithoutExtension(i.FileName) == hash))
                {
                    duplicate++;
                    continue;
                }
                input.Position = 0;
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = 240;
                bitmap.StreamSource = input;
                bitmap.EndInit();
                bitmap.Freeze();
                if (bitmap.PixelWidth <= 0 || bitmap.PixelHeight <= 0) throw new InvalidDataException("图片无效");
                var item = new LocalWallpaper(hash + extension, Path.GetFileNameWithoutExtension(source));
                destination = ImagePath(item);
                thumbnail = ThumbnailPath(item);
                input.Position = 0;
                using (var output = File.Create(destination)) input.CopyTo(output);
                var encoder = new JpegBitmapEncoder { QualityLevel = 82 };
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using (var output = File.Create(thumbnail)) encoder.Save(output);
                var updated = items.Append(item).ToArray();
                string temp = ManifestPath + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(updated));
                File.Move(temp, ManifestPath, true);
                committed = true;
                items.Add(item);
                added++;
            }
            catch { failed++; }
            finally
            {
                if (!committed)
                {
                    try { if (destination != null) File.Delete(destination); } catch { }
                    try { if (thumbnail != null) File.Delete(thumbnail); } catch { }
                }
            }
        }
        return (added, duplicate, failed);
    }
}
