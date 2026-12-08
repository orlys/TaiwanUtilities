namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 合法號碼加上結尾換行、空白或混入全形數字時，一律不得通過，也不得拋出例外
[Trait("Category", "Unit")]
public sealed class ValidatorInputHygieneTests
{
    public static TheoryData<string, Func<string, bool>> ValidSamples()
    {
        return new TheoryData<string, Func<string, bool>>
        {
            { "A123456789", input => TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(input) },
            { "12345675", input => TaiwanIdentifiers.UnifiedBusinessNumber.Validate(input) },
            { "AB12345678901234", input => TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate(input) },
            { "/2134567", input => TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate(input) },
            { "2134567", input => TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate(input) },
        };
    }

    [Theory]
    [MemberData(nameof(ValidSamples))]
    public void Validate_ValidSample_ReturnsTrue(string sample, Func<string, bool> validate)
    {
        // Act
        var valid = validate(sample);

        // Assert
        Assert.True(valid);
    }

    [Theory]
    [MemberData(nameof(ValidSamples))]
    public void Validate_ValidSampleWithTrailingNewline_ReturnsFalse(string sample, Func<string, bool> validate)
    {
        // Act
        var withLineFeed = validate(sample + "\n");
        var withCarriageReturn = validate(sample + "\r\n");

        // Assert
        Assert.False(withLineFeed);
        Assert.False(withCarriageReturn);
    }

    [Theory]
    [MemberData(nameof(ValidSamples))]
    public void Validate_ValidSampleWithSurroundingSpace_ReturnsFalse(string sample, Func<string, bool> validate)
    {
        // Act
        var leading = validate(" " + sample);
        var trailing = validate(sample + " ");

        // Assert
        Assert.False(leading);
        Assert.False(trailing);
    }

    [Theory]
    [MemberData(nameof(ValidSamples))]
    public void Validate_ValidSampleWithFullWidthDigit_ReturnsFalse(string sample, Func<string, bool> validate)
    {
        // Arrange
        var lastDigitIndex = sample.LastIndexOfAny(['0', '1', '2', '3', '4', '5', '6', '7', '8', '9']);
        var fullWidthDigit = (char)('０' + (sample[lastDigitIndex] - '0'));
        var tampered = sample.Remove(lastDigitIndex, 1).Insert(lastDigitIndex, fullWidthDigit.ToString());

        // Act
        var valid = validate(tampered);

        // Assert
        Assert.False(valid);
    }

    [Theory]
    [MemberData(nameof(ValidSamples))]
    public void Validate_NullOrBlank_ReturnsFalse(string sample, Func<string, bool> validate)
    {
        // Act
        var fromNull = validate(null!);
        var fromEmpty = validate(string.Empty);
        var fromBlank = validate(new string(' ', sample.Length));

        // Assert
        Assert.False(fromNull);
        Assert.False(fromEmpty);
        Assert.False(fromBlank);
    }
}
