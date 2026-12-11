using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AERIE.Core;

namespace AERIE;

/// Bookmarks: the star in the address chip, the bar above the page and the
/// Ctrl+Shift+B manager.
sealed partial class BrowserWindow
{
    void ToggleBookmarkCurrent()
    {
        if (Current is not { } t || t.Url.Length == 0 || t.Url == "about:blank")
        {
            Toast("Nothing to bookmark");
            return;
        }
        bool added = Bookmarks.Toggle(t.Url, t.Title, DateTime.Now);
        SaveBookmarks();
        Toast(added ? "Bookmarked" : "Bookmark removed");
    }

    public bool RemoveBookmark(string url)
    {
        if (!Bookmarks.Remove(url)) return false;
        SaveBookmarks();
        Toast("Bookmark removed");
        return true;
    }

    public int ImportBookmarks(IEnumerable<Bookmark> items)
    {
        int added = Bookmarks.AddRange(items);
        SaveBookmarks();
        Toast(added switch
        {
            0 => "No new bookmarks",
            1 => "Imported 1 bookmark",
            _ => $"Imported {added} bookmarks",
        });
        return added;
    }

    /// A browser's History file or Firefox's places.sqlite: pages, plus
    /// bookmarks when the same database has them.
    public void ImportBrowserData(IEnumerable<Visit> visits, IEnumerable<Bookmark> bookmarks)
    {
        int pages = History.Merge(visits);
        int marks = Bookmarks.AddRange(bookmarks);
        historyDirty = false;
        Store.Save("history.json", History);
        if (marks > 0)
        {
            Store.Save("bookmarks.json", Bookmarks);
            bookmarksVersion++;
        }
        Render();
        Toast(pages, marks);
    }

    void Toast(int pages, int marks)
    {
        if (pages == 0 && marks == 0) Toast("No new history or bookmarks");
        else if (marks == 0) Toast($"Imported {pages} pages");
        else if (pages == 0) Toast($"Imported {marks} bookmarks");
        else Toast($"Imported {pages} pages and {marks} bookmarks");
    }

    void SaveBookmarks()
    {
        Store.Save("bookmarks.json", Bookmarks);
        bookmarksVersion++;
        Render();
    }

    void ShowBookmarks() => new BookmarksPanel(this).Present();

    void BuildBookmarksBar()
    {
        bookmarksBar.Child = null;
        bookmarksBar.Background = Theme.Frame;
        bookmarksBar.BorderBrush = Theme.Hairline;
        bookmarksBar.BorderThickness = new Thickness(0, 0, 0, 1);
        bookmarksBar.Padding = new Thickness(6, 3, 6, 4);
        if (!Settings.BookmarksBar || Bookmarks.Items.Count == 0)
        {
            bookmarksBar.Visibility = Visibility.Collapsed;
            bookmarksRow.Height = new GridLength(0);
            return;
        }

        var strip = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var bookmark in Bookmarks.Items) strip.Children.Add(BookmarkChip(bookmark));
        var scroller = new ScrollViewer
        {
            Content = strip,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
        };
        scroller.PreviewMouseWheel += (_, e) =>
        {
            scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset - e.Delta);
            e.Handled = true;
        };
        bookmarksBar.Child = scroller;
        bookmarksBar.Visibility = Visibility.Visible;
        bookmarksRow.Height = GridLength.Auto;
    }

    Border BookmarkChip(Bookmark bookmark)
    {
        var label = Bookmarks.TitleFor(bookmark.Url, bookmark.Title);
        var text = Ui.Text(label, 12, Theme.Ink);
        text.MaxWidth = 180;
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(Ui.Icon(Ui.Glyph.StarFilled, 10, Theme.Accent));
        text.Margin = new Thickness(5, 0, 0, 0);
        row.Children.Add(text);
        var chip = Ui.Button(row, () => Open(bookmark.Url), label + "\n" + bookmark.Url,
            new Thickness(7, 3, 7, 4), hover: Theme.SideHover, radius: 6);
        chip.ContextMenu = Ui.Menu(
            ("Open", () => Open(bookmark.Url)),
            ("Copy Address", () => Clipboard.SetText(bookmark.Url)),
            ("-", null),
            ("Remove Bookmark", () => RemoveBookmark(bookmark.Url)));
        return chip;
    }
}
