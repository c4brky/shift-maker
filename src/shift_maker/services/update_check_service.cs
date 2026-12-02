// created by c4brky
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ShiftMaker.Services;

public sealed record UpdateCheckResult(
    bool CheckedSuccessfully,
    Version CurrentVersion,
    Version? LatestVersion,
    string? LatestTagText,
    bool IsUpdateAvailable,
    string? ReleaseUrl)
{
    public string CurrentVersionText => $"v{CurrentVersion.Major}.{CurrentVersion.Minor}.{Math.Max(0, CurrentVersion.Build)}";
    public string LatestVersionText => LatestVersion != null
        ? $"v{LatestVersion.Major}.{LatestVersion.Minor}.{Math.Max(0, LatestVersion.Build)}"
        : (string.IsNullOrWhiteSpace(LatestTagText) ? "—" : LatestTagText);
}

public static class UpdateCheckService
{
    public const string RepoUrl = "https://github.com/c4brky/shift-maker";
    public const string ReleasesUrl = "https://github.com/c4brky/shift-maker/releases";
    public const string DirectDownloadUrl = "https://github.com/c4brky/shift-maker/releases/latest/download/shiftmaker.exe";
    public const string ProfileUrl = "https://github.com/c4brky";
    public const string DiscordUrl = "https://discord.gg/f4sMMhKmkE";

    private static readonly SocketsHttpHandler ApiHandler = new()
    {
        AutomaticDecompression = DecompressionMethods.All,
        ConnectTimeout = TimeSpan.FromSeconds(8),
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        UseProxy = true
    };

    private static readonly SocketsHttpHandler NoRedirectHandler = new()
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.All,
        ConnectTimeout = TimeSpan.FromSeconds(8),
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        UseProxy = true
    };

    private static readonly HttpClient Http = new(ApiHandler)
    {
        Timeout = TimeSpan.FromSeconds(12)
    };

    private static readonly HttpClient NoRedirectHttp = new(NoRedirectHandler)
    {
        Timeout = TimeSpan.FromSeconds(12)
    };

    private static readonly Regex TagHrefRegex = new(
        @"/releases/tag/(?<tag>[^""'\s<>]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    static UpdateCheckService()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("ShiftMaker-VersionCheck/3.7");
        Http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        Http.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue { NoCache = true };

        NoRedirectHttp.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) ShiftMaker/3.7");
        NoRedirectHttp.DefaultRequestHeaders.CacheControl = new CacheControlHeaderValue { NoCache = true };
    }

    public static Version GetCurrentVersion()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver == null) return new Version(3, 7, 0);
        return new Version(ver.Major, ver.Minor, Math.Max(0, ver.Build));
    }

    public static async Task<UpdateCheckResult> CheckLatestVersionAsync(CancellationToken ct = default)
    {
        var current = GetCurrentVersion();
        Version? bestVersion = null;
        string? bestTagText = null;
        string bestUrl = ReleasesUrl;
        bool anySuccess = false;

        void ConsiderCandidate(string? tag, string? url)
        {
            var parsed = ParseVersion(tag);
            if (parsed != null && (bestVersion == null || parsed > bestVersion))
            {
                bestVersion = parsed;
                bestTagText = tag;
                if (!string.IsNullOrWhiteSpace(url)) bestUrl = url;
            }
        }

        // 1. Query GitHub REST API (latest release + tags) in parallel
        var releaseTask = TryFetchLatestReleaseApiAsync(ct);
        var tagsTask = TryFetchTagsApiAsync(ct);
        await Task.WhenAll(releaseTask, tagsTask);

        var releaseRes = await releaseTask;
        if (releaseRes.Success)
        {
            anySuccess = true;
            ConsiderCandidate(releaseRes.Tag, releaseRes.Url);
        }

        var tagsRes = await tagsTask;
        if (tagsRes.Success)
        {
            anySuccess = true;
            ConsiderCandidate(tagsRes.Tag, tagsRes.Url);
        }

        // 2. Fallback to rate-limit-free GitHub web redirect / tags page if API failed (e.g. 403 rate limit)
        if (!anySuccess)
        {
            var webLatest = await TryFetchLatestReleaseWebRedirectAsync(ct);
            if (webLatest.Success)
            {
                anySuccess = true;
                ConsiderCandidate(webLatest.Tag, webLatest.Url);
            }
            else
            {
                var webTags = await TryFetchTagsWebHtmlAsync(ct);
                if (webTags.Success)
                {
                    anySuccess = true;
                    ConsiderCandidate(webTags.Tag, webTags.Url);
                }
            }
        }

        if (anySuccess)
        {
            bool hasUpdate = bestVersion != null && bestVersion > current;
            return new UpdateCheckResult(true, current, bestVersion, bestTagText, hasUpdate, bestUrl);
        }

        return new UpdateCheckResult(false, current, null, null, false, ReleasesUrl);
    }

    private static async Task<(bool Success, string? Tag, string? Url)> TryFetchLatestReleaseApiAsync(CancellationToken ct)
    {
        try
        {
            using var resp = await Http.GetAsync("https://api.github.com/repos/c4brky/shift-maker/releases/latest", ct);
            if (!resp.IsSuccessStatusCode) return (false, null, null);

            string json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            string? tag = doc.RootElement.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() : null;
            string? htmlUrl = doc.RootElement.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString() : null;
            return (true, tag, htmlUrl);
        }
        catch
        {
            return (false, null, null);
        }
    }

    private static async Task<(bool Success, string? Tag, string? Url)> TryFetchTagsApiAsync(CancellationToken ct)
    {
        try
        {
            using var resp = await Http.GetAsync("https://api.github.com/repos/c4brky/shift-maker/tags?per_page=100", ct);
            if (!resp.IsSuccessStatusCode) return (false, null, null);

            string tagJson = await resp.Content.ReadAsStringAsync(ct);
            using var tagDoc = JsonDocument.Parse(tagJson);
            if (tagDoc.RootElement.ValueKind != JsonValueKind.Array) return (false, null, null);

            Version? best = null;
            string? bestTag = null;
            string? bestUrl = null;

            foreach (var item in tagDoc.RootElement.EnumerateArray())
            {
                string? tag = item.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null;
                var parsed = ParseVersion(tag);
                if (parsed != null && (best == null || parsed > best))
                {
                    best = parsed;
                    bestTag = tag;
                    bestUrl = $"{RepoUrl}/releases/tag/{Uri.EscapeDataString(tag!)}";
                }
            }

            return (true, bestTag, bestUrl);
        }
        catch
        {
            return (false, null, null);
        }
    }

    private static async Task<(bool Success, string? Tag, string? Url)> TryFetchLatestReleaseWebRedirectAsync(CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Head, $"{ReleasesUrl}/latest");
            using var resp = await NoRedirectHttp.SendAsync(req, ct);

            if ((int)resp.StatusCode is >= 300 and < 400 && resp.Headers.Location != null)
            {
                string location = resp.Headers.Location.IsAbsoluteUri
                    ? resp.Headers.Location.AbsoluteUri
                    : $"{RepoUrl}{resp.Headers.Location}";

                var match = TagHrefRegex.Match(location);
                if (match.Success)
                {
                    string tag = Uri.UnescapeDataString(match.Groups["tag"].Value);
                    return (true, tag, location);
                }

                // Repo reachable, no releases yet (redirected to /releases)
                if (location.EndsWith("/releases", StringComparison.OrdinalIgnoreCase))
                    return (true, null, ReleasesUrl);
            }
            else if (resp.IsSuccessStatusCode)
            {
                return (true, null, ReleasesUrl);
            }
        }
        catch
        {
            // Ignore and let HTML fallback run
        }

        return (false, null, null);
    }

    private static async Task<(bool Success, string? Tag, string? Url)> TryFetchTagsWebHtmlAsync(CancellationToken ct)
    {
        try
        {
            using var resp = await NoRedirectHttp.GetAsync($"{RepoUrl}/tags", ct);
            if (!resp.IsSuccessStatusCode) return (false, null, null);

            string html = await resp.Content.ReadAsStringAsync(ct);
            Version? best = null;
            string? bestTag = null;
            string? bestUrl = null;

            foreach (Match m in TagHrefRegex.Matches(html))
            {
                string rawTag = Uri.UnescapeDataString(m.Groups["tag"].Value);
                var parsed = ParseVersion(rawTag);
                if (parsed != null && (best == null || parsed > best))
                {
                    best = parsed;
                    bestTag = rawTag;
                    bestUrl = $"{RepoUrl}/releases/tag/{Uri.EscapeDataString(rawTag)}";
                }
            }

            return (true, bestTag, bestUrl);
        }
        catch
        {
            return (false, null, null);
        }
    }

    private static Version? ParseVersion(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string cleaned = raw.Trim().TrimStart('v', 'V');
        int dashIdx = cleaned.IndexOf('-');
        if (dashIdx > 0) cleaned = cleaned[..dashIdx];
        if (!Version.TryParse(cleaned, out var v)) return null;
        return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
    }
}
