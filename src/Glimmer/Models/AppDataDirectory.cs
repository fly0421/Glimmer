using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Glimmer.Models;

internal static class AppDataDirectory
{
    internal static string Resolve()
    {
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string previous = Path.Combine(roaming, "DesktopFX");
        string current = Path.Combine(roaming, "Glimmer");
        try { Migrate(previous, current); }
        catch
        {
            // Keep existing settings usable if the filesystem cannot be migrated.
            if (!File.Exists(Path.Combine(current, "settings.json")) && Directory.Exists(previous)) return previous;
        }
        return current;
    }

    internal static void Migrate(string previous, string current)
    {
        string marker = Path.Combine(current, ".legacy-migration-complete");
        if (Directory.Exists(previous) && !File.Exists(marker))
        {
            if (!Directory.Exists(current)) Directory.Move(previous, current);
            else CopyMissing(previous, current); // Existing Glimmer files always win; retain the old folder as a backup.
        }
        if (!Directory.Exists(current)) return;
        foreach (string file in new[] { "settings.json", "wallpaper-state.json" })
        {
            string path = Path.Combine(current, file);
            if (!File.Exists(path)) continue;
            JsonNode? root;
            try { root = JsonNode.Parse(File.ReadAllText(path)); }
            catch (JsonException) { continue; }
            bool changed = RewritePaths(root, Path.GetFullPath(previous), Path.GetFullPath(current));
            if (!changed) continue;
            string temporary = path + ".migration.tmp";
            File.WriteAllText(temporary, root!.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, path, true);
        }
        if (!File.Exists(marker)) File.WriteAllText(marker, "DesktopFX to Glimmer migration completed.");
    }

    private static void CopyMissing(string source, string destination)
    {
        Directory.CreateDirectory(destination);
        foreach (string file in Directory.EnumerateFiles(source))
        {
            string target = Path.Combine(destination, Path.GetFileName(file));
            if (!File.Exists(target)) File.Copy(file, target);
        }
        foreach (string directory in Directory.EnumerateDirectories(source))
        {
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) continue;
            CopyMissing(directory, Path.Combine(destination, Path.GetFileName(directory)));
        }
    }

    private static bool RewritePaths(JsonNode? node, string previous, string current)
    {
        bool changed = false;
        if (node is JsonObject obj)
        {
            foreach (var entry in System.Linq.Enumerable.ToArray(obj))
            {
                if (TryRewrite(entry.Value, previous, current, out string? value)) { obj[entry.Key] = value; changed = true; }
                else changed |= RewritePaths(entry.Value, previous, current);
            }
        }
        else if (node is JsonArray array)
        {
            for (int i = 0; i < array.Count; i++)
            {
                if (TryRewrite(array[i], previous, current, out string? value)) { array[i] = value; changed = true; }
                else changed |= RewritePaths(array[i], previous, current);
            }
        }
        return changed;
    }

    private static bool TryRewrite(JsonNode? node, string previous, string current, out string? result)
    {
        result = null;
        if (node is not JsonValue value || !value.TryGetValue<string>(out string? text) || text == null) return false;
        if (!text.Equals(previous, StringComparison.OrdinalIgnoreCase)
            && !text.StartsWith(previous + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) return false;
        result = current + text[previous.Length..];
        return true;
    }
}
