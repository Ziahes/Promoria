using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using SkiaSharp;

namespace Promoria.Services;

/// <summary>What Promoria takes from a GitHub repository. The logo is a local copy, or null if none was found.</summary>
public sealed record GitHubInfo(string Name, string Description, string Url, string? LogoPath);

/// <summary>The repository does not exist, or it is private.</summary>
public sealed class RepositoryNotFoundException() : Exception("Repository not found");

/// <summary>
/// Fills in a project from a public GitHub repository: its name, description and address, and its logo,
/// looked for among the repository's images named like a logo or an icon. Uses GitHub's public API, no account.
/// </summary>
public static partial class GitHubImport
{
    private const long MaxLogoBytes = 2_000_000;

    private static readonly HttpClient Http = CreateClient();

    private static readonly string LogoFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Promoria", "logos");

    /// <summary>The owner and repository in an address such as https://github.com/Ziahes/Skywave.</summary>
    public static (string Owner, string Repo)? Parse(string? address)
    {
        var match = RepositoryAddress().Match(address ?? "");
        if (!match.Success)
            return null;

        var repo = match.Groups[2].Value;
        if (repo.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
            repo = repo[..^4];
        return (match.Groups[1].Value, repo);
    }

    public static async Task<GitHubInfo> FetchAsync(string owner, string repo, CancellationToken cancellationToken)
    {
        using var info = await GetJsonAsync($"https://api.github.com/repos/{owner}/{repo}", cancellationToken);
        var root = info.RootElement;
        var name = root.GetProperty("name").GetString() ?? repo;
        var description = root.TryGetProperty("description", out var d) ? d.GetString() ?? "" : "";
        var url = root.GetProperty("html_url").GetString() ?? $"https://github.com/{owner}/{repo}";
        var branch = root.GetProperty("default_branch").GetString() ?? "main";

        string? logo = null;
        try
        {
            logo = await FindLogoAsync(owner, repo, branch, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The name and description are still useful without a logo.
        }

        return new GitHubInfo(name, description.Trim(), url, logo);
    }

    /// <summary>
    /// The repository's best image named like a logo or an icon: PNG first, then the ones in an assets folder,
    /// then the biggest. It is downloaded and checked to be a picture Promoria can show.
    /// </summary>
    private static async Task<string?> FindLogoAsync(string owner, string repo, string branch, CancellationToken cancellationToken)
    {
        using var tree = await GetJsonAsync(
            $"https://api.github.com/repos/{owner}/{repo}/git/trees/{Uri.EscapeDataString(branch)}?recursive=1", cancellationToken);

        var candidates = new List<(string Path, long Size, int Score)>();
        foreach (var item in tree.RootElement.GetProperty("tree").EnumerateArray())
        {
            if (item.GetProperty("type").GetString() != "blob" || item.GetProperty("path").GetString() is not { } path)
                continue;

            var file = System.IO.Path.GetFileName(path).ToLowerInvariant();
            var extension = System.IO.Path.GetExtension(file);
            var size = item.TryGetProperty("size", out var s) ? s.GetInt64() : 0;
            if (extension is not (".png" or ".jpg" or ".jpeg" or ".ico") || size is <= 0 or > MaxLogoBytes)
                continue;
            if (!file.Contains("logo") && !file.Contains("icon"))
                continue;

            var lower = path.ToLowerInvariant();
            if (lower.Contains("node_modules") || lower.Contains("/obj/") || lower.Contains("/bin/") || lower.Contains("test"))
                continue;

            var score = (extension == ".png" ? 4 : 0) + (file.Contains("logo") ? 2 : 0) + (lower.Contains("assets") ? 1 : 0);
            candidates.Add((path, size, score));
        }

        foreach (var (path, _, _) in candidates.OrderByDescending(c => c.Score).ThenByDescending(c => c.Size).Take(3))
        {
            var raw = $"https://raw.githubusercontent.com/{owner}/{repo}/{Uri.EscapeDataString(branch)}/"
                      + string.Join('/', path.Split('/').Select(Uri.EscapeDataString));
            var bytes = await Http.GetByteArrayAsync(raw, cancellationToken);
            using (var bitmap = SKBitmap.Decode(bytes))
            {
                // Too small to look good as a logo.
                if (bitmap is null || Math.Min(bitmap.Width, bitmap.Height) < 64)
                    continue;
            }

            Directory.CreateDirectory(LogoFolder);
            var local = System.IO.Path.Combine(LogoFolder, $"{owner}-{repo}{System.IO.Path.GetExtension(path).ToLowerInvariant()}");
            await File.WriteAllBytesAsync(local, bytes, cancellationToken);
            return local;
        }

        return null;
    }

    private static async Task<JsonDocument> GetJsonAsync(string url, CancellationToken cancellationToken)
    {
        using var response = await Http.GetAsync(url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new RepositoryNotFoundException();
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        // GitHub's API refuses requests without a user agent.
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Promoria", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    [GeneratedRegex(@"github\.com[/:]([A-Za-z0-9-]+)/([A-Za-z0-9._-]+)", RegexOptions.IgnoreCase)]
    private static partial Regex RepositoryAddress();
}
