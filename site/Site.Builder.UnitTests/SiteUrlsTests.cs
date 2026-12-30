namespace Site.Builder.UnitTests;

public sealed class SiteUrlsTests
{
    [Theory]
    [InlineData("/", "index.html")]
    [InlineData("/zipcode", "zipcode.html")]
    [InlineData("/en/", "en/index.html")]
    [InlineData("/en/zipcode", "en/zipcode.html")]
    [InlineData("/api/", "api/index.html")]
    [InlineData("/api/zip-code", "api/zip-code.html")]
    [InlineData("/404", "404.html")]
    public void ToOutputFile_ForSitePath_ReturnsRelativeFile(string sitePath, string expected)
    {
        // Act
        var actual = SiteUrls.ToOutputFile(sitePath);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("/", "index.md")]
    [InlineData("/zipcode", "zipcode.md")]
    [InlineData("/api/", "api/index.md")]
    public void ToTwinFile_ForSitePath_ReturnsRelativeFile(string sitePath, string expected)
    {
        // Act
        var actual = SiteUrls.ToTwinFile(sitePath);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ToAbsoluteUrl_ForSitePath_PrefixesBaseUrl()
    {
        // Act
        var root = SiteUrls.ToAbsoluteUrl("/");
        var page = SiteUrls.ToAbsoluteUrl("/zipcode");

        // Assert
        Assert.Equal("https://orlys.github.io/TaiwanUtilities/", root);
        Assert.Equal("https://orlys.github.io/TaiwanUtilities/zipcode", page);
    }

    [Fact]
    public void ToTwinUrl_ForSitePath_ReturnsAbsoluteMarkdownUrl()
    {
        // Act
        var root = SiteUrls.ToTwinUrl("/");
        var page = SiteUrls.ToTwinUrl("/en/zipcode");

        // Assert
        Assert.Equal("https://orlys.github.io/TaiwanUtilities/index.md", root);
        Assert.Equal("https://orlys.github.io/TaiwanUtilities/en/zipcode.md", page);
    }

    [Fact]
    public void ToHref_ForSitePath_PrefixesBasePath()
    {
        // Act
        var root = SiteUrls.ToHref("/");
        var page = SiteUrls.ToHref("/zipcode");

        // Assert
        Assert.Equal("/TaiwanUtilities/", root);
        Assert.Equal("/TaiwanUtilities/zipcode", page);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/zipcode")]
    [InlineData("/address-english")]
    [InlineData("/en/")]
    [InlineData("/en/zipcode")]
    [InlineData("/api/")]
    [InlineData("/api/zip-code")]
    [InlineData("/404")]
    public void IsValidSitePath_WithValidPath_ReturnsTrue(string sitePath)
    {
        // Act
        var actual = SiteUrls.IsValidSitePath(sitePath);

        // Assert
        Assert.True(actual);
    }

    [Theory]
    [InlineData("")]
    [InlineData("zipcode")]
    [InlineData("/ZipCode")]
    [InlineData("/zipcode/")]
    [InlineData("/zip_code")]
    [InlineData("/zip--code")]
    [InlineData("/-zip")]
    [InlineData("/en")]
    [InlineData("/api")]
    [InlineData("/identifiers/national-id")]
    [InlineData("/en/api/zip-code")]
    public void IsValidSitePath_WithInvalidPath_ReturnsFalse(string sitePath)
    {
        // Act
        var actual = SiteUrls.IsValidSitePath(sitePath);

        // Assert
        Assert.False(actual);
    }
}
