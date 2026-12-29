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
