namespace AERIE.Core.Extensions;

/// Turns a manifest's permission strings into the sentences a person can judge
/// before adding an extension. Site patterns are reduced to the sites they
/// actually cover; unknown permissions are shown as written, never hidden.
public static class PermissionSummary
{
    public static IReadOnlyList<string> Describe(Manifest manifest)
    {
        var lines = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var permission in manifest.Permissions)
        {
            if (IsHostPattern(permission)) continue;
            var text = DescribePermission(permission);
            if (seen.Add(text)) lines.Add(text);
        }

        var hosts = manifest.HostPermissions
            .Concat(manifest.ContentScripts.SelectMany(c => c.Matches));
        var sites = DescribeHosts(hosts);
        if (sites != null && seen.Add(sites)) lines.Add(sites);
        return lines;
    }

    public static string DescribePermission(string permission) => permission switch
    {
        "tabs" => "Read the titles and addresses of your open tabs",
        "history" => "Read your browsing history",
        "bookmarks" => "Read and change your bookmarks",
        "cookies" => "Read and change your cookies on sites you visit",
        "storage" => "Store its own data on this PC",
        "unlimitedStorage" => "Store an unlimited amount of data on this PC",
        "downloads" => "Manage your downloads",
        "notifications" => "Show notifications",
        "alarms" => "Run scheduled background tasks",
        "activeTab" => "Act on the current tab when you click it",
        "scripting" => "Run scripts in pages",
        "declarativeNetRequest" => "Block network requests",
        "declarativeNetRequestWithHostAccess" => "Block network requests on sites it can access",
        "declarativeNetRequestFeedback" => "See why network requests were blocked",
        "webRequest" => "Observe network requests",
        "webRequestBlocking" => "Block network requests",
        "contextMenus" => "Add items to the right-click menu",
        "clipboardRead" => "Read your clipboard",
        "clipboardWrite" => "Write to your clipboard",
        "geolocation" => "Detect your location",
        "camera" => "Use your camera",
        "microphone" => "Use your microphone",
        "management" => "Manage your other extensions",
        "privacy" => "Change privacy settings",
        "nativeMessaging" => "Talk to programs installed on this PC",
        "proxy" => "Control your proxy settings",
        "topSites" => "Read your most visited sites",
        "tts" => "Speak text out loud",
        "webNavigation" => "See which pages you visit and when",
        "fontSettings" => "Change website font settings",
        "browsingData" => "Clear your browsing data",
        "session" => "Store data for the current browser session",
        "sidePanel" => "Show a side panel",
        "idle" => "Know when you are idle",
        "power" => "Know when the PC is awake or asleep",
        "system.cpu" => "Know how busy the CPU is",
        "system.memory" => "Know how much memory is free",
        "system.storage" => "Know how much storage is free",
        "system.display" => "Know about your displays",
        "offscreen" => "Run a hidden page in the background",
        "debugger" => "Attach a debugger to pages",
        "desktopCapture" => "Capture your screen",
        "pageCapture" => "Save pages as MHTML",
        "tabCapture" => "Capture tab video or audio",
        "webAuthenticationProxy" => "Act as a passkey or security key provider",
        _ => permission.Replace('_', ' '),
    };

    static bool IsHostPattern(string permission) =>
        permission.Contains("://", StringComparison.Ordinal) || permission == "<all_urls>";

    static string? DescribeHosts(IEnumerable<string> patterns)
    {
        bool all = false, https = false, http = false, file = false;
        var sites = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in patterns)
        {
            var pattern = raw.Trim().ToLowerInvariant();
            if (pattern.Length == 0) continue;
            if (pattern == "<all_urls>") { all = true; continue; }
            int split = pattern.IndexOf("://", StringComparison.Ordinal);
            if (split < 0) continue;
            var scheme = pattern[..split];
            var rest = pattern[(split + 3)..];
            int slash = rest.IndexOf('/');
            var host = slash >= 0 ? rest[..slash] : rest;
            if (scheme == "file") { file = true; continue; }
            if (host is "*" or "")
            {
                if (scheme == "https") https = true;
                else if (scheme == "http") http = true;
                else all = true;
                continue;
            }
            if (host.StartsWith("*.", StringComparison.Ordinal)) host = host[2..];
            if (host.Length > 0) sites.Add(host);
        }

        var parts = new List<string>();
        if (all || (https && http))
            parts.Add("all websites");
        else
        {
            if (https) parts.Add("all HTTPS websites");
            if (http) parts.Add("all HTTP websites");
        }
        if (sites.Count > 0)
        {
            var list = string.Join(", ", sites.Take(5));
            if (sites.Count > 5) list += $" and {sites.Count - 5} more sites";
            parts.Add(list);
        }
        if (file) parts.Add("files on your computer");
        if (parts.Count == 0) return null;
        return "Read and change your data on " + string.Join("; ", parts);
    }
}
