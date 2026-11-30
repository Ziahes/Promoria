using System.Net.Http.Headers;
using System.Text.Json;

namespace Promoria.Services;

/// <summary>A downloadable file from a release.</summary>
public sealed record UpdateAsset(string Name, string Url, long Size);

/// <summary>Result of looking for a newer release on GitHub.</summary>
public sealed record UpdateInfo(
    string LatestTag,
    string ReleaseUrl,
    bool IsNewer,
    UpdateAsset? Installer = null,
    UpdateAsset? Portable = null);

/// <summary>Checks GitHub for a Promoria version newer than the one running.</summary>
public static class UpdateChecker
{
    public const string Repository = "Ziahes/Promoria";
    public const string ReleasesUrl = $"https://github.com/{Repository}/releases";

    public static async Task<UpdateInfo> CheckAsync(HttpClient http, Version current, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{Repository}/releases/latest");
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("Promoria", Normalize(current).ToString()));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"GitHub {(int)response.StatusCode} {response.ReasonPhrase}");

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var root = doc.RootElement;

        var tag = GetString(root, "tag_name") ?? string.Empty;
        var url = GetString(root, "html_url") ?? ReleasesUrl;

        var isNewer = Version.TryParse(tag.TrimStart('v', 'V'), out var latest)
                      && Normalize(latest) > Normalize(current);

        // Release files: the installer (Promoria-Setup-…-win-x64.exe) and the portable zip (Promoria-v…-win-x64.zip).
        UpdateAsset? installer = null, portable = null;
        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        {
            foreach (var asset in assets.EnumerateArray())
            {
                var name = GetString(asset, "name");
                var download = GetString(asset, "browser_download_url");
                if (name is null || download is null)
                    continue;

                var size = asset.TryGetProperty("size", out var s) && s.TryGetInt64(out var bytes) ? bytes : 0;
                var item = new UpdateAsset(name, download, size);

                if (name.StartsWith("Promoria-Setup-", StringComparison.OrdinalIgnoreCase)
                    && name.EndsWith("-win-x64.exe", StringComparison.OrdinalIgnoreCase))
                    installer = item;
                else if (name.StartsWith("Promoria-v", StringComparison.OrdinalIgnoreCase)
                         && name.EndsWith("-win-x64.zip", StringComparison.OrdinalIgnoreCase))
                    portable = item;
            }
        }

        return new UpdateInfo(tag, url, isNewer, installer, portable);
    }

    private static string? GetString(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(v.Build, 0));
}
