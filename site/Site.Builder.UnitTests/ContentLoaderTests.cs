namespace Site.Builder.UnitTests;

public sealed class ContentLoaderTests
{
    private const string Sample =
        "---\n" +
        "title: C# 3+3 郵遞區號查詢：離線、免申請\n" +
        "description: 頁面說明。\n" +
        "path: /zipcode\n" +
        "order: 10\n" +
        "nav: 郵遞區號\n" +
        "types: ZipCode, ZipCodeResult, ZipCodeFoundResult\n" +
        "---\n" +
        "# 用 C# 查詢 3+3 郵遞區號\n";

    private static readonly DateOnly s_modified = new(2026, 12, 30);

    private static IReadOnlyList<ContentPage> Load(string relativePath, string text)
    {
        return ContentLoader.Load([new SourceFile(relativePath, text)], _ => s_modified);
    }

    [Fact]
    public void Load_WithRootFile_ReturnsChineseGuidePage()
    {
        // Act
        var page = Assert.Single(Load("zipcode.md", Sample));

        // Assert
        Assert.Equal("/zipcode", page.SitePath);
        Assert.Equal("zh-Hant-TW", page.Language);
        Assert.Equal(PageKind.Guide, page.Kind);
        Assert.Equal(10, page.Order);
        Assert.Equal("郵遞區號", page.NavLabel);
        Assert.Equal("ZipCode", page.Types[0]);
        Assert.Equal(3, page.Types.Count);
        Assert.Equal(s_modified, page.LastModified);
        Assert.Equal("zipcode.md", page.SourceFile);
        Assert.Equal("# 用 C# 查詢 3+3 郵遞區號\n", page.Markdown);
    }

    [Fact]
    public void Load_WithEnFolder_ReturnsEnglishPage()
    {
        // Act
        var page = Assert.Single(Load("en/zipcode.md", Sample));

        // Assert
        Assert.Equal("en", page.Language);
    }

    [Fact]
    public void Load_WithBackslashPath_ReturnsEnglishPage()
    {
        // Act
        var page = Assert.Single(Load("en\\zipcode.md", Sample));

        // Assert
        Assert.Equal("en", page.Language);
        Assert.Equal("en/zipcode.md", page.SourceFile);
    }

    [Fact]
    public void Load_WithUnderscoreFile_SkipsIt()
    {
        // Act
        var pages = Load("_llms-intro.md", Sample);

        // Assert
        Assert.Empty(pages);
    }

    [Fact]
    public void Load_With404Path_ReturnsNotFoundPage()
    {
        // Act
        var page = Assert.Single(Load("404.md", Sample.Replace("path: /zipcode", "path: /404")));

        // Assert
        Assert.Equal(PageKind.NotFound, page.Kind);
    }

    [Fact]
    public void Load_WithoutOptionalFields_ReturnsNullNavAndNoTypes()
    {
        // Arrange
        var text = Sample.Replace("nav: 郵遞區號\n", "").Replace("types: ZipCode, ZipCodeResult, ZipCodeFoundResult\n", "");

        // Act
        var page = Assert.Single(Load("zipcode.md", text));

        // Assert
        Assert.Null(page.NavLabel);
        Assert.Empty(page.Types);
    }

    [Fact]
    public void Load_WithMissingTitle_ThrowsFormatExceptionNamingFile()
    {
        // Arrange
        var text = Sample.Replace("title: C# 3+3 郵遞區號查詢：離線、免申請\n", "");

        // Act
        Action act = () => Load("zipcode.md", text);

        // Assert
        var ex = Assert.Throws<FormatException>(act);
        Assert.Contains("zipcode.md", ex.Message);
    }

    [Fact]
    public void Load_WithNonIntegerOrder_ThrowsFormatExceptionNamingFile()
    {
        // Act
        Action act = () => Load("zipcode.md", Sample.Replace("order: 10", "order: ten"));

        // Assert
        var ex = Assert.Throws<FormatException>(act);
        Assert.Contains("zipcode.md", ex.Message);
    }
}
