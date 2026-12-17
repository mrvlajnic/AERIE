using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace AERIE;

sealed record ReleaseInfo(Version Version, string Url, string Tag);

/// Notify-only update check: asks GitHub for the latest release and opens its
/// page. Nothing is downloaded or installed, and nothing runs until the user
/// presses the button.
static class Updates
{
    static readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(10) };

    public static Version Current
    {
        get
        {
            var v = typeof(Updates).Assembly.GetName().Version ?? new Version(1, 0, 0);
            return new Version(v.Major, v.Minor, Math.Max(0, v.Build));
        }
    }

    public static async Task<ReleaseInfo> Latest()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://api.github.com/repos/mrvlajnic/AERIE/releases/latest");
        request.Headers.UserAgent.ParseAdd("AERIE/" + Current);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return new ReleaseInfo(Current, "https://github.com/mrvlajnic/AERIE/releases", "");
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;
        var tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        var url = root.TryGetProperty("html_url", out var u) ? u.GetString() ?? "" : "";
        if (string.IsNullOrWhiteSpace(url)) url = "https://github.com/mrvlajnic/AERIE/releases";
        var version = Parse(tag) ?? throw new InvalidOperationException("The latest release has no version tag.");
        return new ReleaseInfo(version, url, tag);
    }

    public static Version? Parse(string tag)
    {
        var text = tag.Trim();
        if (text.StartsWith("v", StringComparison.OrdinalIgnoreCase)) text = text[1..];
        int dash = text.IndexOf('-');
        if (dash >= 0) text = text[..dash];
        return Version.TryParse(text, out var v) ? new Version(v.Major, v.Minor, Math.Max(0, v.Build)) : null;
    }
}
