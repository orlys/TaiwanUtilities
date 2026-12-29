namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities.Internals;
using Xunit;

/// <summary>
/// 舊縣市（2010 年改制前）與舊鄉鎮市寫法：還原為現行縣市與行政區
/// </summary>
public sealed class LegacyCountyTests
{
    [Theory]
    [InlineData("臺北縣板橋市干城路1號", "新北市板橋區干城路1號")]
    [InlineData("台北縣瑞芳鎮東和路1號", "新北市瑞芳區東和路1號")]
    [InlineData("桃園縣桃園市中正路1號", "桃園市桃園區中正路1號")]
    [InlineData("臺南縣新營市南新街1號", "臺南市新營區南新街1號")]
    [InlineData("高雄縣岡山鎮大德三路1號", "高雄市岡山區大德三路1號")]
    [InlineData("新北市板橋市干城路1號", "新北市板橋區干城路1號")]
    [InlineData("苗栗縣頭份鎮中央路1號", "苗栗縣頭份市中央路1號")]
    public void Find_LegacyCountyOrTownship_MatchesModernAddress(string legacy, string modern)
    {
        // Arrange

        // Act
        var legacyResult = ZipCode.Find(legacy);
        var modernResult = ZipCode.Find(modern);

        // Assert
        Assert.IsType<ZipCodeFoundResult>(modernResult);
        Assert.Equal(modernResult.ShouldBeFound().ZipCode, legacyResult.ShouldBeFound().ZipCode);
    }

    [Fact]
    public void Parse_LegacyCounty_ReturnsCurrentCityAndDistrict()
    {
        // Arrange
        var address = "臺北縣板橋市干城路1號";

        // Act
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal("新北市", parsed.City);
        Assert.Equal("板橋區", parsed.District);
    }

    [Fact]
    public void Parse_LegacyTownshipUpgradedToCity_ReturnsCanonicalDistrict()
    {
        // Arrange
        var address = "苗栗縣頭份鎮中央路1號";

        // Act
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal("頭份市", parsed.District);
    }

    [Fact]
    public void MatchDistrictByStem_SingleCharStem_ReturnsZero()
    {
        // Arrange

        // Act
        var length = PostalLookup.MatchDistrictByStem("臺南市", "東市場路1號", 0, out var district);

        // Assert
        Assert.Equal(0, length);
        Assert.Equal(-1, district);
    }
}
