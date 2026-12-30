using System.Reflection;
using Site.Builder.Api;

namespace Site.Builder.UnitTests.Api;

public sealed class ApiPagesTests
{
    private static readonly Assembly s_assembly = typeof(TaiwanUtilities.ZipCode).Assembly;

    private static XmlDocs LoadDocs()
    {
        return XmlDocs.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TaiwanUtilities.xml")));
    }

    private static ContentPage Guide(string sitePath, string h1, int order, params string[] types)
    {
        return new ContentPage(sitePath, "zh-Hant-TW", PageKind.Guide, $"C# {h1}", "說明", order, null, types, $"# {h1}\n\n內文\n", $"{sitePath[1..]}.md", new DateOnly(2026, 12, 30));
    }

    private static IReadOnlyList<ContentPage> Create(List<string>? warnings = null)
    {
        // 故意把 Order 大的頁面放前面，確認總覽依 Order 排序
        var guides = new[]
        {
            Guide("/roc-date", "民國日期", 40, "RocDateTime", "RocDateTimeFormats"),
            Guide("/zipcode", "3+3 郵遞區號查詢", 10, "ZipCode", "ZipCodeResult"),
        };

        return ApiPages.Create(s_assembly, LoadDocs(), guides, new DateOnly(2026, 12, 1), warning => warnings?.Add(warning));
    }

    [Fact]
    public void Create_ForZipCode_ProducesPageAtKebabPath()
    {
        // Act
        var page = Create().Single(p => p.SitePath == "/api/zip-code");

        // Assert
        Assert.Equal("ZipCode（C#）｜TaiwanUtilities API", page.Title);
        Assert.Equal(PageKind.Api, page.Kind);
        Assert.Equal("zh-Hant-TW", page.Language);
        Assert.Equal(new DateOnly(2026, 12, 1), page.LastModified);
        Assert.StartsWith("# ZipCode 類別\n", page.Markdown);
        Assert.Contains("命名空間：TaiwanUtilities · 組件：TaiwanUtilities", page.Markdown);
        Assert.Contains("介紹頁：[3+3 郵遞區號查詢](/zipcode)", page.Markdown);
        Assert.Contains("## 方法 {#methods}", page.Markdown);
        Assert.Contains("### Find(string) {#find-string}", page.Markdown);
        Assert.Contains("```csharp 簽章：Find(string)\npublic static ZipCodeResult Find(string address)\n```", page.Markdown);
        Assert.Contains("| `address` | 台灣地址字串 |", page.Markdown);
        Assert.Contains("(/zipcode)", page.Markdown);
        Assert.DoesNotContain("## 建構式", page.Markdown);
    }

    [Fact]
    public void Create_ForOverloads_GivesEachAnchorAndLabelOnce()
    {
        // Act
        var page = Create().Single(p => p.SitePath == "/api/roc-date-time");

        // Assert
        Assert.StartsWith("# RocDateTime 結構\n", page.Markdown);
        Assert.Contains("### RocDateTime(int, int, int) {#roc-date-time-int-int-int}", page.Markdown);
        Assert.Contains("### From(DateTime) {#from-date-time}", page.Markdown);
        Assert.Contains("### From(DateTime?) {#from-date-time-2}", page.Markdown);
        Assert.Contains("### implicit operator DateTime(RocDateTime) {#op-implicit-roc-date-time", page.Markdown);
        Assert.Contains("## 屬性 {#properties}", page.Markdown);
    }

    [Fact]
    public void Create_ForDerivedType_LinksBaseType()
    {
        // Act
        var pages = Create();

        // Assert
        var barCode = pages.Single(p => p.SitePath == "/api/electronic-invoice-mobile-bar-code");
        Assert.Contains("繼承：[TaiwanIdentifier](/api/taiwan-identifier)", barCode.Markdown);
        Assert.DoesNotContain("繼承：", pages.Single(p => p.SitePath == "/api/zip-code").Markdown);
    }

    [Fact]
    public void Create_ForEnum_ListsValues()
    {
        // Act
        var page = Create().Single(p => p.SitePath == "/api/chinese-profanity-mode");

        // Assert
        Assert.StartsWith("# ChineseProfanityMode 列舉\n", page.Markdown);
        Assert.Contains("## 列舉值 {#values}", page.Markdown);
        Assert.Contains("### Strict {#strict}", page.Markdown);
        Assert.DoesNotContain("## 欄位", page.Markdown);
    }

    [Fact]
    public void Create_Overview_GroupsTypesByGuidePage()
    {
        // Act
        var overview = Create().Single(p => p.SitePath == "/api/");

        // Assert
        Assert.Equal(PageKind.Api, overview.Kind);
        Assert.StartsWith("# API 參考\n", overview.Markdown);
        Assert.Contains("## 3+3 郵遞區號查詢 {#zipcode}", overview.Markdown);
        Assert.Contains("## 民國日期 {#roc-date}", overview.Markdown);
        Assert.True(overview.Markdown.IndexOf("{#zipcode}", StringComparison.Ordinal) < overview.Markdown.IndexOf("{#roc-date}", StringComparison.Ordinal));
        Assert.Contains("[ZipCode](/api/zip-code)", overview.Markdown);
        Assert.Contains("[3+3 郵遞區號查詢](/zipcode)", overview.Markdown);
    }

    [Fact]
    public void Create_ForEveryPage_RendersWithoutErrors()
    {
        // Arrange
        var pipeline = MarkdownRendering.CreatePipeline();

        // Act
        var errors = Create().SelectMany(page => MarkdownRendering.Render(page, pipeline).Errors).ToList();

        // Assert
        Assert.Empty(errors);
    }

    [Fact]
    public void Create_ForEveryPage_LabelsEveryExample()
    {
        // Act
        var pages = Create();

        // Assert
        Assert.DoesNotContain(pages, page => page.Markdown.Split('\n').Contains("```csharp"));
        var generator = pages.Single(p => p.SitePath == "/api/postal-address-generator");
        Assert.Contains("```csharp 範例 1\n", generator.Markdown);
    }

    [Fact]
    public void Create_ForEveryPublicType_ProducesOnePageAndOverview()
    {
        // Act
        var pages = Create();

        // Assert
        var typeCount = s_assembly.GetExportedTypes().Count(type => type.IsNested is false);
        Assert.Equal(typeCount + 1, pages.Count);
        Assert.Equal(pages.Count, pages.Select(p => p.SitePath).Distinct().Count());
        Assert.All(pages, page => Assert.True(SiteUrls.IsValidSitePath(page.SitePath), page.SitePath));
    }

    [Fact]
    public void Create_WithUndocumentedMember_Warns()
    {
        // Arrange
        var warnings = new List<string>();

        // Act
        Create(warnings);

        // Assert
        Assert.Contains(warnings, warning => warning.Contains("M:TaiwanUtilities.PostalAddress.#ctor", StringComparison.Ordinal));
        Assert.Contains(warnings, warning => warning.Contains("M:TaiwanUtilities.RocDateTime.#ctor(System.Int32,System.Int32,System.Int32,System.Int32,System.Int32,System.Int32,System.Int32)", StringComparison.Ordinal));
        Assert.DoesNotContain(warnings, warning => warning.Contains("ToString", StringComparison.Ordinal));
    }

    [Fact]
    public void Create_WithNestedType_WritesItOnOuterPage()
    {
        // Arrange
        var assembly = typeof(XmlDocsTests).Assembly;
        var docs = XmlDocs.Load("<doc><members /></doc>", assembly);

        // Act
        var pages = ApiPages.Create(assembly, docs, [], new DateOnly(2026, 12, 1), _ => { });

        // Assert
        Assert.DoesNotContain(pages, page => page.SitePath.Contains("base-sample", StringComparison.Ordinal));
        var outer = pages.Single(page => page.SitePath == "/api/xml-docs-tests");
        Assert.Contains("## XmlDocsTests.BaseSample 類別 {#xml-docs-tests-base-sample}", outer.Markdown);
        Assert.Contains("### Describe() {#describe}", outer.Markdown);
    }

    [Fact]
    public void DescribeType_WithSummary_ReturnsFirstSentence()
    {
        // Act
        var actual = ApiPages.DescribeType("ZipCode", "查詢郵遞區號。支援 6 碼。");

        // Assert
        Assert.Equal("查詢郵遞區號。", actual);
    }

    [Fact]
    public void DescribeType_WithMarkdownSummary_ReturnsPlainText()
    {
        // Act
        var actual = ApiPages.DescribeType("ZipCodeResult", "[ZipCode](/api/zip-code) 的 `Find` 結果. 其他說明。");

        // Assert
        Assert.Equal("ZipCode 的 Find 結果.", actual);
    }

    [Fact]
    public void DescribeType_WithoutSummary_ReturnsFallback()
    {
        // Act
        var actual = ApiPages.DescribeType("ZipCode", null);

        // Assert
        Assert.Equal("TaiwanUtilities 的 ZipCode 型別：公開成員的簽章與說明。", actual);
    }
}
