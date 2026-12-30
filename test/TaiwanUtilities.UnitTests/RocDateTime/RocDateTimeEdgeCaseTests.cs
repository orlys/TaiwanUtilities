namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 範圍邊界、時區語意、解析與格式化互為反函式等邊界情境
[Trait("Category", "Unit")]
public sealed class RocDateTimeEdgeCaseTests
{
    [Fact]
    public void MinValueAndMaxValue_Constants_AreTheDocumentedBounds()
    {
        // Act
        var min = RocDateTime.MinValue;
        var max = RocDateTime.MaxValue;
        var era = RocDateTime.Era;

        // Assert
        Assert.Equal(new RocDateTime(-999, 1, 1), min);
        Assert.Equal(new RocDateTime(999, 12, 31, 23, 59, 59).AddTicks(9_999_999), max);
        Assert.Equal(new RocDateTime(1, 1, 1), era);
        Assert.True(min < era);
        Assert.True(era < max);
    }

    [Fact]
    public void AddDays_BelowMinValue_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var min = RocDateTime.MinValue;

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(delegate
        {
            min.AddDays(-1);
        });
    }

    [Fact]
    public void AddTicks_AboveMaxValue_ThrowsArgumentOutOfRangeException()
    {
        // Arrange
        var max = RocDateTime.MaxValue;

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(delegate
        {
            max.AddTicks(1);
        });
    }

    [Fact]
    public void FromDateTime_UnspecifiedKind_IsTreatedAsTaipeiWallClock()
    {
        // Arrange
        var unspecified = new DateTime(2025, 10, 24, 0, 0, 0, DateTimeKind.Unspecified);

        // Act
        RocDateTime date = unspecified;

        // Assert
        Assert.Equal(new RocDateTime(114, 10, 24), date);
        Assert.Equal(0, date.Hour);
        Assert.Equal(TimeSpan.FromHours(8), date.ToDateTimeOffset().Offset);
    }

    [Fact]
    public void FromDateTime_UtcKind_IsConvertedToTaipeiTime()
    {
        // Arrange
        var utc = new DateTime(2025, 10, 23, 16, 30, 0, DateTimeKind.Utc);

        // Act
        RocDateTime date = utc;

        // Assert
        Assert.Equal(new RocDateTime(114, 10, 24, 0, 30, 0), date);
    }

    [Fact]
    public void ToDateTime_AnyValue_RoundTripsThroughFrom()
    {
        // Arrange
        var original = new RocDateTime(114, 10, 24, 13, 45, 30);

        // Act
        var restored = RocDateTime.From(original.ToDateTime());

        // Assert
        Assert.Equal(original, restored);
    }

    [Fact]
    public void Date_ValueWithTimeOfDay_IsMidnightOfTheSameDay()
    {
        // Arrange
        var value = new RocDateTime(114, 1, 1, 10, 30, 0);

        // Act
        var date = value.Date;

        // Assert
        Assert.Equal(new RocDateTime(114, 1, 1), date);
    }

    public static TheoryData<string> AllNamedFormats()
    {
        return
        [
            RocDateTimeFormats.ShortDate,
            RocDateTimeFormats.LongDate,
            RocDateTimeFormats.ShortFull,
            RocDateTimeFormats.LongFull,
            RocDateTimeFormats.ShortGeneral,
            RocDateTimeFormats.LongGeneral,
            RocDateTimeFormats.EraDate,
            RocDateTimeFormats.Date,
        ];
    }

    [Theory]
    [MemberData(nameof(AllNamedFormats))]
    public void Parse_OutputOfDateBearingFormat_RestoresTheSameDate(string format)
    {
        // Arrange
        RocDateTime[] samples =
        [
            new RocDateTime(110, 10, 10),
            new RocDateTime(114, 12, 31),
            new RocDateTime(1, 1, 1),
            new RocDateTime(-1, 12, 31),
            new RocDateTime(9, 2, 5),
        ];

        foreach (var sample in samples)
        {
            // Act
            var text = sample.ToString(format);
            var parsed = RocDateTime.TryParse(text, out var restored);

            // Assert
            Assert.True(parsed, $"'{text}' (format {format}) could not be parsed");
            Assert.Equal(sample.Date, restored.Date);
        }
    }

    [Theory]
    [InlineData("114年1月1號", 114, 1, 1)]
    [InlineData("114年1月1号", 114, 1, 1)]
    [InlineData("114年12月３１日", 114, 12, 31)]
    [InlineData("１１４年１２月３１日", 114, 12, 31)]
    [InlineData("一百一十四年十二月三十一日", 114, 12, 31)]
    [InlineData("民國一百一十年十月十日", 110, 10, 10)]
    [InlineData("民前一年十二月三十一日", -1, 12, 31)]
    public void TryParse_CommonHandwrittenForms_ReturnsTheWrittenDate(string input, int year, int month, int day)
    {
        // Act
        var parsed = RocDateTime.TryParse(input, out var date);

        // Assert
        Assert.True(parsed);
        Assert.Equal(new RocDateTime(year, month, day), date);
    }

    [Fact]
    public void TryParse_TimeWithTraditionalDian_Succeeds()
    {
        // Act
        var parsed = RocDateTime.TryParse("114年12月1日10點30分", out var date);

        // Assert
        Assert.True(parsed);
        Assert.Equal(new RocDateTime(114, 12, 1, 10, 30, 0), date);
    }

    [Theory]
    [InlineData("2025-10-24")]
    [InlineData("2025/10/24")]
    [InlineData("2025/1024")]
    [InlineData("2025-1024")]
    [InlineData("2025-10-5")]
    [InlineData("1999-12-31")]
    [InlineData("2025-10-24 14:30")]
    [InlineData("２０２５-１０-２４")]
    [InlineData("20251024")]
    [InlineData("20101024")]
    [InlineData("19991231")]
    [InlineData("2025102414")]
    [InlineData("201010241430")]
    // 也可以讀成民國 20 年 1 月 1 日 14 時（14 時 23 分），西元優先
    [InlineData("20010114")]
    [InlineData("2001011423")]
    public void Parse_GregorianDate_IsRejectedByEveryOverload(string input)
    {
        // Act
        var parseError = Record.Exception(delegate
        {
            RocDateTime.Parse(input);
        });
        var spanParseError = Record.Exception(delegate
        {
            RocDateTime.Parse(input.AsSpan(), null);
        });
        var parsed = RocDateTime.TryParse(input, out _);
        var spanParsed = RocDateTime.TryParse(input.AsSpan(), null, out _);

        // Assert
        Assert.IsType<FormatException>(parseError);
        Assert.IsType<FormatException>(spanParseError);
        Assert.False(parsed);
        Assert.False(spanParsed);
    }

    // 民國年的各種寫法照舊解析，包含短的緊湊寫法、混用的分隔與民前的 ^
    [Theory]
    [InlineData("114-10-24 14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024", 114, 10, 24, 0, 0, 0)]
    [InlineData("0990101", 99, 1, 1, 0, 0, 0)]
    [InlineData("990101", 99, 1, 1, 0, 0, 0)]
    [InlineData("010101", 1, 1, 1, 0, 0, 0)]
    [InlineData("11410", 11, 4, 10, 0, 0, 0)]
    [InlineData("11410241430", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024143005", 114, 10, 24, 14, 30, 5)]
    [InlineData("1141024 14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024 9:30", 114, 10, 24, 9, 30, 0)]
    [InlineData("990101 9:30", 99, 1, 1, 9, 30, 0)]
    [InlineData("99010114", 99, 1, 1, 14, 0, 0)]
    [InlineData("9901011430", 99, 1, 1, 14, 30, 0)]
    [InlineData("990101143005", 99, 1, 1, 14, 30, 5)]
    [InlineData("990101 14-30-05", 99, 1, 1, 14, 30, 5)]
    [InlineData("99010114-30-05", 99, 1, 1, 14, 30, 5)]
    [InlineData("200101 14:30", 20, 1, 1, 14, 30, 0)]
    [InlineData("190105 08:00", 19, 1, 5, 8, 0, 0)]
    [InlineData("2001011430", 20, 1, 1, 14, 30, 0)]
    [InlineData("20010114:30", 20, 1, 1, 14, 30, 0)]
    [InlineData("20001011430", 200, 1, 1, 14, 30, 0)]
    [InlineData("114年10-24", 114, 10, 24, 0, 0, 0)]
    [InlineData("114/10-24", 114, 10, 24, 0, 0, 0)]
    [InlineData("11410/24", 114, 10, 24, 0, 0, 0)]
    [InlineData("114-1024", 114, 10, 24, 0, 0, 0)]
    [InlineData("114/1024", 114, 10, 24, 0, 0, 0)]
    [InlineData("^0040609", -4, 6, 9, 0, 0, 0)]
    [InlineData("^40609", -4, 6, 9, 0, 0, 0)]
    public void TryParse_RocDate_ReturnsTheWrittenValue(
        string input,
        int year,
        int month,
        int day,
        int hour,
        int minute,
        int second)
    {
        // Act
        var parsed = RocDateTime.TryParse(input, out var value);

        // Assert
        Assert.True(parsed);
        Assert.Equal(new RocDateTime(year, month, day, hour, minute, second), value);
    }

    [Theory]
    [InlineData("Q")]
    [InlineData("xyz")]
    [InlineData("!")]
    public void ToString_FormatWithoutAnyKnownToken_ThrowsFormatException(string format)
    {
        // Arrange
        var date = new RocDateTime(114, 1, 1);

        // Act & Assert
        Assert.Throws<FormatException>(delegate
        {
            date.ToString(format);
        });
    }

    [Fact]
    public void ToString_CustomCompositeFormat_StillWorks()
    {
        // Arrange
        var date = new RocDateTime(114, 3, 9);

        // Act
        var text = date.ToString("yyy/MM/dd");

        // Assert
        Assert.Equal("114/03/09", text);
    }
}
