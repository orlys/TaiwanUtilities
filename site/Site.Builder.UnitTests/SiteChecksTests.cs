namespace Site.Builder.UnitTests;

public sealed class SiteChecksTests
{
    private static ContentPage Page(string path, string title = "標題", string description = "說明", string language = "zh-Hant-TW")
    {
        return new ContentPage(path, language, PageKind.Guide, title, description, 10, null, [], "# H1\n", "x.md", new DateOnly(2026, 12, 30));
    }

    [Fact]
    public void CheckPages_WithInvalidPath_ReportsPath()
    {
        // Act
        var errors = SiteChecks.CheckPages([Page("/ZipCode")]);

        // Assert
        Assert.Contains(errors, e => e.Contains("/ZipCode"));
    }

    [Fact]
    public void CheckPages_WithDuplicatePath_ReportsPath()
    {
        // Act
        var errors = SiteChecks.CheckPages([Page("/a", "一", "甲"), Page("/a", "二", "乙")]);

        // Assert
        Assert.Contains(errors, e => e.Contains("/a"));
    }

    [Fact]
    public void CheckPages_WithDuplicateTitleInSameLanguage_ReportsTitle()
    {
        // Act
        var errors = SiteChecks.CheckPages([Page("/a", "同標題", "甲"), Page("/b", "同標題", "乙")]);

        // Assert
        Assert.Contains(errors, e => e.Contains("同標題"));
    }

    [Fact]
    public void CheckPages_WithDuplicateDescriptionInSameLanguage_ReportsDescription()
    {
        // Act
        var errors = SiteChecks.CheckPages([Page("/a", "一", "同說明"), Page("/b", "二", "同說明")]);

        // Assert
        Assert.Contains(errors, e => e.Contains("同說明"));
    }

    [Fact]
    public void CheckPages_WithSameTitleInDifferentLanguages_ReportsNothing()
    {
        // Act
        var errors = SiteChecks.CheckPages([Page("/a"), Page("/en/a", language: "en")]);

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void CheckPages_WithDistinctPages_ReportsNothing()
    {
        // Act
        var errors = SiteChecks.CheckPages([Page("/a", "一", "甲"), Page("/b", "二", "乙")]);

        // Assert
        Assert.Empty(errors);
    }
}
