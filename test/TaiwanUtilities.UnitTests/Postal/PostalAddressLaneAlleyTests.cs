namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 巷弄的文字欄位（Lane／Alley）與數字欄位（LaneNumber／AlleyNumber）
[Trait("Category", "Unit")]
public sealed class PostalAddressLaneAlleyTests
{
    [Fact]
    public void Parse_NumberedLaneAndAlley_ExposesTextAndNumber()
    {
        // Act
        var address = PostalAddress.Parse("臺北市大安區和平東路二段96巷17弄3號");

        // Assert
        Assert.Equal("96巷", address.Lane);
        Assert.Equal(96, address.LaneNumber);
        Assert.Equal("17弄", address.Alley);
        Assert.Equal(17, address.AlleyNumber);
    }

    [Fact]
    public void Parse_NoLaneOrAlley_NumbersAreNull()
    {
        // Act
        var address = PostalAddress.Parse("臺北市信義區市府路1號");

        // Assert
        Assert.Null(address.Lane);
        Assert.Null(address.LaneNumber);
        Assert.Null(address.Alley);
        Assert.Null(address.AlleyNumber);
    }

    [Theory]
    [InlineData("中一巷")]
    [InlineData("巷")]
    [InlineData("")]
    public void LaneNumber_LaneWithoutLeadingDigits_IsNull(string lane)
    {
        // Arrange
        var address = new PostalAddress
        {
            Lane = lane,
            Alley = lane,
        };

        // Act & Assert
        Assert.Null(address.LaneNumber);
        Assert.Null(address.AlleyNumber);
    }

    [Fact]
    public void ValidateComponents_AddressWithSectionAndLane_FindsAMatchingRule()
    {
        // Arrange
        var address = PostalAddress.Parse("臺北市大安區和平東路二段96巷3號");

        // Act
        var validation = address.ValidateComponents();

        // Assert
        Assert.True(validation.IsValid, string.Join("；", validation.Messages));
        Assert.NotNull(validation.MatchedRule);
    }

    [Theory]
    [InlineData("臺北市大安區和平東路二段96巷3號")]
    [InlineData("臺北市大安區和平東路二段9999巷3號")]
    [InlineData("臺北市大安區和平東路二段96巷2號")]
    [InlineData("臺北市信義區市府路1號")]
    [InlineData("臺北市信義區市府路99999號")]
    public void ValidateComponents_AnyAddress_AgreesWithValidateAddress(string text)
    {
        // Act
        var components = PostalAddress.Parse(text).ValidateComponents();
        var delivery = ZipCode.ValidateAddress(text);

        // Assert
        Assert.Equal(delivery.IsValid, components.IsValid);
    }

    [Fact]
    public void ValidateComponents_SameAddress_AgreesWithZipCodeFind()
    {
        // Arrange
        const string TEXT = "臺北市大安區和平東路二段96巷3號";

        // Act
        var validation = PostalAddress.Parse(TEXT).ValidateComponents();
        var found = ZipCode.Find(TEXT);

        // Assert
        Assert.IsType<ZipCodeFoundResult>(found);
        Assert.Equal(found.ShouldBeFound().ZipCode, validation.MatchedRule!.ZipCode);
    }

    [Fact]
    public void ValidateComponents_RoadChangedAfterParsing_UsesTheNewRoad()
    {
        // Arrange
        var address = PostalAddress.Parse("臺北市信義區市府路1號");
        var before = address.ValidateComponents();

        // Act
        address.Road = "不存在的路";
        var after = address.ValidateComponents();

        // Assert
        Assert.True(before.IsValid);
        Assert.False(after.IsValidRoad);
        Assert.False(after.IsValid);
    }
}
