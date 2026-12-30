namespace TaiwanUtilities.UnitTests;

using Xunit;

/// <summary>
/// 村里切分與正名：依郵局村里表切出村里，異體字與村／里／裡混用還原為正名
/// </summary>
public sealed class VillageMatchingTests
{
    [Theory]
    [InlineData("臺東縣臺東市豊里里上海街1號", "豐里里", "上海街", "950008")]
    [InlineData("屏東縣新埤鄉新埤裡三民路1號", "新埤村", "三民路", "925022")]
    [InlineData("苗栗縣通霄鎮烏湄裡中興路1號", "烏眉里", "中興路", "357006")]
    [InlineData("臺北市大安區敦煌裡舟山路1號", "敦煌里", "舟山路", "106032")]
    [InlineData("臺南市新化區護國村大同街1號", "護國里", "大同街", "712001")]
    public void Parse_VillageVariant_ReturnsCanonicalVillageAndFindsZip(string address, string village, string road, string zip)
    {
        // Arrange

        // Act
        var parsed = PostalAddress.Parse(address);
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(village, parsed.Village);
        Assert.Equal(road, parsed.Road);
        Assert.Equal(zip, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    [InlineData("嘉義市東區後湖裡1號", "600050")]
    [InlineData("嘉義市東區後湖里1號", "600050")]
    [InlineData("臺南市玉井區豐里里1號", "714004")]
    [InlineData("臺南市東山區科里里1號", "733012")]
    [InlineData("花蓮縣富里鄉明里村1號", "983003")]
    public void Find_RoadlessVillageWhoseRoadKeyIsStem_FindsZip(string address, string zip)
    {
        // Arrange

        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(zip, result.ShouldBeFound().ZipCode);
    }

    [Fact]
    public void ValidateAddress_RoadlessVillageWhoseRoadKeyIsStem_AgreesWithFind()
    {
        // Arrange
        var address = "嘉義市東區後湖裡1號";

        // Act
        var validation = ZipCode.ValidateAddress(address);
        var found = ZipCode.Find(address);

        // Assert
        Assert.True(validation.IsValid);
        Assert.Equal(found.ShouldBeFound().ZipCode, validation.ZipCode);
    }

    [Fact]
    public void Parse_RoadKeyEqualToVillageName_KeepsLocality()
    {
        // Arrange
        var address = "連江縣南竿鄉介壽村1號";

        // Act
        var parsed = PostalAddress.Parse(address);
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal("介壽村", parsed.Locality);
        Assert.Null(parsed.Village);
        Assert.Equal("209001", result.ShouldBeFound().ZipCode);
    }

    [Fact]
    public void Parse_UnknownVillage_FallsBackToUnitSplit()
    {
        // Arrange
        var address = "臺北市大安區火星里舟山路1號";

        // Act
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal("火星里", parsed.Village);
        Assert.Equal("舟山路", parsed.Road);
    }

    [Fact]
    public void Find_SingleCharVillage_SkipsStemFallback()
    {
        // Arrange
        // 村里只有一個字時去掉村／里會變成空鍵，不得拿空鍵查路名
        var address = "臺北市大安區里1號";

        // Act
        var parsed = PostalAddress.Parse(address);
        var result = ZipCode.Find(address);
        var validation = ZipCode.ValidateAddress(address);

        // Assert
        Assert.Equal("里", parsed.Village);
        Assert.False(result.IsFound());
        Assert.False(validation.IsValid);
    }
}
