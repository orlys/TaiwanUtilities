namespace Site.Builder.UnitTests;

public sealed class LlmsTextTests
{
    private const string Header = "| 需求 | 命名空間 | 呼叫 | 回傳 |\n|---|---|---|---|\n";

    private static string Row(string call, string returns, string @namespace = "TaiwanUtilities")
    {
        return $"| 驗證 | `{@namespace}` | `{call}` | `{returns}` |\n";
    }

    private static IReadOnlyList<string> Verify(string rows)
    {
        return LlmsText.VerifyTypeTable("> 引言\n\n" + Header + rows, typeof(TaiwanUtilities.ZipCode).Assembly);
    }

    private static ContentPage Page(string sitePath, string title, int order, PageKind kind = PageKind.Guide)
    {
        return new ContentPage(sitePath, "zh-Hant-TW", kind, title, "說明", order, null, [], "# " + title + "\n", "content/x.md", new DateOnly(2026, 12, 30));
    }

    [Fact]
    public void ExtractMigrationTable_WithSection_ReturnsTableLines()
    {
        // Arrange
        const string markdown = "## 改名與移除\n\n| 2.x | 3.0 |\n|---|---|\n| `A` | `B` |\n\n## 下一段\n| x |";

        // Act
        var actual = LlmsText.ExtractMigrationTable(markdown);

        // Assert
        Assert.Equal("| 2.x | 3.0 |\n|---|---|\n| `A` | `B` |", actual);
    }

    [Fact]
    public void ExtractMigrationTable_WithoutSection_Throws()
    {
        // Act
        var action = () => LlmsText.ExtractMigrationTable("## 別的\n\n| a |\n");

        // Assert
        Assert.Throws<InvalidOperationException>(action);
    }

    [Fact]
    public void VerifyTypeTable_WithValidRows_ReportsNothing()
    {
        // Arrange
        var rows = Row("TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(string)", "bool")
            + Row("ZipCode.Find(string)", "ZipCodeResult")
            + Row("PostalAddress.ToEnglish()", "string?");

        // Act
        var actual = Verify(rows);

        // Assert
        Assert.Empty(actual);
    }

    [Fact]
    public void VerifyTypeTable_WithMissingMethod_ReportsCall()
    {
        // Act
        var actual = Verify(Row("ZipCode.Lookup(string)", "bool"));

        // Assert
        Assert.Contains(actual, error => error.Contains("ZipCode.Lookup", StringComparison.Ordinal));
    }

    [Fact]
    public void VerifyTypeTable_WithWrongReturnType_ReportsCall()
    {
        // Act
        var actual = Verify(Row("ZipCode.Find(string)", "bool"));

        // Assert
        Assert.Contains(actual, error => error.Contains("ZipCode.Find", StringComparison.Ordinal));
    }

    [Fact]
    public void VerifyTypeTable_WithWrongNamespace_ReportsCall()
    {
        // Act
        var actual = Verify(Row("ZipCode.Find(string)", "ZipCodeResult", "TaiwanUtilities.Postal"));

        // Assert
        Assert.Contains(actual, error => error.Contains("ZipCode.Find", StringComparison.Ordinal));
    }

    [Fact]
    public void VerifyTypeTable_WithoutTable_ReportsError()
    {
        // Act
        var actual = LlmsText.VerifyTypeTable("> 引言\n\n只有文字\n", typeof(TaiwanUtilities.ZipCode).Assembly);

        // Assert
        Assert.Single(actual);
    }

    [Fact]
    public void VerifyTypeTable_WithRenamedHeader_ReportsError()
    {
        // Act
        var actual = LlmsText.VerifyTypeTable("| 用途 | 命名空間 | 呼叫 | 回傳 |\n|---|---|---|---|\n" + Row("ZipCode.Find(string)", "ZipCodeResult"), typeof(TaiwanUtilities.ZipCode).Assembly);

        // Assert
        Assert.NotEmpty(actual);
    }

    [Theory]
    [InlineData("ZipCode")]
    [InlineData("ZipCode()")]
    public void VerifyTypeTable_WithCallWithoutDot_ReportsCall(string call)
    {
        // Act
        var actual = Verify(Row(call, "bool"));

        // Assert
        Assert.Contains(actual, error => error.Contains(call, StringComparison.Ordinal));
    }

    [Fact]
    public void VerifyTypeTable_WithNullableMismatch_ReportsCall()
    {
        // Act
        var actual = Verify(Row("PostalAddress.ToEnglish()", "string"));

        // Assert
        Assert.Contains(actual, error => error.Contains("PostalAddress.ToEnglish", StringComparison.Ordinal));
    }

    [Fact]
    public void VerifyTypeTable_WithRowNotFourColumns_ReportsError()
    {
        // Act
        var actual = Verify("| 驗證 | `TaiwanUtilities` | `ZipCode.Find(string)` |\n");

        // Assert
        Assert.Single(actual);
    }

    [Fact]
    public void CreateIndex_ForPages_ListsTwinsInOrder()
    {
        // Arrange
        var pages = new[]
        {
            Page("/zipcode", "C# 3+3 郵遞區號查詢", 2),
            Page("/", "首頁", 1),
            Page("/404", "找不到頁面", 0, PageKind.NotFound),
        };

        // Act
        var actual = LlmsText.CreateIndex("> 引言\n", "適用行", "| 2.x | 3.0 |", pages, [], []);

        // Assert
        Assert.StartsWith("# TaiwanUtilities\n", actual);
        Assert.Contains("## 3.0 改名對照", actual);
        Assert.Contains("https://github.com/orlys/TaiwanUtilities/blob/main/docs/MIGRATION_3_0.md", actual);
        Assert.Contains("| 2.x | 3.0 |", actual);
        Assert.Contains("- [C# 3+3 郵遞區號查詢](https://orlys.github.io/TaiwanUtilities/zipcode.md): 說明", actual);
        Assert.True(actual.IndexOf("- [首頁]", StringComparison.Ordinal) < actual.IndexOf("- [C# 3+3", StringComparison.Ordinal));
        Assert.DoesNotContain("找不到頁面", actual);
    }

    [Fact]
    public void CreateIndex_ReplacesAppliesToken()
    {
        // Act
        var actual = LlmsText.CreateIndex("> 引言\n> {{applies}}\n", "適用 TaiwanUtilities 3.x · 最後更新 2026-12-30", "| a |", [], [], []);

        // Assert
        Assert.Contains("> 適用 TaiwanUtilities 3.x · 最後更新 2026-12-30", actual);
        Assert.DoesNotContain("{{applies}}", actual);
    }

    [Fact]
    public void CreateIndex_WithApiPages_ListsApiSection()
    {
        // Arrange
        var apiPages = new[]
        {
            Page("/api/", "TaiwanUtilities API 參考", 0, PageKind.Api),
            Page("/api/zip-code", "ZipCode（C#）｜TaiwanUtilities API", 0, PageKind.Api) with { Types = ["ZipCode"], Description = "查詢地址的郵遞區號" },
        };

        // Act
        var actual = LlmsText.CreateIndex("> 引言\n", "適用行", "| a |", [Page("/zipcode", "郵遞區號", 1)], apiPages, []);

        // Assert
        Assert.Contains("\n## API\n", actual);
        Assert.Contains("- [ZipCode](https://orlys.github.io/TaiwanUtilities/api/zip-code.md): 查詢地址的郵遞區號\n", actual);
        Assert.DoesNotContain("api/index.md", actual);
        Assert.True(actual.IndexOf("## 頁面", StringComparison.Ordinal) < actual.IndexOf("## API", StringComparison.Ordinal));
    }

    [Fact]
    public void CreateIndex_WithEnglishPages_ListsOptionalSection()
    {
        // Arrange
        var apiPages = new[] { Page("/api/zip-code", "ZipCode", 0, PageKind.Api) with { Types = ["ZipCode"] } };
        var englishPages = new[]
        {
            Page("/en/zipcode", "Taiwan zip codes in C#", 2) with { Language = "en", Description = "Look up zip codes." },
            Page("/en/", "TaiwanUtilities for .NET", 1) with { Language = "en", Description = "Home." },
            Page("/zipcode", "郵遞區號", 1),
        };

        // Act
        var actual = LlmsText.CreateIndex("> 引言\n", "適用行", "| a |", [Page("/zipcode", "郵遞區號", 1)], apiPages, englishPages);

        // Assert
        var optional = actual.IndexOf("\n## Optional\n", StringComparison.Ordinal);
        Assert.True(optional > actual.IndexOf("## API", StringComparison.Ordinal));
        var section = actual[optional..];
        Assert.Contains("- [Taiwan zip codes in C#](https://orlys.github.io/TaiwanUtilities/en/zipcode.md): Look up zip codes.\n", section);
        Assert.Contains("- [TaiwanUtilities for .NET](https://orlys.github.io/TaiwanUtilities/en/index.md): Home.\n", section);
        Assert.True(section.IndexOf("en/index.md", StringComparison.Ordinal) < section.IndexOf("en/zipcode.md", StringComparison.Ordinal));
        Assert.DoesNotContain("TaiwanUtilities/zipcode.md", section);
    }

    [Fact]
    public void CreateIndex_WithoutEnglishPages_OmitsOptionalSection()
    {
        // Act
        var actual = LlmsText.CreateIndex("> 引言\n", "適用行", "| a |", [Page("/zipcode", "郵遞區號", 1)], [], []);

        // Assert
        Assert.DoesNotContain("## Optional", actual);
    }

    [Fact]
    public void CreateFull_WithTwins_JoinsWithBlankLine()
    {
        // Act
        var actual = LlmsText.CreateFull(["# A\n", "# B"]);

        // Assert
        Assert.Equal("# A\n\n# B\n", actual);
    }
}
