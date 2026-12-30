namespace Site.Builder.UnitTests;

public sealed class MarkdownRenderingTests
{
    private static RenderedPage Render(string body, string language = "zh-Hant-TW")
    {
        var page = new ContentPage("/zipcode", language, PageKind.Guide, "標題", "說明", 1, null, [], "# 標題\n\n" + body, "content/zipcode.md", new DateOnly(2026, 12, 30));

        return MarkdownRendering.Render(page, MarkdownRendering.CreatePipeline());
    }

    [Fact]
    public void Render_WithInternalLink_PrefixesBasePath()
    {
        // Act
        var actual = Render("[x](/zipcode)");

        // Assert
        Assert.Contains("href=\"/TaiwanUtilities/zipcode\"", actual.Html);
        Assert.Contains("/zipcode", actual.Links);
    }

    [Fact]
    public void Render_WithAnchorLink_KeepsAnchor()
    {
        // Act
        var actual = Render("[x](/faq#offline)");

        // Assert
        Assert.Contains("href=\"/TaiwanUtilities/faq#offline\"", actual.Html);
        Assert.Contains("/faq#offline", actual.Links);
    }

    [Fact]
    public void Render_WithExternalLink_LeavesItUnchanged()
    {
        // Act
        var actual = Render("[n](https://www.nuget.org/packages/TaiwanUtilities)");

        // Assert
        Assert.Contains("href=\"https://www.nuget.org/packages/TaiwanUtilities\"", actual.Html);
        Assert.Empty(actual.Links);
    }

    [Fact]
    public void Render_WithKnownContainer_WrapsInDiv()
    {
        // Act
        var actual = Render(":::stats\n- 約 8 萬\n:::");

        // Assert
        Assert.Contains("<div class=\"stats\">", actual.Html);
        Assert.Empty(actual.Errors);
    }

    [Fact]
    public void Render_WithUnknownContainer_ReportsError()
    {
        // Act
        var actual = Render(":::stat\n- 約 8 萬\n:::");

        // Assert
        Assert.Contains(actual.Errors, error => error.Contains("stat") && error.Contains("/zipcode"));
    }

    [Fact]
    public void Render_WithTwoH1_ReportsError()
    {
        // Act
        var actual = Render("# 另一個");

        // Assert
        Assert.Single(actual.Errors);
    }

    [Fact]
    public void Render_WithoutLeadingH1_ReportsError()
    {
        // Arrange
        var page = new ContentPage("/zipcode", "zh-Hant-TW", PageKind.Guide, "標題", "說明", 1, null, [], "內文\n\n# 標題\n", "content/zipcode.md", new DateOnly(2026, 12, 30));

        // Act
        var actual = MarkdownRendering.Render(page, MarkdownRendering.CreatePipeline());

        // Assert
        Assert.Single(actual.Errors);
    }

    [Fact]
    public void Render_WithH2Id_UsesExplicitId()
    {
        // Act
        var actual = Render("## 怎麼驗證？ {#how}");

        // Assert
        Assert.Contains("<h2 id=\"how\">怎麼驗證？</h2>", actual.Html);
        Assert.Contains(new Heading(2, "how", "怎麼驗證？"), actual.Headings);
        Assert.Empty(actual.Errors);
    }

    [Fact]
    public void Render_WithH2WithoutId_ReportsError()
    {
        // Act
        var actual = Render("## 沒有錨點");

        // Assert
        Assert.Single(actual.Errors);
    }

    [Fact]
    public void Render_WithLabelledCodeBlock_AddsTabindexGroupRoleAndLabel()
    {
        // Act
        var actual = Render("```csharp 範例\nvar x = 1;\n```");

        // Assert
        Assert.Contains("<pre tabindex=\"0\" role=\"group\" aria-label=\"程式碼：範例\" data-label=\"範例\">", actual.Html);
        Assert.DoesNotContain("<pre tabindex=\"0\" role=\"region\"", actual.Html);
        Assert.Contains("<code class=\"language-csharp\">", actual.Html);
        Assert.Empty(actual.Errors);
    }

    [Fact]
    public void Render_WithEnglishPage_UsesEnglishCodePrefix()
    {
        // Act
        var actual = Render("```csharp Sample\nvar x = 1;\n```", "en");

        // Assert
        Assert.Contains("aria-label=\"Code: Sample\"", actual.Html);
    }

    [Fact]
    public void Render_WithUnlabelledCodeBlock_ReportsError()
    {
        // Act
        var actual = Render("```csharp\nvar x = 1;\n```");

        // Assert
        Assert.Single(actual.Errors);
    }

    [Fact]
    public void Render_WithDuplicateCodeLabels_ReportsError()
    {
        // Act
        var actual = Render("```csharp 範例\na\n```\n\n```csharp 範例\nb\n```");

        // Assert
        Assert.Single(actual.Errors);
    }

    [Theory]
    [InlineData("<span style=\"display:none\">x</span>")]
    [InlineData("<div hidden>x</div>")]
    [InlineData("<div style=\"x\">\n\nx\n\n</div>")]
    public void Render_WithStyledHtml_ReportsError(string html)
    {
        // Act
        var actual = Render(html);

        // Assert
        Assert.NotEmpty(actual.Errors);
    }

    [Fact]
    public void Render_WithTable_WrapsInLabelledScrollGroup()
    {
        // Act
        var actual = Render("| 需求 | 呼叫 |\n|---|---|\n| 查郵遞區號 | `ZipCode.Find(string)` |");

        // Assert
        Assert.Matches(@"<div class=""table-scroll"" tabindex=""0"" role=""group"" aria-label=""表格 1"">\s*<table>[\s\S]*</table>\s*</div>", actual.Html);
        Assert.DoesNotContain("role=\"region\"", actual.Html);
        Assert.Empty(actual.Errors);
    }

    [Fact]
    public void Render_WithEnglishTable_UsesEnglishLabel()
    {
        // Act
        var actual = Render("| Need | Call |\n|---|---|\n| Find | `ZipCode.Find(string)` |", "en");

        // Assert
        Assert.Contains("role=\"group\" aria-label=\"Table 1\">", actual.Html);
    }

    [Fact]
    public void Render_WithTwoTables_NumbersLabels()
    {
        // Arrange
        var table = "| a | b |\n|---|---|\n| 1 | 2 |\n";

        // Act
        var actual = Render(table + "\n" + table);

        // Assert
        Assert.Contains("aria-label=\"表格 1\">", actual.Html);
        Assert.Contains("aria-label=\"表格 2\">", actual.Html);
    }

    [Fact]
    public void Render_OnNextPage_RestartsTableNumbering()
    {
        // Arrange
        var table = "| a | b |\n|---|---|\n| 1 | 2 |\n";
        Render(table);

        // Act
        var actual = Render(table);

        // Assert
        Assert.Contains("aria-label=\"表格 1\">", actual.Html);
        Assert.DoesNotContain("表格 2", actual.Html);
    }

    [Fact]
    public void Render_ReturnsH1Text()
    {
        // Act
        var actual = Render("內文");

        // Assert
        Assert.Equal("標題", actual.H1);
    }

    [Theory]
    [InlineData("文字 {style=\"display:none\"}")]
    [InlineData("## T {#a}\n\n文字 {hidden=\"hidden\"}")]
    [InlineData("[x](/a){hidden}")]
    public void Render_WithGenericAttributeStyleOrHidden_ReportsError(string markdown)
    {
        // Act
        var actual = Render(markdown);

        // Assert
        Assert.Contains(actual.Errors, error => error.Contains("style") && error.Contains("hidden"));
    }

    [Fact]
    public void Render_WithSections_ReturnsPlainTextPerH2()
    {
        // Act
        var actual = Render("## A {#alpha}\n\n**粗體**  文字\n\n## B {#beta}\n\n內容");

        // Assert
        Assert.Equal(2, actual.Sections.Count);
        Assert.Equal(new Section(2, "alpha", "A", "粗體 文字"), actual.Sections[0]);
        Assert.Equal(new Section(2, "beta", "B", "內容"), actual.Sections[1]);
    }

    [Fact]
    public void Render_WithH3_EndsH2TextAtNextHeadingOfSameOrHigherLevelOnly()
    {
        // Act
        var actual = Render("## A {#alpha}\n\n前言\n\n### M {#member}\n\n成員 `code`\n\n```csharp 範例\nvar x = 1;\n```\n\n## B {#beta}\n\n內容");

        // Assert
        Assert.Equal(3, actual.Sections.Count);
        Assert.Equal("前言 M 成員 code var x = 1;", actual.Sections[0].Text);
        Assert.Equal(new Section(3, "member", "M", "成員 code var x = 1;"), actual.Sections[1]);
    }
}
