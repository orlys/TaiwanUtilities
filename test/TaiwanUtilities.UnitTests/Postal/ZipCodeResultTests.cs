namespace TaiwanUtilities.UnitTests;

using System.Reflection;

using TaiwanUtilities;

using Xunit;

// ZipCode.Find 的結果是封閉的兩種狀態：查到（ZipCodeFoundResult）與查不到（ZipCodeNotFoundResult）
[Trait("Category", "Unit")]
public sealed class ZipCodeResultTests
{
    [Fact]
    public void Find_KnownAddress_ReturnsFoundResultWithZipCodeAndScope()
    {
        // Arrange
        const string TEXT = "台北市信義區市府路1號";

        // Act
        var result = ZipCode.Find(TEXT);

        // Assert
        var found = Assert.IsType<ZipCodeFoundResult>(result);
        Assert.Equal(6, found.ZipCode.Length);
        Assert.StartsWith("110", found.ZipCode);
        Assert.Equal("110", found.ZipCode3);
        Assert.NotEmpty(found.MatchedScope);
    }

    [Fact]
    public void Find_AnyAddress_KeepsOriginalAndNormalizedText()
    {
        // Arrange
        const string TEXT = "台北市信義區市府路１號";

        // Act
        var result = ZipCode.Find(TEXT);

        // Assert
        Assert.Equal(TEXT, result.OriginalAddress);
        Assert.Equal("臺北市信義區市府路1號", result.NormalizedAddress);
        Assert.Equal("臺北市", result.Address.City);
        Assert.Equal("信義區", result.Address.District);
        Assert.Equal("市府路", result.Address.Road);
        Assert.Equal(1, result.Address.Number);
    }

    [Theory]
    [InlineData("臺北市不存在區某某路1號")]
    [InlineData("這不是地址")]
    [InlineData("")]
    [InlineData("   ")]
    public void Find_UnknownOrBlankAddress_ReturnsNotFoundResult(string text)
    {
        // Act
        var result = ZipCode.Find(text);

        // Assert
        Assert.IsType<ZipCodeNotFoundResult>(result);
        Assert.Equal(text, result.OriginalAddress);
        Assert.NotNull(result.Address);
    }

    [Fact]
    public void Find_Null_ReturnsNotFoundResultWithEmptyText()
    {
        // Act
        var result = ZipCode.Find(null!);

        // Assert
        Assert.IsType<ZipCodeNotFoundResult>(result);
        Assert.Equal(string.Empty, result.OriginalAddress);
    }

    [Fact]
    public void ParseMatchedRule_FoundResult_ReturnsRuleForItsScope()
    {
        // Arrange
        var found = ZipCode.Find("臺北市信義區市府路1號").ShouldBeFound();

        // Act
        var rule = found.ParseMatchedRule();

        // Assert
        Assert.NotNull(rule);
        Assert.Equal(found.MatchedScope, rule.RawRule);
    }

    [Fact]
    public void ResultHierarchy_PublicSubtypes_AreExactlyFoundAndNotFound()
    {
        // Arrange
        const BindingFlags ALL_INSTANCE = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        // Act
        var subtypes = typeof(ZipCodeResult)
            .Assembly
            .GetExportedTypes()
            .Where(type => type.IsSubclassOf(typeof(ZipCodeResult)))
            .Select(type => type.Name)
            .OrderBy(name => name, StringComparer.Ordinal);
        var inheritableConstructors = typeof(ZipCodeResult)
            .GetConstructors(ALL_INSTANCE)
            .Where(constructor => constructor.IsPublic || constructor.IsFamily || constructor.IsFamilyOrAssembly);

        // Assert
        Assert.Equal(["ZipCodeFoundResult", "ZipCodeNotFoundResult"], subtypes);
        Assert.True(typeof(ZipCodeResult).IsAbstract);
        Assert.Empty(inheritableConstructors);
    }
}
