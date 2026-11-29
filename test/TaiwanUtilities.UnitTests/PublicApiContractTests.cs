namespace TaiwanUtilities.UnitTests;

using System.Globalization;
using System.Text.Json;

using TaiwanUtilities;

using Xunit;

// docs/PUBLIC_API_REFACTOR_PLAN.md 各項的回歸測試，方法名稱前綴為計畫項目編號
[Trait("Category", "Unit")]
public sealed class PublicApiContractTests
{
    [Fact]
    public void A1_RocDateTimeToString_WithCultureInfo_MatchesDefaultOutput()
    {
        // Arrange
        var date = new RocDateTime(115, 11, 29);
        var culture = CultureInfo.InvariantCulture;

        // Act
        var plain = date.ToString(culture);
        var shortDate = date.ToString("d", culture);
        var composite = string.Format(culture, "{0}|{0:d}", date);

        // Assert
        Assert.Equal(date.ToString(), plain);
        Assert.Equal(date.ToString("d"), shortDate);
        Assert.Equal($"{date.ToString()}|{date.ToString("d")}", composite);
    }

    [Fact]
    public void A2_ChineseNumericToString_KnownFormatWithCultureInfo_FormatsAsChinese()
    {
        // Arrange
        var number = new ChineseNumeric(123m);

        // Act
        var direct = number.ToString("TW", CultureInfo.InvariantCulture);
        var composite = string.Format(CultureInfo.InvariantCulture, "{0:tw}", number);

        // Assert
        Assert.Equal("壹佰貳拾參", direct);
        Assert.Equal(number.ToString("tw"), composite);
    }

    [Fact]
    public void A2_ChineseNumericToString_NumericFormat_DelegatesToDecimal()
    {
        // Arrange
        var number = new ChineseNumeric(123.5m);

        // Act
        var text = number.ToString("F2", CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal("123.50", text);
    }

    [Theory]
    [InlineData("Tw")]
    [InlineData("cN")]
    [InlineData("Hw")]
    [InlineData("fW")]
    public void A2_ChineseNumericToString_MiscasedFormat_ThrowsFormatException(string format)
    {
        // Arrange
        var number = new ChineseNumeric(123m);

        // Act & Assert
        Assert.Throws<FormatException>(delegate
        {
            number.ToString(format);
        });
    }

    [Theory]
    [InlineData("Twd")]
    [InlineData("tWD")]
    public void A2_ChineseCurrencyToString_MiscasedFormat_ThrowsFormatException(string format)
    {
        // Arrange
        var amount = new ChineseCurrency(123m);

        // Act & Assert
        Assert.Throws<FormatException>(delegate
        {
            amount.ToString(format);
        });
    }

    [Theory]
    [InlineData("\"日期打錯\"")]
    [InlineData("123")]
    [InlineData("true")]
    public void A3_RocDateTimeJson_InvalidValue_ThrowsJsonException(string json)
    {
        // Act & Assert
        Assert.Throws<JsonException>(delegate
        {
            JsonSerializer.Deserialize<RocDateTime>(json);
        });
    }

    [Fact]
    public void A3_RocDateTimeJson_ValidValue_RoundTrips()
    {
        // Arrange
        var date = new RocDateTime(115, 11, 29);

        // Act
        var restored = JsonSerializer.Deserialize<RocDateTime>(JsonSerializer.Serialize(date));

        // Assert
        Assert.Equal(date, restored);
    }

    [Fact]
    public void A5_Parse_Null_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(delegate
        {
            RocDateTime.Parse((string)null!);
        });
        Assert.Throws<ArgumentNullException>(delegate
        {
            ChineseNumeric.Parse((string)null!);
        });
        Assert.Throws<ArgumentNullException>(delegate
        {
            ChineseCurrency.Parse((string)null!);
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    public void A5_Parse_BlankOrMalformed_ThrowsFormatException(string input)
    {
        // Act & Assert
        Assert.Throws<FormatException>(delegate
        {
            RocDateTime.Parse(input);
        });
        Assert.Throws<FormatException>(delegate
        {
            ChineseNumeric.Parse(input);
        });
        Assert.Throws<FormatException>(delegate
        {
            ChineseCurrency.Parse(input);
        });
    }

    [Fact]
    public void A5_SetDefaultFormat_Blank_ThrowsArgumentExceptionNamingFormat()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(delegate
        {
            RocDateTime.SetDefaultFormat(" ");
        });

        // Assert
        Assert.Equal("format", exception.ParamName);
    }
}
