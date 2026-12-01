namespace TaiwanUtilities.UnitTests;

using System.ComponentModel;
using System.Text.Json;

using TaiwanUtilities;

using Xunit;

// 手動建構（沒有 NormalizedAddress）的地址要逐欄位組出字串；另含 JSON 與 TypeConverter 的往返
[Trait("Category", "Unit")]
public sealed class PostalAddressFormattingAndConversionTests
{
    [Fact]
    public void ToAddressString_ManuallyBuiltMinimalAddress_JoinsTheComponents()
    {
        // Arrange
        var address = new PostalAddress
        {
            City = "臺北市",
            District = "信義區",
            Road = "市府路",
            Number = 1,
        };

        // Act
        var text = address.ToAddressString();

        // Assert
        Assert.Equal("臺北市信義區市府路1號", text);
        Assert.Equal(text, address.ToString());
    }

    [Fact]
    public void ToAddressString_ManuallyBuiltFullAddress_IncludesEveryComponentInOrder()
    {
        // Arrange
        var address = new PostalAddress
        {
            City = "臺北市",
            District = "大安區",
            Village = "龍坡里",
            Neighborhood = "3鄰",
            Road = "和平東路",
            Section = "2段",
            Lane = "96巷",
            Alley = "17弄",
            Number = 3,
            SubNumbers = [2],
            Floor = "5樓",
            SubFloor = 1,
        };

        // Act
        var text = address.ToAddressString();

        // Assert
        Assert.Equal("臺北市大安區龍坡里3鄰和平東路2段96巷17弄3之2號5樓之1", text);
    }

    [Fact]
    public void ToAddressString_ParsedAddress_EqualsTheManuallyBuiltEquivalent()
    {
        // Arrange
        const string TEXT = "臺北市大安區和平東路2段96巷17弄3之2號5樓之1";
        var parsed = PostalAddress.Parse(TEXT);
        var rebuilt = new PostalAddress
        {
            City = parsed.City,
            District = parsed.District,
            Village = parsed.Village,
            Neighborhood = parsed.Neighborhood,
            Road = parsed.Road,
            Section = parsed.Section,
            Lane = parsed.Lane,
            Alley = parsed.Alley,
            SubAlley = parsed.SubAlley,
            Number = parsed.Number,
            SubNumbers = parsed.SubNumbers,
            IsTemporary = parsed.IsTemporary,
            IsBasement = parsed.IsBasement,
            Floor = parsed.Floor,
            SubFloor = parsed.SubFloor,
            Room = parsed.Room,
            Locality = parsed.Locality,
        };

        // Act
        var text = rebuilt.ToAddressString();

        // Assert
        Assert.Equal(parsed.ToAddressString(), text);
    }

    [Fact]
    public void ToAddressString_EmptyAddress_ReturnsEmptyString()
    {
        // Arrange
        var address = new PostalAddress();

        // Act
        var text = address.ToAddressString();

        // Assert
        Assert.Equal(string.Empty, text);
    }

    [Fact]
    public void Json_ParsedAddress_RoundTripsAsItsAddressString()
    {
        // Arrange
        var address = PostalAddress.Parse("臺北市信義區市府路1號5樓之3");

        // Act
        var json = JsonSerializer.Serialize(address);
        var restored = JsonSerializer.Deserialize<PostalAddress>(json);

        // Assert
        Assert.Equal(address.ToAddressString(), JsonSerializer.Deserialize<string>(json));
        Assert.NotNull(restored);
        Assert.Equal(address.ToAddressString(), restored.ToAddressString());
        Assert.Equal(address.Floor, restored.Floor);
        Assert.Equal(address.SubFloor, restored.SubFloor);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    public void Json_NullOrBlank_DeserializesToNull(string json)
    {
        // Act
        var address = JsonSerializer.Deserialize<PostalAddress>(json);

        // Assert
        Assert.Null(address);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("\"hello world\"")]
    [InlineData("{}")]
    public void Json_NotAnAddress_ThrowsJsonException(string json)
    {
        // Act & Assert
        Assert.Throws<JsonException>(delegate
        {
            JsonSerializer.Deserialize<PostalAddress>(json);
        });
    }

    [Fact]
    public void TypeConverter_StringAndAddress_ConvertBothWays()
    {
        // Arrange
        const string TEXT = "臺北市信義區市府路1號";
        var converter = TypeDescriptor.GetConverter(typeof(PostalAddress));
        var address = PostalAddress.Parse(TEXT);

        // Act
        var fromText = Assert.IsType<PostalAddress>(converter.ConvertFrom(TEXT));
        var fromAddress = converter.ConvertFrom(address);
        var toText = converter.ConvertTo(address, typeof(string));

        // Assert
        Assert.True(converter.CanConvertFrom(typeof(string)));
        Assert.True(converter.CanConvertTo(typeof(string)));
        Assert.False(converter.CanConvertFrom(typeof(int)));
        Assert.Equal(TEXT, fromText.ToAddressString());
        Assert.Same(address, fromAddress);
        Assert.Equal(TEXT, toText);
    }

    [Fact]
    public void TypeConverter_NotAnAddress_ThrowsFormatException()
    {
        // Arrange
        var converter = TypeDescriptor.GetConverter(typeof(PostalAddress));

        // Act & Assert
        Assert.Throws<FormatException>(delegate
        {
            converter.ConvertFrom("hello world");
        });
    }
}
