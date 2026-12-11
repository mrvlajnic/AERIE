using AERIE.Core;
using Xunit;

public class BookmarkTests
{
    [Fact]
    public void ToggleAddsThenRemoves()
    {
        var bookmarks = new Bookmarks();
        Assert.True(bookmarks.Toggle("https://example.com/a", "Example", DateTime.Now));
        Assert.True(bookmarks.Contains("https://example.com/a"));
        Assert.False(bookmarks.Toggle("https://example.com/a", "Example", DateTime.Now));
        Assert.False(bookmarks.Contains("https://example.com/a"));
    }

    [Fact]
    public void FragmentsAndCredentialsAreOneBookmark()
    {
        var bookmarks = new Bookmarks();
        bookmarks.Toggle("https://user:pass@example.com/a#one", "Example", DateTime.Now);
        Assert.True(bookmarks.Contains("https://example.com/a#two"));
        Assert.Single(bookmarks.Items);
    }

    [Fact]
    public void EmptyAndBlankAreIgnored()
    {
        var bookmarks = new Bookmarks();
        Assert.False(bookmarks.Toggle("", "Nothing", DateTime.Now));
        Assert.False(bookmarks.Toggle("about:blank", "Nothing", DateTime.Now));
        Assert.Empty(bookmarks.Items);
    }

    [Fact]
    public void AddRangeSkipsDuplicates()
    {
        var bookmarks = new Bookmarks();
        var added = bookmarks.AddRange(new[]
        {
            new Bookmark { Url = "https://example.com/a", Title = "A" },
            new Bookmark { Url = "https://example.com/a#again", Title = "A again" },
            new Bookmark { Url = "https://example.com/b", Title = "B" },
        });
        Assert.Equal(2, added);
        Assert.Equal(2, bookmarks.Items.Count);
    }

    [Fact]
    public void ChromiumJsonWalksFolders()
    {
        const string json = """
        {
          "roots": {
            "bookmark_bar": {
              "type": "folder",
              "children": [
                { "type": "url", "name": "One", "url": "https://example.com/1", "date_added": "13300000000000000" },
                { "type": "folder", "children": [
                  { "type": "url", "name": "Two", "url": "https://example.com/2" }
                ] }
              ]
            },
            "other": { "type": "folder", "children": [] }
          }
        }
        """;
        var found = BookmarkImport.Chromium(json);
        Assert.Equal(2, found.Count);
        Assert.Equal("One", found[0].Title);
        Assert.Equal("https://example.com/1", found[0].Url);
        Assert.True(found[0].Added.Year > 2020);
        Assert.Equal("Two", found[1].Title);
    }

    [Fact]
    public void ExportedHtmlIsAccepted()
    {
        const string html = """
        <DL><p>
          <DT><A HREF="https://example.com/a" ADD_DATE="1700000000">A &amp; B</A>
          <DT><A HREF="https://example.com/b">B</A>
        </DL>
        """;
        var found = BookmarkImport.FromFile(html);
        Assert.Equal(2, found.Count);
        Assert.Equal("A & B", found[0].Title);
        Assert.Equal("https://example.com/a", found[0].Url);
        Assert.Equal(2023, found[0].Added.Year);
    }
}
