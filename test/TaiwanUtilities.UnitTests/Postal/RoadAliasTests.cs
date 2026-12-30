namespace TaiwanUtilities.UnitTests;

using Xunit;

/// <summary>
/// 路名錯字別名：錯字路名經郵局別名表還原為正名
/// </summary>
public sealed class RoadAliasTests
{
    [Theory]
    [InlineData("南投縣草屯鎮嘉與街1號", "542005")]
    [InlineData("新竹市北區興港三路1號", "300055")]
    [InlineData("臺中市霧峰區復與二段1號", "413004")]
    [InlineData("臺中市霧峰區復與2段1號", "413004")]
    [InlineData("桃園市龜山區萬壽一段項好巷1號", "333026")]
    public void Find_MisspelledRoad_ResolvesThroughAlias(string address, string zip)
    {
        // Arrange

        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(zip, result.ShouldBeFound().ZipCode);
    }

    [Fact]
    public void Parse_MisspelledRoad_ReturnsCanonicalRoad()
    {
        // Arrange
        var address = "臺中市霧峰區復與二段1號";

        // Act
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal("復興路", parsed.Road);
        Assert.Equal("二段", parsed.Section);
        Assert.Equal("臺中市霧峰區復興路二段1號", parsed.NormalizedAddress);
    }

    [Fact]
    public void ToEnglish_MisspelledRoad_UsesCanonicalEnglishName()
    {
        // Arrange
        var parsed = PostalAddress.Parse("南投縣草屯鎮嘉與街1號");

        // Act
        var english = parsed.ToEnglish();

        // Assert
        Assert.Equal("No. 1, Jiaxing St., Caotun Township, Nantou County", english);
    }

    [Fact]
    public void Parse_AliasLongerThanExactRoad_AdoptsAlias()
    {
        // Arrange
        // 礁溪街本身是路名鍵，但別名「礁溪街一段」更長，指向礁溪路一段
        var address = "宜蘭縣礁溪鄉礁溪街一段1號";

        // Act
        var parsed = PostalAddress.Parse(address);
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal("礁溪路", parsed.Road);
        Assert.Equal("一段", parsed.Section);
        Assert.Equal("262005", result.ShouldBeFound().ZipCode);
    }

    [Fact]
    public void Parse_ExactRoadWithoutLongerAliasMatch_KeepsExactRoad()
    {
        // Arrange
        // 同區有以「礁溪街」開頭的別名，但輸入沒有接段號，別名不成立
        var address = "宜蘭縣礁溪鄉礁溪街1號";

        // Act
        var parsed = PostalAddress.Parse(address);
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal("礁溪街", parsed.Road);
        Assert.Null(parsed.Section);
        Assert.Equal("262002", result.ShouldBeFound().ZipCode);
    }

    [Fact]
    public void Tokenize_ExactRoad_IsNotRewritten()
    {
        // Arrange

        // Act
        var jiaxing = PostalAddress.Parse("南投縣草屯鎮嘉興街1號");
        var fuxing = PostalAddress.Parse("臺中市霧峰區復興路二段1號");

        // Assert
        Assert.Equal("嘉興街", jiaxing.Road);
        Assert.Equal("復興路", fuxing.Road);
    }
}
