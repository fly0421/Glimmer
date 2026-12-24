using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Media.Imaging;
using Glimmer.Models;

namespace Glimmer.Services;

[Flags]
internal enum BackupContent { Settings = 1, Favorites = 2, Notes = 4, Reminders = 8, Wallpapers = 16, Layouts = 32 }

internal static class ConfigurationBackup
{
    private sealed record Manifest(int Version, string WallpaperKey, LocalWallpaper[] Wallpapers);

    internal static void Export(string path, string json, string wallpaperKey)
    {
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
            {
                var settings = JsonNode.Parse(json)!.AsObject();
                settings.Remove(nameof(AppSettings.WeatherApiKey));
                var wallpapers = LocalWallpaperStore.Load().Where(item => File.Exists(LocalWallpaperStore.ImagePath(item))).ToArray();
                Write(zip, "glimmer.json", JsonSerializer.Serialize(new Manifest(1, wallpaperKey, wallpapers)));
                Write(zip, "settings.json", settings.ToJsonString());
                foreach (var item in wallpapers)
                {
                    zip.CreateEntryFromFile(LocalWallpaperStore.ImagePath(item), "wallpapers/" + item.FileName);
                }
                if (Directory.Exists(SpriteStore.Folder))
                    foreach (var file in Directory.EnumerateFiles(SpriteStore.Folder, "*.png"))
                        zip.CreateEntryFromFile(file, "particles/" + Path.GetFileName(file));
            }
            File.Move(temp, path, overwrite: true);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    internal static AppSettings Restore(string path, string currentJson, BackupContent selected)
    {
        using var zip = ZipFile.OpenRead(path);
        if (zip.Entries.Count > 20000 || zip.Entries.Any(e => e.Length > 128L * 1024 * 1024) ||
            zip.Entries.Sum(e => e.Length) > 4L * 1024 * 1024 * 1024)
            throw new InvalidDataException("备份文件过大。");
        var entries = zip.Entries.ToDictionary(e => e.FullName, StringComparer.OrdinalIgnoreCase);
        var manifest = JsonSerializer.Deserialize<Manifest>(Read(entries, "glimmer.json"));
        if (manifest == null || manifest.Version != 1 || manifest.Wallpapers == null)
            throw new InvalidDataException("不支持的拾光桌备份版本。");
        var current = JsonNode.Parse(currentJson)!.AsObject();
        var incoming = JsonNode.Parse(Read(entries, "settings.json"))?.AsObject();
        if (incoming == null || !incoming.ContainsKey("Theme") || !incoming.ContainsKey("UiTheme"))
            throw new InvalidDataException("备份缺少有效的配置。");
        var original = SettingsStore.ParseStrict(currentJson);
        foreach (var property in incoming)
            if ((selected & Category(property.Key)) != 0) current[property.Key] = property.Value?.DeepClone();
        var candidate = SettingsStore.ParseStrict(current.ToJsonString());
        if ((selected & BackupContent.Layouts) != 0 && (selected & BackupContent.Notes) == 0)
            foreach (var pair in candidate.DisplayLayouts)
            {
                pair.Value.Notes.Clear();
                if (original.DisplayLayouts.TryGetValue(pair.Key, out var prior))
                    pair.Value.Notes = prior.Notes;
            }

        string stage = Path.Combine(SettingsStore.Dir, "restore-" + Guid.NewGuid().ToString("N"));
        var writes = new List<(string Source, string Destination)>();
        var installed = new Stack<(string Destination, string? Original)>();
        bool rollbackFailed = false;
        try
        {
            if ((selected & BackupContent.Wallpapers) != 0)
            {
                var catalog = LocalWallpaperStore.Load().ToList();
                var known = new HashSet<string>(catalog.Select(x => x.FileName), StringComparer.OrdinalIgnoreCase);
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var item in manifest.Wallpapers)
                {
                    if (item == null || !WallpaperName(item.FileName) || !seen.Add(item.FileName) ||
                        string.IsNullOrWhiteSpace(item.Name) || !entries.TryGetValue("wallpapers/" + item.FileName, out var image))
                        throw new InvalidDataException("备份中的壁纸记录无效。");
                    string imageFile = LocalWallpaperStore.ImagePath(item);
                    string source = File.Exists(imageFile) ? imageFile : StageFile(image, imageFile);
                    string thumbnail = LocalWallpaperStore.ThumbnailPath(item);
                    if (!File.Exists(thumbnail))
                    {
                        string preview = Path.Combine(stage, Guid.NewGuid().ToString("N"));
                        Directory.CreateDirectory(stage);
                        using var input = File.OpenRead(source);
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.DecodePixelWidth = 240;
                        bitmap.StreamSource = input;
                        bitmap.EndInit();
                        var encoder = new JpegBitmapEncoder { QualityLevel = 82 };
                        encoder.Frames.Add(BitmapFrame.Create(bitmap));
                        using var output = File.Create(preview);
                        encoder.Save(output);
                        writes.Add((preview, thumbnail));
                    }
                    if (known.Add(item.FileName)) catalog.Add(item);
                }
                Directory.CreateDirectory(stage);
                string catalogFile = Path.Combine(stage, "catalog.json");
                File.WriteAllText(catalogFile, JsonSerializer.Serialize(catalog));
                writes.Add((catalogFile, Path.Combine(LocalWallpaperStore.DirectoryPath, "catalog.json")));
            }
            if ((selected & BackupContent.Settings) != 0)
                foreach (var entry in zip.Entries.Where(e => e.FullName.StartsWith("particles/", StringComparison.Ordinal)))
                {
                    string name = entry.FullName["particles/".Length..];
                    if (!SafeName(name) || !name.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("备份中的素材名称无效。");
                    StageFile(entry, Path.Combine(SpriteStore.Folder, name));
                }
            foreach (var (source, destination) in writes)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                string? previous = null;
                if (File.Exists(destination))
                {
                    previous = Path.Combine(stage, Guid.NewGuid().ToString("N"));
                    File.Copy(destination, previous);
                }
                File.Move(source, destination, overwrite: true);
                installed.Push((destination, previous));
            }
            if ((selected & BackupContent.Wallpapers) != 0)
            {
                BuiltinWallpaperCatalog.ReloadLocalWallpapers();
                candidate.BuiltinWallpaperIndex = Enumerable.Range(0, BuiltinWallpaperCatalog.Count)
                    .FirstOrDefault(i => BuiltinWallpaperCatalog.Key(i) == manifest.WallpaperKey);
            }
            return candidate;
        }
        catch
        {
            foreach (var (destination, previous) in installed)
            {
                try
                {
                    if (previous == null) File.Delete(destination);
                    else File.Move(previous, destination, overwrite: true);
                }
                catch (IOException) { rollbackFailed = true; }
                catch (UnauthorizedAccessException) { rollbackFailed = true; }
            }
            BuiltinWallpaperCatalog.ReloadLocalWallpapers();
            if (rollbackFailed) throw new IOException("部分素材无法还原，恢复前的副本保存在 " + stage);
            throw;
        }
        finally
        {
            if (!rollbackFailed && Directory.Exists(stage))
            {
                try { Directory.Delete(stage, recursive: true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        string StageFile(ZipArchiveEntry entry, string destination)
        {
            Directory.CreateDirectory(stage);
            string source = Path.Combine(stage, Guid.NewGuid().ToString("N"));
            entry.ExtractToFile(source);
            writes.Add((source, destination));
            return source;
        }
    }

    private static BackupContent Category(string name)
    {
        if (name is "WeatherApiKey" or "AutoStart" or "AutoShutdownEnabled" or "AutoShutdownTime" or
            "AutoShutdownRepeatDaily" or "CursorAppearance" or "LegacyCursorAppearance") return 0;
        if (name is "FavoriteThemes" or "FavoriteWallpapers") return BackupContent.Favorites;
        if (name.StartsWith("DesktopNote", StringComparison.Ordinal) || name == "DesktopReminderVersion") return BackupContent.Notes;
        if (name.StartsWith("CustomReminder", StringComparison.Ordinal) ||
            name.StartsWith("Sedentary", StringComparison.Ordinal) || name.StartsWith("WaterReminder", StringComparison.Ordinal) ||
            name == "WaterIntervalMinutes" ||
            name.StartsWith("Countdown", StringComparison.Ordinal) &&
            name is not ("CountdownDesktopX" or "CountdownDesktopY" or "CountdownOpacity" or "CountdownScale" or "CountdownSkin"))
            return BackupContent.Reminders;
        if (name.Contains("Wallpaper", StringComparison.Ordinal)) return BackupContent.Wallpapers;
        if (name.StartsWith("Window", StringComparison.Ordinal) || name.StartsWith("WeatherDesktop", StringComparison.Ordinal) ||
            name.StartsWith("WeatherTaskbar", StringComparison.Ordinal) || name.StartsWith("SystemMonitor", StringComparison.Ordinal) ||
            name is "WeatherOnTaskbar" or "WeatherOnDesktop" or "WeatherWidgetLayout" or "WeatherForecastOnHover" or
                "MonitorHistoryLayout" or "Monitors" or "RememberDisplayLayouts" or "ActiveDisplayLayout" or "DisplayLayouts" or
                "CountdownDesktopX" or "CountdownDesktopY" or "CountdownOpacity" or "CountdownScale" or "CountdownSkin" or "WidgetPositionsLocked")
            return BackupContent.Layouts;
        return BackupContent.Settings;
    }

    private static bool SafeName(string name) => !string.IsNullOrWhiteSpace(name) && name == Path.GetFileName(name) &&
        name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && name is not ("." or "..") &&
        !name.EndsWith(' ') && !name.EndsWith('.');

    private static bool WallpaperName(string name) => SafeName(name) &&
        Path.GetFileNameWithoutExtension(name) is { Length: 64 } hash && hash.All(Uri.IsHexDigit) &&
        Path.GetExtension(name) is ".jpg" or ".jpeg" or ".png" or ".bmp";

    private static void Write(ZipArchive zip, string name, string text)
    {
        using var writer = new StreamWriter(zip.CreateEntry(name).Open());
        writer.Write(text);
    }

    private static string Read(Dictionary<string, ZipArchiveEntry> entries, string name)
    {
        if (!entries.TryGetValue(name, out var entry) || entry.Length > 16 * 1024 * 1024)
            throw new InvalidDataException("备份缺少有效的 " + name);
        using var reader = new StreamReader(entry.Open());
        return reader.ReadToEnd();
    }
}
