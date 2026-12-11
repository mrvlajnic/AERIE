using AERIE.Core;
using Microsoft.Data.Sqlite;
using Xunit;

public class HistoryImportTests
{
    static string TempDatabase() =>
        Path.Combine(Path.GetTempPath(), "aerie-history-" + Guid.NewGuid().ToString("N") + ".sqlite");

    static void Exec(string path, params string[] statements)
    {
        using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        connection.Open();
        foreach (var statement in statements)
        {
            using var command = connection.CreateCommand();
            command.CommandText = statement;
            command.ExecuteNonQuery();
        }
    }

    [Fact]
    public void ChromiumReadsUrlsAndSkipsNonWebRows()
    {
        var path = TempDatabase();
        var micros = DateTime.UtcNow.ToFileTimeUtc() / 10;
        try
        {
            Exec(path,
                "CREATE TABLE urls (url TEXT, title TEXT, visit_count INTEGER, last_visit_time INTEGER)",
                $"INSERT INTO urls VALUES ('https://example.com/a', 'A', 3, {micros})",
                "INSERT INTO urls VALUES ('chrome://settings', 'Settings', 9, 0)");
            var visits = HistoryImport.Chromium(path);
            Assert.Single(visits);
            Assert.Equal("https://example.com/a", visits[0].Url);
            Assert.Equal("A", visits[0].Title);
            Assert.Equal(3, visits[0].Count);
            Assert.True(visits[0].Last.Year >= DateTime.Now.Year - 1);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void FirefoxReadsPlacesAndBookmarks()
    {
        var path = TempDatabase();
        var micros = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000;
        try
        {
            Exec(path,
                "CREATE TABLE moz_places (id INTEGER PRIMARY KEY, url TEXT, title TEXT, visit_count INTEGER, last_visit_date INTEGER)",
                "CREATE TABLE moz_bookmarks (id INTEGER PRIMARY KEY, type INTEGER, fk INTEGER, title TEXT, dateAdded INTEGER)",
                $"INSERT INTO moz_places VALUES (1, 'https://example.com/a', 'A', 4, {micros})",
                $"INSERT INTO moz_bookmarks VALUES (1, 1, 1, 'Saved A', {micros})");

            var visits = HistoryImport.Firefox(path);
            Assert.Single(visits);
            Assert.Equal(4, visits[0].Count);

            var bookmarks = HistoryImport.FirefoxBookmarks(path);
            Assert.Single(bookmarks);
            Assert.Equal("Saved A", bookmarks[0].Title);
            Assert.Equal("https://example.com/a", bookmarks[0].Url);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void MergeAddsCountsKeepsLatestAndDeduplicates()
    {
        var history = new History();
        history.Visits.Add(new Visit
        {
            Url = "https://example.com/a#one",
            Title = "Old",
            Last = new DateTime(2024, 1, 1),
            Count = 1,
        });
        int added = history.Merge(new[]
        {
            new Visit { Url = "https://example.com/a#two", Title = "New", Last = new DateTime(2025, 1, 1), Count = 2 },
            new Visit { Url = "https://example.com/b", Title = "B", Last = new DateTime(2025, 2, 1), Count = 1 },
        });
        Assert.Equal(1, added);
        Assert.Equal(2, history.Visits.Count);
        var a = history.Visits.Single(v => v.Url.Contains("/a"));
        Assert.Equal(3, a.Count);
        Assert.Equal("New", a.Title);
        Assert.Equal(2025, a.Last.Year);
    }
}
