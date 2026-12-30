namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 網站 site/content 各頁範例裡用註解寫出的結果，必須與實際行為一致
[Trait("Category", "Unit")]
public sealed class SiteSampleTests
{
    // site/content/index.md
    [Fact]
    public void HomePage_Samples_MatchDocumentedResults()
    {
        // Arrange
        RocDateTime date = new DateTime(2025, 10, 24);

        // Act
        var result = ZipCode.Find("台北市信義區市府路1號");
        var valid = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675");
        var text = date.ToString("D");

        // Assert
        var found = Assert.IsType<ZipCodeFoundResult>(result);
        Assert.Equal("110204", found.ZipCode);
        Assert.True(valid);
        Assert.Equal("114年10月24日", text);

        // 首頁統計寫「約 8 萬」筆投遞規則
        Assert.InRange(ZipCode.DataVersion.RecordCount, 75_000, 84_999);
    }

    // site/content/faq.md
    [Fact]
    public void FaqPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var input = "臺北市信義區市府";

        // Act
        var result = ZipCode.Find(input);
        var check = ZipCode.ValidateAddress(input);
        var suggestions = ZipCode.GetSuggestions(input, maxResults: 5);

        // Assert
        Assert.IsType<ZipCodeNotFoundResult>(result);
        Assert.Equal(PostalValidationFailureReason.RoadNotFound, check.FailureReason);
        Assert.Equal("臺北市信義區市府路", suggestions[0].AddressText);
        Assert.Equal("110204", suggestions[0].ZipCode);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", ZipCode.DataVersion.Version);
    }
}
