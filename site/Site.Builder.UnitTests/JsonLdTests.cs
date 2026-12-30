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
    public void ForPage_EnglishHome_ReferencesSharedEntities()
    {
        // Arrange
        var page = Page("/en/") with { Language = "en" };

        // Act
        var actual = JsonLd.ForPage(page, "3.0");
        var graph = Graph(actual);

        // Assert
        var website = Assert.Single(graph);
        Assert.Equal("WebSite", website.GetProperty("@type").GetString());
        Assert.Equal($"{SiteUrls.BaseUrl}/en/#website", website.GetProperty("@id").GetString());
        Assert.Equal("en", website.GetProperty("inLanguage").GetString());
        Assert.Equal($"{SiteUrls.BaseUrl}/en/", website.GetProperty("url").GetString());
        var software = website.GetProperty("about");
        Assert.Equal($"{SiteUrls.BaseUrl}/#software", software.GetProperty("@id").GetString());
        Assert.Single(software.EnumerateObject());
        Assert.DoesNotContain("SoftwareSourceCode", actual);
        Assert.DoesNotContain("SoftwareApplication", actual);
        Assert.DoesNotContain("Person", actual);
    }

    [Fact]
    public void ForPage_EnglishGuide_IsPartOfEnglishWebsite()
    {
        // Arrange
        var page = Page("/en/zipcode") with { Language = "en" };

        // Act
        var graph = Graph(JsonLd.ForPage(page, "3.0"));

        // Assert
        var article = graph.Single(e => e.GetProperty("@type").GetString() == "TechArticle");
        Assert.Equal("en", article.GetProperty("inLanguage").GetString());
        Assert.Equal($"{SiteUrls.BaseUrl}/en/#website", article.GetProperty("isPartOf").GetProperty("@id").GetString());
        Assert.Equal($"{SiteUrls.BaseUrl}/#author", article.GetProperty("author").GetProperty("@id").GetString());
        var crumbs = graph.Single(e => e.GetProperty("@type").GetString() == "BreadcrumbList").GetProperty("itemListElement").EnumerateArray().ToList();
        Assert.Equal("Home", crumbs[0].GetProperty("name").GetString());
        Assert.Equal($"{SiteUrls.BaseUrl}/en/", crumbs[0].GetProperty("item").GetString());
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
    public void ForPage_Api_IsApiReference()
    {
        // Arrange
        var page = Page("/api/zip-code") with { Kind = PageKind.Api, Title = "ZipCode（C#）｜TaiwanUtilities API", Types = ["ZipCode"] };

        // Act
        var graph = Graph(JsonLd.ForPage(page, "3.0"));

        // Assert
        var reference = graph.Single(e => e.GetProperty("@type").GetString() == "APIReference");
        Assert.Equal($"{SiteUrls.BaseUrl}/api/zip-code#api", reference.GetProperty("@id").GetString());
        Assert.Equal("ZipCode（C#）｜TaiwanUtilities API", reference.GetProperty("name").GetString());
        Assert.Equal("TaiwanUtilities", reference.GetProperty("executableLibraryName").GetString());
        Assert.Equal("Managed", reference.GetProperty("programmingModel").GetString());
        Assert.Equal(".NET", reference.GetProperty("targetPlatform").GetString());
        Assert.Equal("zh-Hant-TW", reference.GetProperty("inLanguage").GetString());
        Assert.Equal("2026-12-30", reference.GetProperty("dateModified").GetString());
        Assert.Equal($"{SiteUrls.BaseUrl}/#website", reference.GetProperty("isPartOf").GetProperty("@id").GetString());
        Assert.Equal($"{SiteUrls.BaseUrl}/#software", reference.GetProperty("about").GetProperty("@id").GetString());
        Assert.False(reference.TryGetProperty("assembly", out _));
        var crumbs = graph.Single(e => e.GetProperty("@type").GetString() == "BreadcrumbList").GetProperty("itemListElement").EnumerateArray().ToList();
        Assert.Equal(["首頁", "API 參考", "ZipCode"], crumbs.Select(c => c.GetProperty("name").GetString()));
        Assert.Equal($"{SiteUrls.BaseUrl}/api/", crumbs[1].GetProperty("item").GetString());
        Assert.DoesNotContain(graph, e => e.GetProperty("@type").GetString() == "TechArticle");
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
