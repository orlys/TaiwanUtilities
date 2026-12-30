namespace Site.Builder.UnitTests;

public sealed class MarkdownTwinTests
{
    private static string Create(string markdown, string language = "zh-Hant-TW")
    {
        var sitePath = language is "en" ? "/en/zipcode" : "/zipcode";
        var page = new ContentPage(sitePath, language, PageKind.Guide, "標題", "說明", 1, null, [], markdown, "content/zipcode.md", new DateOnly(2026, 12, 30));

        return MarkdownTwin.Create(page, "3.x");
    }

    [Fact]
    public void Create_ForChinesePage_StartsWithH1UrlAndMetaLine()
    {
        // Act
        var actual = Create("# 用 C# 查詢 3+3 郵遞區號\n\n內文\n");

        // Assert
        Assert.StartsWith("# 用 C# 查詢 3+3 郵遞區號\n\n網址：https://orlys.github.io/TaiwanUtilities/zipcode\n適用 TaiwanUtilities 3.x · 最後更新 2026-12-30\n\n內文", actual);
    }

    [Fact]
    public void Create_ForEnglishPage_UsesEnglishLabels()
    {
        // Act
        var actual = Create("# Title\n\nBody\n", "en");

        // Assert
        Assert.Contains("URL: https://orlys.github.io/TaiwanUtilities/en/zipcode\nFor TaiwanUtilities 3.x · Last updated 2026-12-30", actual);
    }

    [Fact]
    public void Create_WithContainer_RemovesOnlyMarkerLines()
    {
        // Act
        var actual = Create("# 標題\n\n:::stats\n- 約 8 萬\n:::\n");

        // Assert
        Assert.Contains("- 約 8 萬", actual);
        Assert.DoesNotContain(":::", actual);
    }

    [Fact]
    public void Create_WithInternalLink_UsesAbsoluteTwinUrl()
    {
        // Act
        var actual = Create("# 標題\n\n[a](/faq#offline) [h](/) [e](https://example.com/x)\n");

        // Assert
        Assert.Contains("[a](https://orlys.github.io/TaiwanUtilities/faq.md#offline)", actual);
        Assert.Contains("[h](https://orlys.github.io/TaiwanUtilities/index.md)", actual);
        Assert.Contains("[e](https://example.com/x)", actual);
    }

    [Fact]
    public void Create_WithLinkInsideCode_LeavesItUnchanged()
    {
        // Act
        var actual = Create("# 標題\n\n```md 範例\n[a](/zipcode)\n```\n\n行內 `[a](/zipcode)` 與 [b](/zipcode)\n");

        // Assert
        Assert.Contains("```md 範例\n[a](/zipcode)\n```", actual);
        Assert.Contains("`[a](/zipcode)`", actual);
        Assert.Contains("[b](https://orlys.github.io/TaiwanUtilities/zipcode.md)", actual);
    }

    [Fact]
    public void Create_WithHeadingId_RemovesAttribute()
    {
        // Act
        var actual = Create("# 標題\n\n## 問 {#q}\n");

        // Assert
        Assert.Contains("## 問\n", actual);
        Assert.DoesNotContain("{#q}", actual);
    }

    [Theory]
    [InlineData("````md 範例\n```\n[a](/zipcode)\n```\n[a](/zipcode)\n````")]
    [InlineData("~~~md 範例\n```\n[a](/zipcode)\n~~~")]
    [InlineData("```md 範例\n~~~\n[a](/zipcode)\n```")]
    public void Create_WithNestedFences_LeavesInnerLinksUnchanged(string block)
    {
        // Act
        var actual = Create("# 標題\n\n" + block + "\n\n[b](/zipcode)\n");

        // Assert
        Assert.Contains(block, actual);
        Assert.Contains("[b](https://orlys.github.io/TaiwanUtilities/zipcode.md)", actual);
    }

    [Fact]
    public void Create_WithDoubleBacktickSpan_LeavesItUnchanged()
    {
        // Act
        var actual = Create("# 標題\n\n``a ` [a](/zipcode)`` 與 [b](/zipcode)\n");

        // Assert
        Assert.Contains("``a ` [a](/zipcode)``", actual);
        Assert.Contains("[b](https://orlys.github.io/TaiwanUtilities/zipcode.md)", actual);
    }

    [Fact]
    public void Create_WithLoneBacktickInProse_StillRewritesLinks()
    {
        // Act
        var actual = Create("# 標題\n\n單一 ` 反引號 [b](/zipcode)\n");

        // Assert
        Assert.Contains("[b](https://orlys.github.io/TaiwanUtilities/zipcode.md)", actual);
    }

    [Theory]
    [InlineData("`Foo` 見 [x](/zipcode)")]
    [InlineData("``Foo`` 見 [x](/zipcode)")]
    [InlineData("~Foo~ 見 [x](/zipcode)")]
    [InlineData("    ```\n[x](/zipcode)")]
    [InlineData("```a`b\n[x](/zipcode)")]
    public void Create_WithNonFenceLine_KeepsRewritingFollowingLinks(string markdown)
    {
        // Act
        var actual = Create("# 標題\n\n" + markdown + "\n\n## 問 {#q}\n");

        // Assert
        Assert.DoesNotContain("](/zipcode)", actual);
        Assert.DoesNotContain("{#q}", actual);
    }
}
