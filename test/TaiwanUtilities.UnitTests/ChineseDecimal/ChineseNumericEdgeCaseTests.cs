namespace TaiwanUtilities.UnitTests;

using System.Globalization;

using TaiwanUtilities;

using Xunit;

// 小數、全形、不合理輸入與溢位等邊界情境
[Trait("Category", "Unit")]
public sealed class ChineseNumericEdgeCaseTests
{
    [Theory]
    [InlineData("1234.5", "１２３４．５")]
    [InlineData("-0.5", "－０．５")]
    [InlineData("-42", "－４２")]
    [InlineData("0", "０")]
    public void ToString_FullWidthFormat_MapsEveryCharacter(string value, string expected)
    {
        // Arrange
        var number = new ChineseNumeric(decimal.Parse(value, CultureInfo.InvariantCulture));

        // Act
        var text = number.ToString(ChineseNumericFormats.FullWidth);

        // Assert
        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData("sv-SE")]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    public void ToString_WidthFormats_IgnoreCurrentCulture(string cultureName)
    {
        // Arrange
        var original = CultureInfo.CurrentCulture;
        var number = new ChineseNumeric(-1234.5m);

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

            // Act
            var halfWidth = number.ToString(ChineseNumericFormats.HalfWidth);
            var fullWidth = number.ToString(ChineseNumericFormats.FullWidth);

            // Assert
            Assert.Equal("-1234.5", halfWidth);
            Assert.Equal("－１２３４．５", fullWidth);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData("1234.5", "tw", "一千二百三十四點五")]
    [InlineData("1234.5", "TW", "壹仟貳佰參拾肆點伍")]
    [InlineData("1234.5", "cn", "一千二百三十四点五")]
    [InlineData("0.5", "tw", "〇點五")]
    [InlineData("-0.05", "tw", "負〇點〇五")]
    [InlineData("1.50", "tw", "一點五")]
    [InlineData("42", "tw", "四十二")]
    public void ToString_ChineseFormatWithFraction_KeepsDecimalDigits(string value, string format, string expected)
    {
        // Arrange
        var number = new ChineseNumeric(decimal.Parse(value, CultureInfo.InvariantCulture));

        // Act
        var text = number.ToString(format);

        // Assert
        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData("1234.5")]
    [InlineData("0.5")]
    [InlineData("-0.05")]
    [InlineData("-9876543210.123456789")]
    [InlineData("79228162514264337593543950335")]
    public void Parse_OutputOfEveryChineseFormat_RoundTrips(string value)
    {
        // Arrange
        var number = new ChineseNumeric(decimal.Parse(value, CultureInfo.InvariantCulture));
        string[] formats =
        [
            ChineseNumericFormats.TraditionalLowercase,
            ChineseNumericFormats.TraditionalUppercase,
            ChineseNumericFormats.SimplifiedLowercase,
            ChineseNumericFormats.SimplifiedUppercase,
        ];

        foreach (var format in formats)
        {
            // Act
            var restored = ChineseNumeric.Parse(number.ToString(format));

            // Assert
            Assert.Equal(number, restored);
        }
    }

    [Theory]
    [InlineData("三負五")]
    [InlineData("負負三")]
    [InlineData("一千千")]
    [InlineData("十十")]
    [InlineData("一萬萬")]
    [InlineData("萬億")]
    [InlineData("一千萬億")]
    [InlineData("一萬一萬")]
    [InlineData("一億一萬一億")]
    [InlineData("八穰")]
    public void Parse_MalformedOrOutOfRange_FailsWithoutOtherExceptions(string input)
    {
        // Act
        var parsed = ChineseNumeric.TryParse(input, out _);

        // Assert
        Assert.False(parsed);
        Assert.Throws<FormatException>(delegate
        {
            ChineseNumeric.Parse(input);
        });
    }

    [Theory]
    [InlineData("千百十", "1110")]
    [InlineData("一千零一萬", "10010000")]
    [InlineData("三萬五千", "35000")]
    [InlineData("兩百萬", "2000000")]
    [InlineData("十萬", "100000")]
    [InlineData("一百一十", "110")]
    [InlineData("二十", "20")]
    [InlineData("一兆二千億三千萬", "1200030000000")]
    [InlineData("一億二千萬", "120000000")]
    [InlineData("三微", "0.000003")]
    public void Parse_LenientButValidForms_StillAccepted(string input, string expected)
    {
        // Act
        var value = (decimal)ChineseNumeric.Parse(input);

        // Assert
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), value);
    }
}
