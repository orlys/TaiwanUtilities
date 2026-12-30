using System.Text.Json;

namespace Site.Builder.UnitTests;

public sealed class JsonLdTests
{
    private static ContentPage Page(string sitePath, string description = "說明")
    {
        return new ContentPage(sitePath, "zh-Hant-TW", PageKind.Guide, "標題", description, 1, null, [], "內文", "content/x.md", new DateOnly(2026, 12, 30));
    }

    private static List<JsonElement> Graph(string json)
    {
        using var document = JsonDocument.Parse(json);

        return [.. document.RootElement.GetProperty("@graph").EnumerateArray().Select(e => e.Clone())];
    }

    [Fact]
    public void ForPage_Home_DefinesFourEntitiesWithFixedIds()
    {
        // Act
        var graph = Graph(JsonLd.ForPage(Page("/"), "3.0"));

        // Assert
        var ids = graph.Select(e => e.GetProperty("@id").GetString()).ToList();
        Assert.Contains($"{SiteUrls.BaseUrl}/#software", ids);
        Assert.Contains($"{SiteUrls.BaseUrl}/#package", ids);
        Assert.Contains($"{SiteUrls.BaseUrl}/#website", ids);
        Assert.Contains($"{SiteUrls.BaseUrl}/#author", ids);
        var package = graph.Single(e => e.GetProperty("@id").GetString() == $"{SiteUrls.BaseUrl}/#package");
        Assert.Equal("3.0", package.GetProperty("softwareVersion").GetString());
        Assert.False(package.TryGetProperty("offers", out _));
        var software = graph.Single(e => e.GetProperty("@id").GetString() == $"{SiteUrls.BaseUrl}/#software");
        var sameAs = software.GetProperty("sameAs").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Contains("https://github.com/orlys/TaiwanUtilities", sameAs);
        Assert.Contains("https://www.nuget.org/packages/TaiwanUtilities", sameAs);
    }

    [Fact]
    public void ForPage_EnglishHome_DefinesOnlyWebsite()
    {
        // Arrange
        var page = Page("/en/") with { Language = "en" };

        // Act
        var actual = JsonLd.ForPage(page, "3.0");
        var graph = Graph(actual);

        // Assert
        var website = Assert.Single(graph);
        Assert.Equal($"{SiteUrls.BaseUrl}/en/#website", website.GetProperty("@id").GetString());
        Assert.Equal("en", website.GetProperty("inLanguage").GetString());
        Assert.Equal($"{SiteUrls.BaseUrl}/en/", website.GetProperty("url").GetString());
        Assert.Equal($"{SiteUrls.BaseUrl}/#software", website.GetProperty("about").GetProperty("@id").GetString());
        Assert.DoesNotContain("SoftwareSourceCode", actual);
    }

    [Fact]
    public void ForPage_Home_HasNoSearchAction()
    {
        // Act
        var actual = JsonLd.ForPage(Page("/"), "3.0");

        // Assert
        Assert.DoesNotContain("SearchAction", actual);
    }

    [Fact]
    public void ForPage_Guide_ReferencesEntitiesById()
    {
        // Act
        var actual = JsonLd.ForPage(Page("/zipcode"), "3.0");
        var graph = Graph(actual);

        // Assert
        var article = graph.Single(e => e.GetProperty("@type").GetString() == "TechArticle");
        Assert.Equal($"{SiteUrls.BaseUrl}/#software", article.GetProperty("about").GetProperty("@id").GetString());
        Assert.Equal("2026-12-30", article.GetProperty("dateModified").GetString());
        Assert.Equal("zh-Hant-TW", article.GetProperty("inLanguage").GetString());
        var crumbs = graph.Single(e => e.GetProperty("@type").GetString() == "BreadcrumbList");
        Assert.Equal(2, crumbs.GetProperty("itemListElement").GetArrayLength());
        Assert.DoesNotContain("SoftwareSourceCode", actual);
    }

    [Fact]
    public void ForPage_Guide_ListsSquareThenWideImage()
    {
        // Act
        var graph = Graph(JsonLd.ForPage(Page("/zipcode"), "3.0"));

        // Assert
        var article = graph.Single(e => e.GetProperty("@type").GetString() == "TechArticle");
        var images = article.GetProperty("image").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Equal([$"{SiteUrls.BaseUrl}/og-zh-square.png", $"{SiteUrls.BaseUrl}/og-zh.png"], images);
    }

    [Fact]
    public void ForPage_EnglishGuide_ListsEnglishImages()
    {
        // Arrange
        var page = Page("/en/zipcode") with { Language = "en" };

        // Act
        var graph = Graph(JsonLd.ForPage(page, "3.0"));

        // Assert
        var article = graph.Single(e => e.GetProperty("@type").GetString() == "TechArticle");
        var images = article.GetProperty("image").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Equal([$"{SiteUrls.BaseUrl}/og-en-square.png", $"{SiteUrls.BaseUrl}/og-en.png"], images);
    }

    [Fact]
    public void ForPage_WithScriptTagInText_DoesNotEmitClosingScript()
    {
        // Act
        var actual = JsonLd.ForPage(Page("/zipcode", "壞 </script><b>"), "3.0");

        // Assert
        Assert.DoesNotContain("</script", actual);
        Assert.Contains("壞", actual);
    }
}
