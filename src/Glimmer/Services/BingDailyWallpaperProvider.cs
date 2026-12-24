using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Glimmer.Services;

/// <summary>从 Bing 当日首页图片接口获取壁纸，离线时使用最近一次缓存。</summary>
internal static class BingDailyWallpaperProvider
{
    internal sealed record Result(string Path, string Credit, bool FromCache);

    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(12),
    };

    private static readonly Uri ArchiveUri = new(
        "https://www.bing.com/HPImageArchive.aspx?format=js&idx=0&n=1&mkt=zh-CN");
    private static readonly Uri BingOrigin = new("https://www.bing.com");

    public static async Task<Result?> GetAsync(string directory, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(directory);

        try
        {
            string json = await Client.GetStringAsync(ArchiveUri, cancellationToken);
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement image = document.RootElement.GetProperty("images")[0];
            string date = image.GetProperty("startdate").GetString() ?? string.Empty;
            string relativeUrl = image.GetProperty("url").GetString() ?? string.Empty;
            string credit = image.TryGetProperty("copyright", out JsonElement copyright)
                ? copyright.GetString() ?? string.Empty
                : string.Empty;

            if (date.Length != 8 || !date.All(char.IsDigit) ||
                !Uri.TryCreate(BingOrigin, relativeUrl, out Uri? imageUri) ||
                imageUri.Scheme != Uri.UriSchemeHttps ||
                !string.Equals(imageUri.Host, BingOrigin.Host, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Bing 图片地址无效");

            string path = Path.Combine(directory, $"bing-{date}.jpg");
            if (!File.Exists(path))
            {
                byte[] bytes = await Client.GetByteArrayAsync(imageUri, cancellationToken);
                if (bytes.Length < 3 || bytes.Length > 20_000_000 ||
                    bytes[0] != 0xFF || bytes[1] != 0xD8 || bytes[2] != 0xFF)
                    throw new InvalidDataException("Bing 图片格式无效");

                string temp = path + ".download";
                try
                {
                    await File.WriteAllBytesAsync(temp, bytes, cancellationToken);
                    File.Move(temp, path, true);
                }
                finally
                {
                    try { File.Delete(temp); } catch { }
                }
            }

            return new Result(path, credit, false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            string? cached = Directory.EnumerateFiles(directory, "bing-*.jpg")
                .OrderByDescending(Path.GetFileName)
                .FirstOrDefault();
            return cached == null ? null : new Result(cached, string.Empty, true);
        }
    }

    public static string? LatestCachedPath(string directory)
    {
        if (!Directory.Exists(directory)) return null;
        return Directory.EnumerateFiles(directory, "bing-*.jpg")
            .OrderByDescending(Path.GetFileName)
            .FirstOrDefault();
    }
}
