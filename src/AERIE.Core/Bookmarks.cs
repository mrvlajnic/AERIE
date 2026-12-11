using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AERIE.Core;

/// One bookmark: where it goes, what the page called itself, and when it was
/// kept. The URL is stored in history identity form so two spellings of the
/// same page are one bookmark.
public sealed class Bookmark
{
    public string Url { get; set; } = "";
    public string Title { get; set; } = "";
    public DateTime Added { get; set; } = DateTime.Now;
}

public sealed class Bookmarks
{
    public List<Bookmark> Items { get; set; } = new();

    public Bookmark? Find(string url)
    {
        var key = Key(url);
        return key.Length == 0 ? null : Items.Find(b => Key(b.Url) == key);
    }

    public bool Contains(string url) => Find(url) != null;

    /// Adds the page, or removes it if it is already there. Returns true when
    /// it was added, false when it was removed (or could not be kept).
    public bool Toggle(string url, string title, DateTime when)
    {
        var key = Key(url);
        if (key.Length == 0) return false;
        var at = Items.FindIndex(b => Key(b.Url) == key);
        if (at >= 0) { Items.RemoveAt(at); return false; }
        Items.Add(new Bookmark { Url = key, Title = TitleFor(key, title), Added = when });
        return true;
    }

    /// Merges imported bookmarks, skipping URLs already kept. Returns how many
    /// were new.
    public int AddRange(IEnumerable<Bookmark> items)
    {
        var keys = new HashSet<string>(Items.Select(b => Key(b.Url)), StringComparer.Ordinal);
        int added = 0;
        foreach (var item in items)
        {
            var key = Key(item.Url);
            if (key.Length == 0 || !keys.Add(key)) continue;
            Items.Add(new Bookmark { Url = key, Title = TitleFor(key, item.Title), Added = item.Added });
            added++;
        }
        return added;
    }

    public bool Remove(string url)
    {
        var key = Key(url);
        int at = Items.FindIndex(b => Key(b.Url) == key);
        if (at < 0) return false;
        Items.RemoveAt(at);
        return true;
    }

    /// Brings an older file up to date: identity URLs, one entry per page and
    /// a title even when the page never gave one.
    public void Normalize()
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var kept = new List<Bookmark>(Items.Count);
        foreach (var item in Items)
        {
            var key = Key(item.Url);
            if (key.Length == 0 || !seen.Add(key)) continue;
            item.Url = key;
            item.Title = TitleFor(key, item.Title);
            kept.Add(item);
        }
        Items = kept;
    }

    static string Key(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "";
        var trimmed = url.Trim();
        if (trimmed.Equals("about:blank", StringComparison.OrdinalIgnoreCase)) return "";
        return History.Identity(trimmed);
    }

    public static string TitleFor(string url, string? title)
    {
        if (!string.IsNullOrWhiteSpace(title)) return title.Trim();
        return Uri.TryCreate(url, UriKind.Absolute, out var u) ? Address.Pretty(u) : url;
    }
}

/// Chrome, Edge and other Chromium browsers keep an internal `Bookmarks` JSON
/// file; their "Export bookmarks" command writes HTML. Both are accepted.
public static class BookmarkImport
{
    public static List<Bookmark> FromFile(string text)
    {
        var trimmed = text.TrimStart();
        return trimmed.StartsWith('{') ? Chromium(trimmed) : Html(trimmed);
    }

    public static List<Bookmark> Chromium(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var found = new List<Bookmark>();
        if (doc.RootElement.ValueKind == JsonValueKind.Object
            && doc.RootElement.TryGetProperty("roots", out var roots)
            && roots.ValueKind == JsonValueKind.Object)
        {
            foreach (var root in roots.EnumerateObject()) Walk(root.Value);
        }
        else Walk(doc.RootElement);
        return found;

        void Walk(JsonElement node)
        {
            if (node.ValueKind != JsonValueKind.Object) return;
            bool isUrl = node.TryGetProperty("type", out var type) && type.GetString() == "url";
            if (isUrl && node.TryGetProperty("url", out var urlElement)
                && urlElement.GetString() is { Length: > 0 } url)
            {
                var title = node.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null;
                var when = DateTime.Now;
                if (node.TryGetProperty("date_added", out var added))
                {
                    var raw = added.ValueKind == JsonValueKind.String ? added.GetString()
                        : added.ValueKind == JsonValueKind.Number ? added.GetRawText() : null;
                    if (long.TryParse(raw, out long micros) && micros > 0)
                    {
                        try { when = DateTime.FromFileTimeUtc(micros * 10).ToLocalTime(); } catch { }
                    }
                }
                found.Add(new Bookmark { Url = url, Title = title ?? "", Added = when });
            }
            if (node.TryGetProperty("children", out var children) && children.ValueKind == JsonValueKind.Array)
            {
                foreach (var child in children.EnumerateArray()) Walk(child);
            }
        }
    }

    static readonly Regex Link = new(
        @"<a\s[^>]*href\s*=\s*[""'](?<url>[^""']+)[""'][^>]*>(?<title>.*?)</a>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    static readonly Regex Added = new(
        @"\badd_date\s*=\s*[""'](?<when>\d+)[""']",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static List<Bookmark> Html(string html)
    {
        var found = new List<Bookmark>();
        foreach (Match link in Link.Matches(html))
        {
            var url = WebUtility.HtmlDecode(link.Groups["url"].Value);
            if (string.IsNullOrWhiteSpace(url)) continue;
            var title = WebUtility.HtmlDecode(Regex.Replace(link.Groups["title"].Value, "<.*?>", "")).Trim();
            var when = DateTime.Now;
            var added = Added.Match(link.Value);
            if (added.Success && long.TryParse(added.Groups["when"].Value, out long unix) && unix > 0)
            {
                try { when = DateTimeOffset.FromUnixTimeSeconds(unix).LocalDateTime; } catch { }
            }
            found.Add(new Bookmark { Url = url, Title = title, Added = when });
        }
        return found;
    }
}
