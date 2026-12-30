namespace TaiwanUtilities.UnitTests;

using System.Globalization;

using TaiwanUtilities;

using Xunit;

// 支票模式的捨去、子單位精度與不合理輸入等邊界情境
[Trait("Category", "Unit")]
public sealed class ChineseCurrencyEdgeCaseTests
{
    [Theory]
    [InlineData("0.5", "零元整")]
    [InlineData("1.5", "壹元整")]
    [InlineData("2.5", "貳元整")]
    [InlineData("1234.99", "壹仟貳佰參拾肆元整")]
    [InlineData("-1234.99", "負壹仟貳佰參拾肆元整")]
    [InlineData("-0.4", "零元整")]
    [InlineData("-0.99", "零元整")]
    public void ToString_CheckFormat_DropsEverythingBelowOneDollar(string value, string expected)
    {
        // Arrange
        var amount = new ChineseCurrency(decimal.Parse(value, CultureInfo.InvariantCulture));

        // Act
        var text = amount.ToString(ChineseCurrencyFormats.Check);

        // Assert
        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData("0.1", "零元壹角整")]
    [InlineData("0.0000000001", "零元壹塵")]
    [InlineData("0.1234567891", "零元壹角貳分參厘肆毫伍絲陸忽柒微捌纖玖沙壹塵")]
    [InlineData("-0.05", "負零元伍分")]
    [InlineData("0.00000000001", "零元整")]
    [InlineData("-0.00000000001", "零元整")]
    [InlineData("-0.00000000019", "負零元壹塵")]
    public void ToString_DollarFormat_UsesSubUnitsDownToChen(string value, string expected)
    {
        // Arrange
        var amount = new ChineseCurrency(decimal.Parse(value, CultureInfo.InvariantCulture));

        // Act
        var text = amount.ToString(ChineseCurrencyFormats.Dollar);

        // Assert
        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData("100.05", "壹佰元零伍分")]
    [InlineData("10.01", "壹拾元零壹分")]
    [InlineData("1000.05", "壹仟元零伍分")]
    [InlineData("100.005", "壹佰元零伍厘")]
    [InlineData("100.105", "壹佰元壹角零伍厘")]
    [InlineData("0.105", "零元壹角零伍厘")]
    [InlineData("-100.05", "負壹佰元零伍分")]
    [InlineData("1000.5", "壹仟元伍角整")]
    [InlineData("0.05", "零元伍分")]
    public void ToString_DollarFormat_GapAfterANonZeroDigit_WritesOneZero(string value, string expected)
    {
        // Arrange
        var amount = new ChineseCurrency(decimal.Parse(value, CultureInfo.InvariantCulture));

        // Act
        var text = amount.ToString(ChineseCurrencyFormats.Dollar);

        // Assert
        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData("0.0000001")]
    [InlineData("0.0000000001")]
    [InlineData("1234.5678901234")]
    [InlineData("-98765.4321")]
    [InlineData("100")]
    [InlineData("100.05")]
    [InlineData("100.105")]
    [InlineData("1000.0000000001")]
    public void Parse_OwnDollarOutput_RoundTrips(string value)
    {
        // Arrange
        var amount = new ChineseCurrency(decimal.Parse(value, CultureInfo.InvariantCulture));

        // Act
        var restored = ChineseCurrency.Parse(amount.ToString());

        // Assert
        Assert.Equal(amount, restored);
    }

    [Theory]
    [InlineData("元")]
    [InlineData("負元")]
    [InlineData("一百點五元")]
    [InlineData("一百元整五角")]
    [InlineData("一百元五")]
    [InlineData("一百元三分五角")]
    [InlineData("負")]
    public void Parse_Malformed_FailsConsistently(string input)
    {
        // Act
        var parsed = ChineseCurrency.TryParse(input, out _);

        // Assert
        Assert.False(parsed);
        Assert.Throws<FormatException>(delegate
        {
            ChineseCurrency.Parse(input);
        });
    }
}
