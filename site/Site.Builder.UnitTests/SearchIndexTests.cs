using System.Text.Json;

namespace Site.Builder.UnitTests;

public sealed class SearchIndexTests
{
    private static (ContentPage Page, RenderedPage Rendered) Entry(string path, PageKind kind, string markdown)
    {
        var page = new ContentPage(path, "zh-Hant-TW", kind, "T", "D", 1, null, [], "# T\n\n" + markdown, "x.md", new DateOnly(2026, 12, 30));

        return (page, MarkdownRendering.Render(page, MarkdownRendering.CreatePipeline()));
    }

    [Fact]
    public void Create_ForGuidePage_AddsPageEntryAndSectionEntries()
    {
        // Arrange
        var pages = new[] { Entry("/zipcode", PageKind.Guide, "## A {#alpha}\n\n**粗體**  文字\n\n## B {#beta}\n\n內容") };

        // Act
        var actual = SearchIndex.Create(pages);

        // Assert
        Assert.Equal(
            "[{\"p\":\"T\",\"h\":\"\",\"u\":\"/TaiwanUtilities/zipcode\",\"x\":\"D\"},"
            + "{\"p\":\"T\",\"h\":\"A\",\"u\":\"/TaiwanUtilities/zipcode#alpha\",\"x\":\"粗體 文字\"},"
            + "{\"p\":\"T\",\"h\":\"B\",\"u\":\"/TaiwanUtilities/zipcode#beta\",\"x\":\"內容\"}]",
            actual);
    }

    [Fact]
    public void Create_ForApiPage_AddsPageEntryThenOneEntryPerMember()
    {
        // Arrange
        var pages = new[] { Entry("/api/zip-code", PageKind.Api, "## 成員 {#members}\n\n### Parse(String) {#parse}\n\n解析。\n\n### Format {#format}\n\n格式化。") };

        // Act
        using var actual = JsonDocument.Parse(SearchIndex.Create(pages));

        // Assert
        var entries = actual.RootElement.EnumerateArray().ToList();
        Assert.Equal(3, entries.Count);
        Assert.Equal(string.Empty, entries[0].GetProperty("h").GetString());
        Assert.Equal("/TaiwanUtilities/api/zip-code", entries[0].GetProperty("u").GetString());
        Assert.Equal("D", entries[0].GetProperty("x").GetString());
        Assert.Equal("Parse(String)", entries[1].GetProperty("h").GetString());
        Assert.Equal("/TaiwanUtilities/api/zip-code#parse", entries[1].GetProperty("u").GetString());
        Assert.Equal("解析。", entries[1].GetProperty("x").GetString());
        Assert.Equal("Format", entries[2].GetProperty("h").GetString());
    }

    [Fact]
    public void Create_WithChineseText_KeepsCharactersReadable()
    {
        // Arrange
        var pages = new[] { Entry("/zipcode", PageKind.Guide, "## 郵遞區號 {#alpha}\n\n台灣") };

        // Act
        var actual = SearchIndex.Create(pages);

        // Assert
        Assert.Contains("郵遞區號", actual);
        Assert.DoesNotContain("\\u", actual);
    }
}
