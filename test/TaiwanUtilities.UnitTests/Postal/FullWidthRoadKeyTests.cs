namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities.Internals;
using Xunit;

/// <summary>
/// 全形數字路名鍵：資料裡的全形數字與正規化後的半形輸入視為同一個字
/// </summary>
public sealed class FullWidthRoadKeyTests
{
    [Fact]
    public void MatchLongestRoad_HalfWidthInput_MatchesFullWidthKey()
    {
        // Arrange
        var text = "豐原大道四段三0三街1號";

        // Act
        var length = PostalLookup.MatchLongestRoad("臺中市", "豐原區", text, 0, out var group);

        // Assert
        Assert.Equal("豐原大道四段三0三街".Length, length);
        Assert.Equal("豐原大道四段三０三街", PostalLookup.GetRoad(group));
    }

    [Theory]
    [InlineData("臺中市豐原區豐原大道四段三０三街1號")]
    [InlineData("臺中市豐原區豐原大道四段三0三街1號")]
    public void Parse_FullWidthRoadKey_DoesNotDuplicateRoadUnit(string address)
    {
        // Arrange

        // Act
        var parsed = PostalAddress.Parse(address);
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal("豐原大道四段三０三街", parsed.RoadKey);
        Assert.True(string.IsNullOrEmpty(parsed.Locality));
        Assert.Equal("臺中市豐原區豐原大道四段三０三街1號", parsed.NormalizedAddress);
        Assert.Equal("420076", result.ShouldBeFound().ZipCode);
    }
}
