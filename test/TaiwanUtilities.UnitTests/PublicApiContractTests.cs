namespace TaiwanUtilities.UnitTests;

using System.ComponentModel;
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

    [Fact]
    public void A6_ZipCode6_FullAddress_ReturnsSixDigits()
    {
        // Act
        var result = ZipCode.Find("臺北市信義區市府路1號");

        // Assert
        Assert.Equal("110204", result.ZipCode6);
        Assert.Equal("110", result.ZipCode3);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    [InlineData(1)]
    [InlineData(115)]
    public void A7_Year_AnyEra_RoundTripsThroughConstructor(int year)
    {
        // Arrange
        var original = new RocDateTime(year, 3, 29);

        // Act
        var rebuilt = new RocDateTime(original.Year, original.Month, original.Day);

        // Assert
        Assert.Equal(year, original.Year);
        Assert.Equal(original, rebuilt);
    }

    [Fact]
    public void A7_ToString_BeforeEra_StillUsesPrefixWithoutMinusSign()
    {
        // Arrange
        var date = new RocDateTime(-1, 1, 1);

        // Act
        var text = date.ToString();

        // Assert
        Assert.Equal("民前1年1月1日", text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("hello world")]
    [InlineData("1234567890")]
    public void A8_PostalAddressParse_NoAddressUnit_FailsConsistently(string input)
    {
        // Act
        var parsed = PostalAddress.TryParse(input, out var address);

        // Assert
        Assert.False(parsed);
        Assert.Null(address);
        Assert.Throws<FormatException>(delegate
        {
            PostalAddress.Parse(input);
        });
    }

    [Fact]
    public void A8_PostalAddressParse_Null_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(delegate
        {
            PostalAddress.Parse(null!);
        });
    }

    [Theory]
    [InlineData("臺北市信義區市府路1號")]
    [InlineData("市府路1號")]
    [InlineData("信義區")]
    public void A8_PostalAddressParse_HasAddressUnit_Succeeds(string input)
    {
        // Act
        var parsed = PostalAddress.TryParse(input, out var address);

        // Assert
        Assert.True(parsed);
        Assert.Equal(input, address!.RawAddress);
    }

    [Fact]
    public void A8_PostalAddressJson_NotAnAddress_ThrowsJsonException()
    {
        // Act & Assert
        Assert.Throws<JsonException>(delegate
        {
            JsonSerializer.Deserialize<PostalAddress>("\"hello world\"");
        });
    }

    [Fact]
    public void B2_ValidateComponents_KnownAddress_ReportsEachComponent()
    {
        // Arrange
        var address = PostalAddress.Parse("臺北市信義區市府路1號");

        // Act
        var validation = address.ValidateComponents();

        // Assert
        Assert.True(validation.IsValidCity);
        Assert.True(validation.IsValidDistrict);
        Assert.True(validation.IsValidRoad);
    }

    [Fact]
    public void B2_ValidateAddress_UnknownRoad_ReportsRoadNotFound()
    {
        // Act
        var result = ZipCode.ValidateAddress("臺北市信義區不存在的路1號");

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(PostalValidationFailureReason.RoadNotFound, result.FailureReason);
    }

    [Fact]
    public void B3_ZipCodeResult_Default_IsNotFound()
    {
        // Act
        var result = new ZipCodeResult();

        // Assert
        Assert.Equal(ZipCodeResultType.NotFound, result.ResultType);
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData(typeof(ZipCodeResult))]
    [InlineData(typeof(PostalValidationResult))]
    [InlineData(typeof(PostalAddressValidation))]
    public void B3_ResultTypes_AnyProperty_HasNoPublicSetter(Type type)
    {
        // Act
        var writable = type
            .GetProperties()
            .Where(property => property.SetMethod is { IsPublic: true })
            .Select(property => property.Name)
            .Where(name => name is not "EqualityContract");

        // Assert
        Assert.Empty(writable);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void B3_PostalRuleIsNumberInRange_OddOnlyRule_ChecksParity(int number, bool expected)
    {
        // Arrange
        var rule = new PostalRule
        {
            NumberParity = PostalNumberParity.Odd,
        };

        // Act
        var inRange = rule.IsNumberInRange(number);

        // Assert
        Assert.Equal(expected, inRange);
    }

    [Fact]
    public void B4_PostalAddress_StringConversions_AreNotImplicit()
    {
        // Act
        var implicitOperators = typeof(PostalAddress)
            .GetMethods()
            .Where(method => method.Name is "op_Implicit");

        // Assert
        Assert.Empty(implicitOperators);
    }

    [Fact]
    public void B4_RocHoliday_BoolConversion_IsNotImplicit()
    {
        // Act
        var implicitOperators = typeof(RocHoliday)
            .GetMethods()
            .Where(method => method.Name is "op_Implicit");

        // Assert
        Assert.Empty(implicitOperators);
    }

    [Fact]
    public void B5_RocHolidayDataSet_Type_IsStatic()
    {
        // Arrange
        var type = typeof(RocHolidayDataSet);

        // Act & Assert
        Assert.True(type.IsAbstract && type.IsSealed);
    }

    [Fact]
    public void B6_ChineseProfanityContains_ProfaneText_ReturnsTrueWithoutChangingText()
    {
        // Arrange
        const string TEXT = "幹你娘都是說說的而已";

        // Act
        var contains = ChineseProfanity.Contains(TEXT);
        var replaced = ChineseProfanity.Replace(TEXT, ProfanityReplacementCharacters.HalfWidthAsterisk);

        // Assert
        Assert.True(contains);
        Assert.Contains("*", replaced);
        Assert.Equal(TEXT.Length, replaced!.Length);
    }

    [Fact]
    public void B6_RocDateTimeIsBeforeEra_BeforeAndAfterEra_MatchesSignOfYear()
    {
        // Arrange
        var before = new RocDateTime(-1, 12, 31);
        var after = new RocDateTime(1, 1, 1);

        // Act & Assert
        Assert.True(before.IsBeforeEra);
        Assert.False(after.IsBeforeEra);
    }

    [Fact]
    public void B8_PostalAddressToString_ParsedAddress_ReturnsAddressText()
    {
        // Arrange
        var address = PostalAddress.Parse("臺北市信義區市府路1號3樓");

        // Act
        var text = address.ToString();
        var interpolated = $"{address}";

        // Assert
        Assert.Equal("臺北市信義區市府路1號3樓", text);
        Assert.Equal(address.ToAddressString(), interpolated);
    }

    [Fact]
    public void B7_ChineseCurrencyJson_Value_RoundTripsAsInvariantString()
    {
        // Arrange
        var amount = new ChineseCurrency(1234.5m);

        // Act
        var json = JsonSerializer.Serialize(amount);
        var restored = JsonSerializer.Deserialize<ChineseCurrency>(json);

        // Assert
        Assert.Equal("\"1234.5\"", json);
        Assert.Equal(amount, restored);
    }

    [Theory]
    [InlineData("1234.5")]
    [InlineData("\"壹仟貳佰參拾肆元伍角整\"")]
    public void B7_ChineseCurrencyJson_NumberOrChineseText_Deserializes(string json)
    {
        // Act
        var amount = JsonSerializer.Deserialize<ChineseCurrency>(json);

        // Assert
        Assert.Equal(new ChineseCurrency(1234.5m), amount);
    }

    [Theory]
    [InlineData("\"不是金額\"")]
    [InlineData("true")]
    public void B7_ChineseCurrencyJson_InvalidValue_ThrowsJsonException(string json)
    {
        // Act & Assert
        Assert.Throws<JsonException>(delegate
        {
            JsonSerializer.Deserialize<ChineseCurrency>(json);
        });
    }

    [Fact]
    public void B7_ChineseCurrencyTypeConverter_StringAndDecimal_Convert()
    {
        // Arrange
        var converter = TypeDescriptor.GetConverter(typeof(ChineseCurrency));

        // Act
        var fromText = converter.ConvertFrom("壹佰元整");
        var fromNumber = converter.ConvertFrom(100m);

        // Assert
        Assert.Equal(new ChineseCurrency(100m), fromText);
        Assert.Equal(new ChineseCurrency(100m), fromNumber);
    }

    [Fact]
    public void B7_ChineseCurrency_GenericParsable_ParsesThroughInterface()
    {
        // Act
        var amount = ParseGeneric<ChineseCurrency>("壹佰元整");

        // Assert
        Assert.Equal(new ChineseCurrency(100m), amount);
    }

    [Theory]
    [InlineData("\"xyz\"")]
    [InlineData("true")]
    public void B7_ChineseNumericJson_InvalidValue_ThrowsJsonException(string json)
    {
        // Act & Assert
        Assert.Throws<JsonException>(delegate
        {
            JsonSerializer.Deserialize<ChineseNumeric>(json);
        });
    }

    [Fact]
    public void B7_ChineseNumericJson_UnderCommaDecimalCulture_RoundTrips()
    {
        // Arrange
        var original = CultureInfo.CurrentCulture;
        var number = new ChineseNumeric(1234.5m);

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            // Act
            var json = JsonSerializer.Serialize(number);
            var restored = JsonSerializer.Deserialize<ChineseNumeric>(json);

            // Assert
            Assert.Equal("\"1234.5\"", json);
            Assert.Equal(number, restored);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    // ---- 以下為 Codex 複審後補上的邊界情境 ----

    [Theory]
    [InlineData("twdx")]
    [InlineData("TWN")]
    [InlineData("dollar")]
    public void Review_ChineseCurrencyToString_UnknownLetterFormat_ThrowsFormatException(string format)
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
    [InlineData("twx")]
    [InlineData("chinese")]
    public void Review_ChineseNumericToString_UnknownLetterFormat_ThrowsFormatException(string format)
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
    [InlineData("N2", "1,234.50")]
    [InlineData("#,##0.000", "1,234.500")]
    [InlineData("F0", "1235")]
    public void Review_ChineseNumericToString_DecimalFormat_StillWorks(string format, string expected)
    {
        // Arrange
        var number = new ChineseNumeric(1234.5m);

        // Act
        var text = number.ToString(format, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(expected, text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Review_RocDateTimeParse_BlankSpan_ThrowsFormatException(string input)
    {
        // Act & Assert
        Assert.Throws<FormatException>(delegate
        {
            RocDateTime.Parse(input.AsSpan());
        });
        Assert.Throws<FormatException>(delegate
        {
            RocDateTime.Parse(input.AsSpan(), CultureInfo.InvariantCulture);
        });
    }

    [Fact]
    public void Review_RocDateTimeJson_WithTimeOfDay_UsesFixedFormatAndRoundTrips()
    {
        // Arrange
        var date = new RocDateTime(115, 11, 29, 13, 45, 30);

        // Act
        var json = JsonSerializer.Serialize(date);
        var restored = JsonSerializer.Deserialize<RocDateTime>(json);

        // Assert
        Assert.Equal(date.ToString(RocDateTimeFormats.LongGeneral), JsonSerializer.Deserialize<string>(json));
        Assert.Equal(date, restored);
    }

    [Theory]
    [InlineData("0.00000000001")]
    [InlineData("-1234567890.123456789")]
    public void Review_ChineseCurrencyTypeConverter_HighPrecision_RoundTripsThroughString(string value)
    {
        // Arrange
        var converter = TypeDescriptor.GetConverter(typeof(ChineseCurrency));
        var amount = new ChineseCurrency(decimal.Parse(value, CultureInfo.InvariantCulture));

        // Act
        var text = converter.ConvertToString(amount);
        var restored = converter.ConvertFromString(text!);

        // Assert
        Assert.Equal(value, text);
        Assert.Equal(amount, restored);
    }

    [Fact]
    public void Review_ChineseNumericTypeConverter_UnderCommaDecimalCulture_RoundTripsThroughString()
    {
        // Arrange
        var original = CultureInfo.CurrentCulture;
        var converter = TypeDescriptor.GetConverter(typeof(ChineseNumeric));
        var number = new ChineseNumeric(1234.5m);

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");

            // Act
            var text = converter.ConvertTo(number, typeof(string));
            var restored = converter.ConvertFrom(text!);

            // Assert
            Assert.Equal("1234.5", text);
            Assert.Equal(number, restored);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Review_DecimalJson_NumberOutOfRange_ThrowsJsonException()
    {
        // Act & Assert
        Assert.Throws<JsonException>(delegate
        {
            JsonSerializer.Deserialize<ChineseNumeric>("1e100");
        });
        Assert.Throws<JsonException>(delegate
        {
            JsonSerializer.Deserialize<ChineseCurrency>("1e100");
        });
    }

    [Fact]
    public void Review_PostalAddressConverters_EmptyAddress_MapToNullBothWays()
    {
        // Arrange
        var converter = TypeDescriptor.GetConverter(typeof(PostalAddress));

        // Act
        var json = JsonSerializer.Serialize(new PostalAddress());
        var fromJson = JsonSerializer.Deserialize<PostalAddress>("\"\"");
        var fromText = converter.ConvertFrom(string.Empty);

        // Assert
        Assert.Equal("null", json);
        Assert.Null(fromJson);
        Assert.Null(fromText);
    }

    private static T ParseGeneric<T>(string text)
        where T : IParsable<T>
    {
        return T.Parse(text, null);
    }
}
