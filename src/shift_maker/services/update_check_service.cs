// created by c4brky
using System;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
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
    public const string DirectDownloadUrl = "https://github.com/c4brky/SHIFT-APP/releases/latest/download/shiftmaker.exe";
    public const string ProfileUrl = "https://github.com/c4brky";
    public const string DiscordUrl = "https://discord.gg/f4sMMhKmkE";

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(4)
    };

    static UpdateCheckService()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("ShiftMaker-VersionCheck/2.1");
        Http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public static Version GetCurrentVersion()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        if (ver == null) return new Version(2, 1, 0);
        return new Version(ver.Major, ver.Minor, Math.Max(0, ver.Build));
    }

    public static async Task<UpdateCheckResult> CheckLatestVersionAsync(CancellationToken ct = default)
    {
        var current = GetCurrentVersion();
        try
        {
            Version? bestVersion = null;
            string? bestTagText = null;
            string bestUrl = ReleasesUrl;
            bool anySuccess = false;

            using (var resp = await Http.GetAsync("https://api.github.com/repos/c4brky/shift-maker/releases/latest", ct))
            {
                if (resp.IsSuccessStatusCode)
                {
                    anySuccess = true;
                    string json = await resp.Content.ReadAsStringAsync(ct);
                    using var doc = JsonDocument.Parse(json);
                    string? tag = doc.RootElement.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() : null;
                    string? htmlUrl = doc.RootElement.TryGetProperty("html_url", out var urlEl) ? urlEl.GetString() : null;
                    var parsed = ParseVersion(tag);
                    if (parsed != null)
                    {
                        bestVersion = parsed;
                        bestTagText = tag;
                        if (!string.IsNullOrWhiteSpace(htmlUrl)) bestUrl = htmlUrl;
                    }
                }
            }

            // Always inspect tags (up to 100) and pick the highest semver tag (e.g. v15.0.0 > v12.1.0 > v12.0.0)
            using (var tagResp = await Http.GetAsync("https://api.github.com/repos/c4brky/shift-maker/tags?per_page=100", ct))
            {
                if (tagResp.IsSuccessStatusCode)
                {
                    anySuccess = true;
                    string tagJson = await tagResp.Content.ReadAsStringAsync(ct);
                    using var tagDoc = JsonDocument.Parse(tagJson);
                    if (tagDoc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in tagDoc.RootElement.EnumerateArray())
                        {
                            string? tag = item.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null;
                            var parsed = ParseVersion(tag);
                            if (parsed != null && (bestVersion == null || parsed > bestVersion))
                            {
                                bestVersion = parsed;
                                bestTagText = tag;
                                bestUrl = $"{RepoUrl}/releases/tag/{Uri.EscapeDataString(tag!)}";
                            }
                        }
                    }
                }
            }

            if (anySuccess)
            {
                bool hasUpdate = bestVersion != null && bestVersion > current;
                return new UpdateCheckResult(true, current, bestVersion, bestTagText, hasUpdate, bestUrl);
            }
        }
        catch
        {
            // Offline or blocked: fail silently without affecting app usage
        }

        return new UpdateCheckResult(false, current, null, null, false, ReleasesUrl);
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
