using System;
using System.Collections.Generic;
using System.Linq;
using Glimmer.Services;

namespace Glimmer.Models;

/// <summary>内置壁纸的固定展示顺序；索引 0 是联网的 Bing 每日壁纸。</summary>
public static class BuiltinWallpaperCatalog
{
    public static readonly IReadOnlyList<string> Files = new[]
    {
        "128C236AFF9346C320D730B66FF624EF.jpg",
        "wallhaven-3l25ov.jpg",
        "wallhaven-3qg7dy.png",
        "wallhaven-3qgm19_2560x1080.png",
        "wallhaven-5y6679.jpg",
        "wallhaven-6l2rgq.jpg",
        "wallhaven-96w2g8.jpg",
        "wallhaven-d8633m.jpg",
        "wallhaven-gwvl27.jpg",
        "wallhaven-m3lz2y_2560x1080.png",
        "wallhaven-m3y67m.jpg",
        "wallhaven-ogweom.jpg",
        "wallhaven-ogww6l.jpg",
        "wallhaven-po5x6e.jpg",
        "wallhaven-qr5e9r.jpg",
        "wallhaven-qz36xl_2560x1080.png",
        "wallhaven-vp33k5.jpg",
        "wallhaven-we5k2p.jpg",
        "wallhaven-wem6mp.png",
        "wallhaven-xew21l.jpg",
        "40F57855D67041CDDF5A2535F3DF0E67.png",
        "wallhaven-1k6ljv.jpg",
        "wallhaven-1kewy3.jpg",
        "wallhaven-1kj9y1.jpg",
        "wallhaven-1pw769.jpg",
        "wallhaven-1qdz21.png",
        "wallhaven-1qlrjw.png",
        "wallhaven-1qlxl3.jpg",
        "wallhaven-2y2ymx.jpg",
        "wallhaven-2yl6px.jpg",
        "wallhaven-2ymp5g.png",
        "wallhaven-3q9qky.png",
        "wallhaven-3z2med.jpg",
        "wallhaven-3z2r23.png",
        "wallhaven-4dd8o4.jpg",
        "wallhaven-5gk8y8.png",
        "wallhaven-6lkdmq.jpg",
        "wallhaven-6o2zqx.jpg",
        "wallhaven-732329.jpg",
        "wallhaven-8gpd82.jpg",
        "wallhaven-8xv35o.jpg",
        "wallhaven-dpqjwj.jpg",
        "wallhaven-e7wxwl.png",
        "wallhaven-ey7prw.jpg",
        "wallhaven-jer7jw.png",
        "wallhaven-jerwwy.jpg",
        "wallhaven-jxqok5.jpg",
        "wallhaven-k8r296.jpg",
        "wallhaven-l315vy.png",
        "wallhaven-l3peqp.png",
        "wallhaven-mlrk29.jpg",
        "wallhaven-nmmvvk.jpg",
        "wallhaven-o3z85l.png",
        "wallhaven-o561j7.jpg",
        "wallhaven-o5rjq9.png",
        "wallhaven-ogx5y9.jpg",
        "wallhaven-p96odm.png",
        "wallhaven-qr5g5d.jpg",
        "wallhaven-qr5ld5.jpg",
        "wallhaven-wqdglr.jpg",
        "wallhaven-x69x1o.jpg",
        "wallhaven-x6ypl3.png",
        "wallhaven-xewjkv.jpg",
        "wallhaven-yqjdpd.jpg",
        "wallhaven-yxrkm7.png",
        "wallhaven-z8yp3w.jpg",
        "wallhaven-zp2o2g.png",
        "wallhaven-zyxvqy.jpg",
    };

    private static LocalWallpaper[] _local = LocalWallpaperStore.Load();
    public static void ReloadLocalWallpapers() => _local = LocalWallpaperStore.Load();
    public static bool IsLocal(int index) => index > Files.Count && index < Count;
    public static string? LocalImagePath(int index) => IsLocal(index)
        ? LocalWallpaperStore.ImagePath(_local[index - Files.Count - 1]) : null;
    public static Uri PreviewUri(int index) => IsLocal(index)
        ? new Uri(LocalWallpaperStore.ThumbnailPath(_local[index - Files.Count - 1]))
        : new Uri($"pack://application:,,,/data/wallpaper-thumbs/{System.IO.Path.GetFileNameWithoutExtension(Files[index - 1])}.jpg");
    public static string LocalName(int index) => _local[index - Files.Count - 1].Name;
    public static int Count => Files.Count + 1 + _local.Length;

    public static string Key(int index) => index == 0 ? "__bing__"
        : IsLocal(index) ? "local/" + _local[index - Files.Count - 1].FileName : Files[index - 1];

    internal static int[] RotationCandidates(ICollection<string> excluded, ICollection<string> favorites, bool favoritesOnly) =>
        Enumerable.Range(0, Count)
            .Where(i => !excluded.Contains(Key(i)))
            .Where(i => !favoritesOnly || favorites.Contains(Key(i))).ToArray();

    public static int? NextIndex(int current, ICollection<string> excluded,
        ICollection<string> favorites, bool favoritesOnly, bool random)
    {
        int[] candidates = RotationCandidates(excluded, favorites, favoritesOnly);
        if (candidates.Length == 0) return null;
        if (!random) return candidates.FirstOrDefault(i => i > current, candidates[0]);
        int[] others = candidates.Where(i => i != current).ToArray();
        return others.Length == 0 ? candidates[0] : others[Random.Shared.Next(others.Length)];
    }

    public static string DisplayName(int index) => IsLocal(index) ? LocalName(index) : BuiltinDisplayName(index);

    private static string BuiltinDisplayName(int index) => index == 0
        ? "Bing 每日壁纸"
        : $"内置壁纸 {index:00}";

    public static Uri ResourceUri(int index)
    {
        if (index <= 0 || index > Files.Count) throw new ArgumentOutOfRangeException(nameof(index));
        return new Uri($"pack://application:,,,/data/wallpapers/{Files[index - 1]}");
    }
}
