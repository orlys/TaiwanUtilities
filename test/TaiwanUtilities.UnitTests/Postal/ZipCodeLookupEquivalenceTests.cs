namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;
using TaiwanUtilities.Internals;

using Xunit;

// 剪枝後的查詢必須與「逐筆列舉全部路名」的暴力法結果完全相同
[Trait("Category", "Unit")]
public sealed class ZipCodeLookupEquivalenceTests
{
    [Theory]
    [InlineData("臺")]
    [InlineData("台")]
    [InlineData("臺北市")]
    [InlineData("台北市信")]
    [InlineData("臺北市信義區")]
    [InlineData("台北市信義區市府")]
    [InlineData("臺北市信義區市府路")]
    [InlineData("臺北市信義區市府路1號")]
    [InlineData("新北市板橋區文化路一段")]
    [InlineData("高雄")]
    [InlineData("信義區")]
    [InlineData("南海諸")]
    [InlineData("火星市不存在區")]
    [InlineData("a")]
    public void GetSuggestions_AnyPrefix_MatchesBruteForceEnumeration(string partialAddress)
    {
        // Arrange
        const int MAX_RESULTS = 25;
        var expected = EnumerateBruteForce(partialAddress, MAX_RESULTS);

        // Act
        var actual = ZipCode
            .GetSuggestions(partialAddress, MAX_RESULTS)
            .Select(suggestion => suggestion.AddressText)
            .ToList();

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void GetSuggestions_KnownRoadPrefix_ReturnsThatRoad()
    {
        // Act
        var suggestions = ZipCode.GetSuggestions("臺北市信義區市府", 5);

        // Assert
        var suggestion = Assert.Single(suggestions);
        Assert.Equal("臺北市信義區市府路", suggestion.AddressText);
        Assert.StartsWith("110", suggestion.ZipCode);
        Assert.Equal("市府路", suggestion.Address!.Road);
    }

    [Theory]
    [InlineData("台北市信義區市府", "臺北市信義區市府")]
    [InlineData("台中市西屯區台灣大道", "臺中市西屯區臺灣大道")]
    [InlineData("台南", "臺南")]
    public void GetSuggestions_TaiVariant_ReturnsSameAsTraditionalForm(string variant, string traditional)
    {
        // Act
        var fromVariant = ZipCode.GetSuggestions(variant, 10);
        var fromTraditional = ZipCode.GetSuggestions(traditional, 10);

        // Assert
        Assert.NotEmpty(fromVariant);
        Assert.Equal(
            fromTraditional.Select(suggestion => suggestion.AddressText),
            fromVariant.Select(suggestion => suggestion.AddressText));
    }

    [Fact]
    public void FindGroupByFullText_EveryGroup_ReturnsTheFirstGroupWithThatText()
    {
        // Arrange：以逐筆列舉建立「完整文字 → 第一個群組索引」的對照，這就是重構前的行為
        var firstGroupByText = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (city, district, road, group) in PostalLookup.EnumerateGroups())
        {
            var text = city + district + road;
            if (!firstGroupByText.ContainsKey(text))
            {
                firstGroupByText[text] = group;
            }
        }

        // Act
        var mismatches = firstGroupByText
            .Where(pair => PostalLookup.FindGroupByFullText(pair.Key) != pair.Value)
            .Select(pair => pair.Key)
            .ToList();

        // Assert
        Assert.NotEmpty(firstGroupByText);
        Assert.Empty(mismatches);
    }

    [Theory]
    [InlineData("臺北市信義區不存在的路")]
    [InlineData("臺北市")]
    [InlineData("市府路")]
    [InlineData("")]
    public void FindGroupByFullText_NotAGroupKey_ReturnsMinusOne(string text)
    {
        // Act
        var group = PostalLookup.FindGroupByFullText(text);

        // Assert
        Assert.Equal(-1, group);
    }

    // 參考實作：逐筆串接再比對；「台」「臺」視為同一個字
    private static List<string> EnumerateBruteForce(string partialAddress, int maxResults)
    {
        var normalized = AddressTokenizer.Normalize(partialAddress).Replace('台', '臺');
        var results = new List<string>();
        foreach (var (city, district, road, _) in PostalLookup.EnumerateGroups())
        {
            if (results.Count >= maxResults)
            {
                break;
            }

            var fullAddress = city + district + road;
            var comparable = fullAddress.Replace('台', '臺');
            if (comparable.StartsWith(normalized, StringComparison.Ordinal) ||
                normalized.StartsWith(comparable, StringComparison.Ordinal))
            {
                results.Add(fullAddress);
            }
        }

        return results;
    }
}
