using Microsoft.Data.Sqlite;

namespace AERIE.Core;

/// Imports history and bookmarks from the databases browsers already keep.
/// The source file is copied first: Chrome, Edge and Firefox hold it open, and
/// a WAL sidecar may hold the newest rows.
public static class HistoryImport
{
    public static List<Visit> Chromium(string database)
    {
        var temp = Copy(database);
        try
        {
            using var connection = Open(temp);
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT url, title, visit_count, last_visit_time
                FROM urls
                WHERE url LIKE 'http%'
                """;
            using var reader = command.ExecuteReader();
            var visits = new List<Visit>();
            while (reader.Read())
            {
                var url = reader.IsDBNull(0) ? "" : reader.GetString(0);
                if (!Web(url)) continue;
                var count = reader.IsDBNull(2) ? 1 : (int)Math.Clamp(reader.GetInt64(2), 1, 1_000_000);
                var last = reader.IsDBNull(3) ? DateTime.Now : ChromeTime(reader.GetInt64(3));
                visits.Add(new Visit
                {
                    Url = url,
                    Title = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Last = last,
                    Count = count,
                });
            }
            return visits;
        }
        finally { Cleanup(temp); }
    }

    public static List<Visit> Firefox(string database)
    {
        var temp = Copy(database);
        try
        {
            using var connection = Open(temp);
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT url, title, visit_count, last_visit_date
                FROM moz_places
                WHERE url LIKE 'http%'
                """;
            using var reader = command.ExecuteReader();
            var visits = new List<Visit>();
            while (reader.Read())
            {
                var url = reader.IsDBNull(0) ? "" : reader.GetString(0);
                if (!Web(url)) continue;
                var count = reader.IsDBNull(2) ? 1 : (int)Math.Clamp(reader.GetInt64(2), 1, 1_000_000);
                var last = reader.IsDBNull(3) ? DateTime.Now : UnixTime(reader.GetInt64(3));
                visits.Add(new Visit
                {
                    Url = url,
                    Title = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Last = last,
                    Count = count,
                });
            }
            return visits;
        }
        finally { Cleanup(temp); }
    }

    public static List<Bookmark> FirefoxBookmarks(string database)
    {
        var temp = Copy(database);
        try
        {
            using var connection = Open(temp);
            using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT p.url, COALESCE(b.title, p.title), b.dateAdded
                FROM moz_bookmarks b
                JOIN moz_places p ON p.id = b.fk
                WHERE b.type = 1 AND p.url LIKE 'http%'
                """;
            using var reader = command.ExecuteReader();
            var bookmarks = new List<Bookmark>();
            while (reader.Read())
            {
                var url = reader.IsDBNull(0) ? "" : reader.GetString(0);
                if (!Web(url)) continue;
                bookmarks.Add(new Bookmark
                {
                    Url = url,
                    Title = reader.IsDBNull(1) ? "" : reader.GetString(1),
                    Added = reader.IsDBNull(2) ? DateTime.Now : UnixTime(reader.GetInt64(2)),
                });
            }
            return bookmarks;
        }
        finally { Cleanup(temp); }
    }

    static bool Web(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) &&
        (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps);

    static SqliteConnection Open(string path)
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString());
        connection.Open();
        return connection;
    }

    static string Copy(string database)
    {
        var temp = Path.Combine(Path.GetTempPath(), "aerie-import-" + Guid.NewGuid().ToString("N") + ".sqlite");
        File.Copy(database, temp, true);
        foreach (var suffix in new[] { "-wal", "-shm" })
            if (File.Exists(database + suffix)) File.Copy(database + suffix, temp + suffix, true);
        return temp;
    }

    static void Cleanup(string temp)
    {
        foreach (var suffix in new[] { "", "-wal", "-shm" })
            try { File.Delete(temp + suffix); } catch { }
    }

    static DateTime ChromeTime(long micros)
    {
        if (micros <= 0) return DateTime.Now;
        try { return DateTime.FromFileTimeUtc(checked(micros * 10)).ToLocalTime(); }
        catch { return DateTime.Now; }
    }

    static DateTime UnixTime(long micros)
    {
        if (micros <= 0) return DateTime.Now;
        try { return DateTimeOffset.FromUnixTimeMilliseconds(micros / 1000).LocalDateTime; }
        catch { return DateTime.Now; }
    }
}
