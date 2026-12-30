namespace Site.Builder.UnitTests;

public sealed class PageLayoutTests
{
    private static ContentPage Page(string title = "郵遞區號", string description = "說明", string sitePath = "/zipcode", PageKind kind = PageKind.Guide, string language = "zh-Hant-TW")
    {
        return new ContentPage(sitePath, language, kind, title, description, 1, "郵遞區號", [], "內文", "content/zipcode.md", new DateOnly(2026, 12, 30));
    }

    [Fact]
    public void Fill_WithAllPlaceholders_ReplacesThem()
    {
        // Arrange
        var values = new Dictionary<string, string> { ["lang"] = "en", ["skip-label"] = "x" };

        // Act
        var actual = PageLayout.Fill("<html lang=\"{{lang}}\">{{skip-label}}", values);

        // Assert
        Assert.Equal("<html lang=\"en\">x", actual);
    }

    [Fact]
    public void Fill_WithMissingValue_ThrowsInvalidOperationException()
    {
        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => PageLayout.Fill("{{head}}", new Dictionary<string, string>()));
    }

    [Fact]
    public void BuildHead_ForGuidePage_ContainsCanonicalTwinAndSocialTags()
    {
        // Act
        var actual = PageLayout.BuildHead(Page(), [], "3.0");

        // Assert
        Assert.Contains("<link rel=\"canonical\" href=\"https://orlys.github.io/TaiwanUtilities/zipcode\">", actual);
        Assert.Contains("<link rel=\"alternate\" type=\"text/markdown\" href=\"https://orlys.github.io/TaiwanUtilities/zipcode.md\">", actual);
        Assert.Contains("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">", actual);
        Assert.Contains("content=\"https://orlys.github.io/TaiwanUtilities/og-zh.png\"", actual);
        Assert.Contains("content=\"zh_TW\"", actual);
        Assert.Contains("content=\"summary_large_image\"", actual);
        Assert.Contains("application/ld+json", actual);
        Assert.Contains("<script src=\"/TaiwanUtilities/assets/search.js\" defer></script>", actual);
    }

    [Fact]
    public void BuildHead_WithQuoteAndAmpersand_EncodesAttributes()
    {
        // Act
        var actual = PageLayout.BuildHead(Page(title: "A&B <C#>", description: "他說 \"A&B\""), [], "3.0");

        // Assert
        Assert.Contains("content=\"他說 &quot;A&amp;B&quot;\"", actual);
        Assert.Contains("<title>A&amp;B &lt;C#&gt;</title>", actual);
        Assert.DoesNotContain("<C#>", actual);
    }

    [Fact]
    public void BuildHead_ForNotFoundPage_HasNoindexWithoutCanonical()
    {
        // Act
        var actual = PageLayout.BuildHead(Page(sitePath: "/404", kind: PageKind.NotFound), [], "3.0");

        // Assert
        Assert.Contains("<meta name=\"robots\" content=\"noindex\">", actual);
        Assert.DoesNotContain("canonical", actual);
        Assert.DoesNotContain("text/markdown", actual);
        Assert.DoesNotContain("ld+json", actual);
        Assert.DoesNotContain("hreflang", actual);
    }

    [Fact]
    public void BuildHead_ForEnglishPage_UsesEnglishLocaleAndImage()
    {
        // Arrange
        var english = Page("Taiwan zip codes", sitePath: "/en/zipcode", language: "en");
        var pages = new[] { Page(), english };

        // Act
        var actual = PageLayout.BuildHead(english, pages, "3.0");

        // Assert
        Assert.Contains("<meta property=\"og:locale\" content=\"en_US\">", actual);
        Assert.Contains("content=\"https://orlys.github.io/TaiwanUtilities/og-en.png\"", actual);
        Assert.Contains("<link rel=\"alternate\" hreflang=\"zh-Hant-TW\" href=\"https://orlys.github.io/TaiwanUtilities/zipcode\">", actual);
        Assert.Contains("<link rel=\"alternate\" hreflang=\"en\" href=\"https://orlys.github.io/TaiwanUtilities/en/zipcode\">", actual);
        Assert.Contains("<link rel=\"alternate\" hreflang=\"x-default\" href=\"https://orlys.github.io/TaiwanUtilities/zipcode\">", actual);
        Assert.DoesNotContain("zh_TW", actual);
    }

    [Fact]
    public void BuildLanguageSwitch_ForChinesePage_LinksEnglishPage()
    {
        // Arrange
        var chinese = Page();
        var pages = new[] { chinese, Page(sitePath: "/en/zipcode", language: "en") };

        // Act
        var actual = PageLayout.BuildLanguageSwitch(chinese, pages);

        // Assert
        Assert.Equal("<a class=\"lang\" href=\"/TaiwanUtilities/en/zipcode\" hreflang=\"en\" lang=\"en\">English</a>", actual);
    }

    [Fact]
    public void BuildLanguageSwitch_ForEnglishPage_LinksChinesePage()
    {
        // Arrange
        var english = Page(sitePath: "/en/", language: "en");
        var pages = new[] { Page(sitePath: "/"), english };

        // Act
        var actual = PageLayout.BuildLanguageSwitch(english, pages);

        // Assert
        Assert.Equal("<a class=\"lang\" href=\"/TaiwanUtilities/\" hreflang=\"zh-Hant-TW\" lang=\"zh-Hant-TW\">中文</a>", actual);
    }

    [Fact]
    public void BuildLanguageSwitch_WithoutEnglishPage_LinksEnglishHome()
    {
        // Arrange
        var api = Page(sitePath: "/api/zip-code", kind: PageKind.Api);
        var notFound = Page(sitePath: "/404", kind: PageKind.NotFound);
        var pages = new[] { api, notFound, Page(sitePath: "/en/", language: "en"), Page(sitePath: "/en/zipcode", language: "en") };

        // Act
        var actual = new[] { PageLayout.BuildLanguageSwitch(api, pages), PageLayout.BuildLanguageSwitch(notFound, pages) };

        // Assert
        Assert.All(actual, html => Assert.Contains("href=\"/TaiwanUtilities/en/\" hreflang=\"en\" lang=\"en\">English</a>", html));
    }

    [Fact]
    public void BuildSearch_ForChinesePage_IsHiddenWithChineseIndexAndText()
    {
        // Act
        var actual = PageLayout.BuildSearch(Page());

        // Assert
        Assert.StartsWith("<div role=\"search\" class=\"search\" hidden data-index=\"/TaiwanUtilities/search-index.json\"", actual);
        Assert.Contains("data-count=\"{0} 筆結果\" data-one=\"1 筆結果\" data-none=\"沒有結果\">", actual);
        Assert.Contains("<label for=\"search-input\">搜尋</label>", actual);
        Assert.Contains("aria-label=\"搜尋結果\"", actual);
    }

    [Fact]
    public void BuildSearch_ForEnglishPage_UsesEnglishIndexAndText()
    {
        // Act
        var actual = PageLayout.BuildSearch(Page(sitePath: "/en/zipcode", language: "en"));

        // Assert
        Assert.StartsWith("<div role=\"search\" class=\"search\" hidden data-index=\"/TaiwanUtilities/en/search-index.json\"", actual);
        Assert.Contains("data-count=\"{0} results\" data-one=\"1 result\" data-none=\"No results\">", actual);
        Assert.Contains("<label for=\"search-input\">Search</label>", actual);
        Assert.Contains("aria-label=\"Search results\"", actual);
    }

    [Fact]
    public void BuildSearch_ForApiPage_UsesChineseIndex()
    {
        // Act
        var actual = PageLayout.BuildSearch(Page(sitePath: "/api/zip-code", kind: PageKind.Api));

        // Assert
        Assert.Contains("data-index=\"/TaiwanUtilities/search-index.json\"", actual);
    }

    [Fact]
    public void BuildSearch_ForAnyPage_MarksUpComboboxListboxAndLiveRegion()
    {
        // Act
        var actual = PageLayout.BuildSearch(Page());

        // Assert
        Assert.Contains("<input id=\"search-input\" type=\"search\" role=\"combobox\" aria-expanded=\"false\" aria-controls=\"search-results\" aria-autocomplete=\"list\" autocomplete=\"off\">", actual);
        Assert.Contains("<ul id=\"search-results\" role=\"listbox\" aria-label=\"搜尋結果\" tabindex=\"-1\" hidden></ul>", actual);
        Assert.Contains("<p class=\"sr-only\" aria-live=\"polite\"></p>", actual);
        Assert.EndsWith("</div>\n", actual);
    }

    [Fact]
    public void BuildNav_ListsSameLanguagePagesByOrderAndMarksCurrent()
    {
        // Arrange
        var a = Page(sitePath: "/a") with { Order = 2, NavLabel = "乙" };
        var b = Page(sitePath: "/b") with { Order = 1, NavLabel = "甲" };
        var en = Page(sitePath: "/en/c", language: "en") with { Order = 0, NavLabel = "C" };

        // Act
        var actual = PageLayout.BuildNav([a, b, en], a);

        // Assert
        Assert.True(actual.IndexOf("甲", StringComparison.Ordinal) < actual.IndexOf("乙", StringComparison.Ordinal));
        Assert.Contains("<a href=\"/TaiwanUtilities/a\" aria-current=\"page\">乙</a>", actual);
        Assert.DoesNotContain(">C<", actual);
    }

    [Fact]
    public void BuildBreadcrumb_ForGuidePage_LinksHomeAndMarksCurrent()
    {
        // Act
        var actual = PageLayout.BuildBreadcrumb(Page());

        // Assert
        Assert.Contains("<nav aria-label=\"麵包屑\">", actual);
        Assert.Contains("<a href=\"/TaiwanUtilities/\">首頁</a>", actual);
        Assert.Contains("<span aria-current=\"page\">郵遞區號</span>", actual);
    }

    [Fact]
    public void BuildBreadcrumb_ForApiTypePage_LinksApiReference()
    {
        // Arrange
        var page = Page("ZipCode（C#）｜TaiwanUtilities API", sitePath: "/api/zip-code", kind: PageKind.Api) with { Types = ["ZipCode"] };

        // Act
        var actual = PageLayout.BuildBreadcrumb(page);

        // Assert
        Assert.Contains("<a href=\"/TaiwanUtilities/\">首頁</a>", actual);
        Assert.Contains("<a href=\"/TaiwanUtilities/api/\">API 參考</a>", actual);
        Assert.Contains("<span aria-current=\"page\">ZipCode</span>", actual);
    }

    [Fact]
    public void BuildBreadcrumb_ForApiOverview_MarksApiReference()
    {
        // Arrange
        var page = Page("TaiwanUtilities API 參考", sitePath: "/api/", kind: PageKind.Api);

        // Act
        var actual = PageLayout.BuildBreadcrumb(page);

        // Assert
        Assert.Contains("<a href=\"/TaiwanUtilities/\">首頁</a>", actual);
        Assert.Contains("<span aria-current=\"page\">API 參考</span>", actual);
        Assert.DoesNotContain("/api/\">", actual);
    }

    [Fact]
    public void BuildBreadcrumb_ForHomePage_ReturnsEmpty()
    {
        // Act
        var actual = PageLayout.BuildBreadcrumb(Page(sitePath: "/"));

        // Assert
        Assert.Equal(string.Empty, actual);
    }

    [Fact]
    public void BuildMetaLine_ForPage_ShowsVersionAndDate()
    {
        // Act
        var actual = PageLayout.BuildMetaLine(Page(), "3.x");

        // Assert
        Assert.Contains("適用 TaiwanUtilities 3.x · 最後更新", actual);
        Assert.Contains("<time datetime=\"2026-12-30\">2026-12-30</time>", actual);
    }

    [Fact]
    public void InsertMetaLine_AfterLeadParagraph_InsertsAfterFirstParagraph()
    {
        // Act
        var actual = PageLayout.InsertMetaLine("<h1>T</h1>\n<p>a</p>\n<p>b</p>", "<p>M</p>");

        // Assert
        Assert.Equal("<h1>T</h1>\n<p>a</p>\n<p>M</p>\n<p>b</p>", actual);
    }

    [Fact]
    public void InsertMetaLine_WithoutParagraph_InsertsAfterHeading()
    {
        // Act
        var actual = PageLayout.InsertMetaLine("<h1>T</h1>", "<p>M</p>");

        // Assert
        Assert.Equal("<h1>T</h1>\n<p>M</p>", actual);
    }

    [Fact]
    public void BuildFooter_ForPage_ShowsPathVersionAndLicense()
    {
        // Act
        var actual = PageLayout.BuildFooter(Page(), "3.0");

        // Assert
        Assert.Contains("orlys.github.io/TaiwanUtilities/zipcode", actual);
        Assert.Contains("v3.0", actual);
        Assert.Contains("<a href=\"https://github.com/orlys/TaiwanUtilities/blob/main/docs/LICENSING.md\">授權說明</a>", actual);
        Assert.Contains("民國 106 年起的辦公日曆表採 OGDL-Taiwan-1.0", actual);
        Assert.DoesNotContain("(Chinese)", actual);
    }

    [Fact]
    public void BuildFooter_ForEnglishPage_UsesAmericanSpellingAndZipCode()
    {
        // Act
        var actual = PageLayout.BuildFooter(Page(sitePath: "/en/zipcode", language: "en"), "3.0");

        // Assert
        Assert.Contains("Zip code data", actual);
        Assert.Contains("open license statement for 3+3 zip codes", actual);
        Assert.Contains("<a href=\"https://github.com/orlys/TaiwanUtilities/blob/main/docs/LICENSING.md\">License details</a> (Chinese)</p>", actual);
        Assert.DoesNotContain("licence", actual);
        Assert.DoesNotContain("postal code", actual, StringComparison.OrdinalIgnoreCase);
    }
}
