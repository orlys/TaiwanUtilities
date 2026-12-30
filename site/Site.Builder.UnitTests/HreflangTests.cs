namespace Site.Builder.UnitTests;

public sealed class HreflangTests
{
    private static ContentPage Page(string sitePath, string language = "zh-Hant-TW", PageKind kind = PageKind.Guide)
    {
        return new ContentPage(sitePath, language, kind, "標題", "說明", 1, null, [], "# H1\n", "x.md", new DateOnly(2026, 12, 30));
    }

    [Fact]
    public void For_ChinesePageWithEnglish_ReturnsThreeAlternates()
    {
        // Arrange
        var chinese = Page("/zipcode");
        var pages = new[] { chinese, Page("/en/zipcode", "en"), Page("/en/faq", "en") };

        // Act
        var actual = Hreflang.For(chinese, pages);

        // Assert
        (string, string)[] expected =
        [
            ("zh-Hant-TW", "https://orlys.github.io/TaiwanUtilities/zipcode"),
            ("en", "https://orlys.github.io/TaiwanUtilities/en/zipcode"),
            ("x-default", "https://orlys.github.io/TaiwanUtilities/zipcode"),
        ];
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void For_EnglishPage_ReturnsSameAlternates()
    {
        // Arrange
        var chinese = Page("/zipcode");
        var english = Page("/en/zipcode", "en");
        var pages = new[] { chinese, english };

        // Act
        var actual = Hreflang.For(english, pages);

        // Assert
        Assert.Equal(Hreflang.For(chinese, pages), actual);
        Assert.Equal(3, actual.Count);
    }

    [Fact]
    public void For_HomePages_PairRootWithEn()
    {
        // Arrange
        var english = Page("/en/", "en");
        var pages = new[] { Page("/"), english };

        // Act
        var actual = Hreflang.For(english, pages);

        // Assert
        Assert.Contains(("zh-Hant-TW", "https://orlys.github.io/TaiwanUtilities/"), actual);
        Assert.Contains(("en", "https://orlys.github.io/TaiwanUtilities/en/"), actual);
        Assert.Contains(("x-default", "https://orlys.github.io/TaiwanUtilities/"), actual);
    }

    [Fact]
    public void For_ApiPage_ReturnsEmpty()
    {
        // Arrange
        var api = Page("/api/zip-code", kind: PageKind.Api);
        var pages = new[] { api, Page("/zipcode"), Page("/en/zipcode", "en"), Page("/404", kind: PageKind.NotFound) };

        // Act
        var actual = Hreflang.For(api, pages);

        // Assert
        Assert.Empty(actual);
        Assert.Empty(Hreflang.For(pages[3], pages));
    }

    [Fact]
    public void For_ChinesePageWithoutEnglish_ReturnsEmpty()
    {
        // Arrange
        var chinese = Page("/zipcode");

        // Act
        var actual = Hreflang.For(chinese, [chinese, Page("/en/faq", "en")]);

        // Assert
        Assert.Empty(actual);
    }
}
