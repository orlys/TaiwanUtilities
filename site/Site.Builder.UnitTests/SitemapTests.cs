namespace Site.Builder.UnitTests;

public sealed class SitemapTests
{
    private static ContentPage Page(string path, PageKind kind = PageKind.Guide, string language = "zh-Hant-TW")
    {
        return new ContentPage(path, language, kind, "標題", "說明", 1, null, [], "# H1\n", "x.md", new DateOnly(2026, 12, 30));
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

    [Fact]
    public void Create_WithAlternates_EmitsXhtmlLinks()
    {
        // Act
        var actual = Sitemap.Create([Page("/zipcode"), Page("/en/zipcode", language: "en"), Page("/api/zip-code", PageKind.Api)]);

        // Assert
        Assert.Contains("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\" xmlns:xhtml=\"http://www.w3.org/1999/xhtml\">", actual);
        Assert.Contains("<xhtml:link rel=\"alternate\" hreflang=\"en\" href=\"https://orlys.github.io/TaiwanUtilities/en/zipcode\"/>", actual);
        Assert.Contains("<xhtml:link rel=\"alternate\" hreflang=\"x-default\" href=\"https://orlys.github.io/TaiwanUtilities/zipcode\"/>", actual);

        // 中英文兩頁各列三個對應；API 頁沒有
        Assert.Equal(6, actual.Split("<xhtml:link", StringSplitOptions.None).Length - 1);
        Assert.Contains("<url><loc>https://orlys.github.io/TaiwanUtilities/api/zip-code</loc><lastmod>2026-12-30</lastmod></url>", actual);
    }
}
