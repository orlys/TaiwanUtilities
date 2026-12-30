namespace Site.Builder.UnitTests;

public sealed class SitemapTests
{
    private static ContentPage Page(string path, PageKind kind = PageKind.Guide)
    {
        return new ContentPage(path, "zh-Hant-TW", kind, "標題", "說明", 1, null, [], "# H1\n", "x.md", new DateOnly(2026, 12, 30));
    }

    [Fact]
    public void Create_ForPages_ListsHtmlPagesWithLastmod()
    {
        // Act
        var actual = Sitemap.Create([Page("/"), Page("/zipcode"), Page("/404", PageKind.NotFound)]);

        // Assert
        Assert.Contains("<loc>https://orlys.github.io/TaiwanUtilities/</loc>", actual);
        Assert.Contains("<loc>https://orlys.github.io/TaiwanUtilities/zipcode</loc>", actual);
        Assert.Contains("<lastmod>2026-12-30</lastmod>", actual);
        Assert.DoesNotContain("404", actual);
        Assert.DoesNotContain(".md", actual);
    }
}
