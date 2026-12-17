using AERIE.Core.Extensions;
using Xunit;

public class PermissionSummaryTests
{
    static Manifest Load(string json)
    {
        var folder = Path.Combine(Path.GetTempPath(), "aerie-manifest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            File.WriteAllText(Path.Combine(folder, "manifest.json"), json);
            return Manifest.Load(folder);
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void PermissionsAndSitesBecomeSentences()
    {
        var manifest = Load("""
        {
          "manifest_version": 3,
          "name": "Test",
          "permissions": ["history", "storage", "tabs", "weird_thing"],
          "host_permissions": ["*://*.example.com/*", "https://news.example.org/*"],
          "content_scripts": [{ "matches": ["https://blog.example.net/*"], "js": ["a.js"] }]
        }
        """);
        var lines = PermissionSummary.Describe(manifest);
        Assert.Contains("Read your browsing history", lines);
        Assert.Contains("Store its own data on this PC", lines);
        Assert.Contains("Read the titles and addresses of your open tabs", lines);
        Assert.Contains("weird thing", lines);
        Assert.Contains("Read and change your data on blog.example.net, example.com, news.example.org", lines);
    }

    [Fact]
    public void AllUrlsIsOneSentence()
    {
        var manifest = Load("""
        { "manifest_version": 3, "name": "All", "host_permissions": ["<all_urls>"] }
        """);
        Assert.Equal(new[] { "Read and change your data on all websites" }, PermissionSummary.Describe(manifest));
    }

    [Fact]
    public void Mv2HostPatternsAreNotRepeatedAsPermissions()
    {
        var manifest = Load("""
        { "manifest_version": 2, "name": "Old", "permissions": ["history", "https://example.com/*"] }
        """);
        var lines = PermissionSummary.Describe(manifest);
        Assert.Equal(2, lines.Count);
        Assert.Contains("Read your browsing history", lines);
        Assert.Contains("Read and change your data on example.com", lines);
    }

    [Fact]
    public void NothingAskedMeansNothingListed()
    {
        var manifest = Load("""
        { "manifest_version": 3, "name": "Quiet" }
        """);
        Assert.Empty(PermissionSummary.Describe(manifest));
    }

    [Fact]
    public void HttpsOnlyIsNamed()
    {
        var manifest = Load("""
        { "manifest_version": 3, "name": "Web", "host_permissions": ["https://*/*"] }
        """);
        Assert.Equal(new[] { "Read and change your data on all HTTPS websites" }, PermissionSummary.Describe(manifest));
    }
}
