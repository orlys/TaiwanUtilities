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
    // 開頭恰好四位數、介於 1800–2099，後面接 / - 年 或空白：西元
    [InlineData("2025-10-24")]
    [InlineData("2025/10/24")]
    [InlineData("2025-10-5")]
    [InlineData("1999-12-31")]
    [InlineData("2025-10-24 14:30")]
    [InlineData("2025年10月24日")]
    [InlineData("２０２５-１０-２４")]
    [InlineData("2025/1024")]
    [InlineData("2025-1024")]
    [InlineData("2025 - 10 - 24")]
    [InlineData("2025年1024")]
    [InlineData("2025/1024 14:30")]
    [InlineData("2025-1024 14:30")]
    [InlineData("2025/1024 1430")]
    [InlineData("2025/1024 14")]
    [InlineData("2025 1024")]
    [InlineData("2025 10 24")]
    [InlineData("2025 10 24 14:30")]
    [InlineData("2025 10 2414")]
    [InlineData("２０２５/１０２４")]
    [InlineData("二〇〇一年一月十四日")]
    [InlineData("2025-10")]
    [InlineData("2025/10")]
    [InlineData("2025/1")]
    [InlineData("2025年10月")]
    [InlineData("2025/10/24 14:30")]
    [InlineData("2025-102414")]
    [InlineData("2025/10 24")]
    [InlineData("2025/1024 9")]
    // 也可以讀成民國 20 年 1 月 2 日、18 年 1 月 1 日，開頭四位數接分隔時西元優先
    [InlineData("2001/02 14:30")]
    [InlineData("1801/01 14:30")]
    [InlineData("2025  1024")]
    // 開頭整段 8、10、12 或 14 位數，讀得成 1800–2099 年的 yyyyMMdd[HH[mm[ss]]]，後面是結尾或空白：西元
    [InlineData("20251024")]
    [InlineData("20101024")]
    [InlineData("19991231")]
    [InlineData("20251024 14:30")]
    [InlineData("202510241430")]
    [InlineData("20251024143005")]
    [InlineData("2025102414")]
    [InlineData("201010241430")]
    [InlineData("２０２５１０２４")]
    [InlineData("18950417")]
    // 也可以讀成民國 20 年 1 月 1 日 14 時（14 時 23 分、14 時 23 分 5 秒），西元優先
    [InlineData("20010114")]
    [InlineData("2001011423")]
    [InlineData("200101142305")]
    [InlineData("20251024 1430")]
    [InlineData("2025102414 30")]
    [InlineData("２００１０１１４")]
    [InlineData("二〇〇一〇一一四")]
    [InlineData("20010114 30")]
    [InlineData("19000101")]
    // 開頭恰好四位數，年月日都用分隔寫開：不論年份都是西元
    [InlineData("1799-12-31")]
    [InlineData("1799/12/31 14:30")]
    [InlineData("1799年12月31日")]
    [InlineData("1799 12 31")]
    [InlineData("2100/01/01")]
    [InlineData("2100-1-1")]
    [InlineData("0999/1/1")]
    // 6 位數的緊湊日期後面接空白或連字號時是 yyMMdd，月或日不合法就丟例外（114102 不讀成民國 114 年 1 月 2 日）
    [InlineData("114102 14")]
    [InlineData("114102-4")]
    [InlineData("114101-1")]
    // 緊湊寫法照位數拆：偶數位是 yyMMdd、奇數位是 yyyMMdd，後面是兩位數的時、分、秒；兩種拆法都不合法就丟例外
    [InlineData("19991231-1")]
    [InlineData("17991231")]
    [InlineData("114102")]
    // 其他認不得的寫法：無效字元、四位數的民國年、日期與時間黏在一起的西元
    [InlineData("114.10.24")]
    [InlineData("１１４／１０／２４")]
    [InlineData("２０２５／１０／２４")]
    [InlineData("２０２５－１０－２４")]
    [InlineData("0114/10/24")]
    [InlineData("20251024-14:30")]
    [InlineData("2025102414:30")]
    [InlineData("21000101")]
    public void Parse_InputThatIsNotAnRocDate_IsRejectedByEveryOverload(string input)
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

    [Theory]
    // 民國年的各種寫法，包含短的緊湊寫法與混用的分隔
    [InlineData("990101", 99, 1, 1, 0, 0, 0)]
    [InlineData("0990101", 99, 1, 1, 0, 0, 0)]
    [InlineData("1141024", 114, 10, 24, 0, 0, 0)]
    [InlineData("11410241430", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024143005", 114, 10, 24, 14, 30, 5)]
    [InlineData("1141024 9:30", 114, 10, 24, 9, 30, 0)]
    [InlineData("1141024 14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("99010114", 99, 1, 1, 14, 0, 0)]
    [InlineData("9901011430", 99, 1, 1, 14, 30, 0)]
    [InlineData("990101143005", 99, 1, 1, 14, 30, 5)]
    [InlineData("990101 9:30", 99, 1, 1, 9, 30, 0)]
    [InlineData("114年10-24", 114, 10, 24, 0, 0, 0)]
    [InlineData("114/10-24", 114, 10, 24, 0, 0, 0)]
    [InlineData("11410/24", 114, 10, 24, 0, 0, 0)]
    [InlineData("114-1024", 114, 10, 24, 0, 0, 0)]
    [InlineData("114/1024", 114, 10, 24, 0, 0, 0)]
    [InlineData("11410", 11, 4, 10, 0, 0, 0)]
    [InlineData("114/10/24", 114, 10, 24, 0, 0, 0)]
    [InlineData("114-10-24", 114, 10, 24, 0, 0, 0)]
    [InlineData("114/10/24 9:05", 114, 10, 24, 9, 5, 0)]
    [InlineData("民國114年10月24日", 114, 10, 24, 0, 0, 0)]
    [InlineData("民國99年1月1日", 99, 1, 1, 0, 0, 0)]
    [InlineData("99/1/1", 99, 1, 1, 0, 0, 0)]
    [InlineData("1/1/1", 1, 1, 1, 0, 0, 0)]
    [InlineData("010101", 1, 1, 1, 0, 0, 0)]
    [InlineData("10101", 1, 1, 1, 0, 0, 0)]
    [InlineData("1011", 1, 1, 1, 0, 0, 0)]
    [InlineData("111", 1, 1, 1, 0, 0, 0)]
    [InlineData("114年10月24日", 114, 10, 24, 0, 0, 0)]
    [InlineData("1001010", 100, 10, 10, 0, 0, 0)]
    [InlineData("10010101430", 100, 10, 10, 14, 30, 0)]
    [InlineData("100/01/01", 100, 1, 1, 0, 0, 0)]
    [InlineData("99010114-30-05", 99, 1, 1, 14, 30, 5)]
    [InlineData("990101 14-30-05", 99, 1, 1, 14, 30, 5)]
    [InlineData("99 01/01 14:30", 99, 1, 1, 14, 30, 0)]
    [InlineData("114 1/02 14:30", 114, 1, 2, 14, 30, 0)]
    [InlineData("1141024 14-30-05", 114, 10, 24, 14, 30, 5)]
    [InlineData("11410241430-05", 114, 10, 24, 14, 30, 5)]
    [InlineData("114/10/24 14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("114-10-24 14:30", 114, 10, 24, 14, 30, 0)]
    // 緊湊日期與時間之間的連字號和空白一樣，不會把日期的末位拆成時
    [InlineData("1141024-1430", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024-14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024-14-30", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024-143005", 114, 10, 24, 14, 30, 5)]
    [InlineData("1141024-9:30", 114, 10, 24, 9, 30, 0)]
    [InlineData("990101-1430", 99, 1, 1, 14, 30, 0)]
    [InlineData("990101-14:30", 99, 1, 1, 14, 30, 0)]
    [InlineData("200101-1430", 20, 1, 1, 14, 30, 0)]
    [InlineData("１１４１０２４-１４３０", 114, 10, 24, 14, 30, 0)]
    // 6、7 位數的緊湊日期後面接空白或連字號，分隔後面是時間，一位數的時也不會跟日期黏在一起
    [InlineData("990101 9", 99, 1, 1, 9, 0, 0)]
    [InlineData("990101-9", 99, 1, 1, 9, 0, 0)]
    [InlineData("200101 9", 20, 1, 1, 9, 0, 0)]
    [InlineData("1141024 9", 114, 10, 24, 9, 0, 0)]
    [InlineData("990101 930", 99, 1, 1, 9, 30, 0)]
    [InlineData("^0040609 9", -4, 6, 9, 9, 0, 0)]
    [InlineData("1141024-", 114, 10, 24, 0, 0, 0)]
    [InlineData("1141024 -", 114, 10, 24, 0, 0, 0)]
    // 民國 18–20 年、180–209 年的緊湊寫法接時間，數字段不是 8、10、12、14 位數或後面不是結尾與空白，不當成西元
    [InlineData("1990102", 199, 1, 2, 0, 0, 0)]
    [InlineData("200101 14:30", 20, 1, 1, 14, 30, 0)]
    [InlineData("200101 09:30", 20, 1, 1, 9, 30, 0)]
    [InlineData("190105 08:00", 19, 1, 5, 8, 0, 0)]
    [InlineData("180101 23:59", 18, 1, 1, 23, 59, 0)]
    [InlineData("200112 12:00:00", 20, 1, 12, 12, 0, 0)]
    [InlineData("2001011430", 20, 1, 1, 14, 30, 0)]
    [InlineData("1801011430", 18, 1, 1, 14, 30, 0)]
    [InlineData("20010114:30", 20, 1, 1, 14, 30, 0)]
    [InlineData("20010114時", 20, 1, 1, 14, 0, 0)]
    [InlineData("11410249:30", 114, 10, 24, 9, 30, 0)]
    // 8 位數拆成 6 位日期不合法時，讀成 7 位日期加一位數的時
    [InlineData("11410249", 114, 10, 24, 9, 0, 0)]
    // 說明頁「要注意」的兩種寫法
    [InlineData("200101 14:00", 20, 1, 1, 14, 0, 0)]
    [InlineData("20010114:00", 20, 1, 1, 14, 0, 0)]
    [InlineData("18001011430", 180, 1, 1, 14, 30, 0)]
    [InlineData("20001011430", 200, 1, 1, 14, 30, 0)]
    [InlineData("2000101 14:30", 200, 1, 1, 14, 30, 0)]
    [InlineData("20010114-30", 20, 1, 1, 14, 30, 0)]
    [InlineData("200101 14-30", 20, 1, 1, 14, 30, 0)]
    [InlineData("2001011430-05", 20, 1, 1, 14, 30, 5)]
    [InlineData("200101143005", 20, 1, 1, 14, 30, 5)]
    [InlineData("2001011423-05", 20, 1, 1, 14, 23, 5)]
    [InlineData("20010114-30-05", 20, 1, 1, 14, 30, 5)]
    [InlineData("2001011430:05", 20, 1, 1, 14, 30, 5)]
    [InlineData("2001011423:05", 20, 1, 1, 14, 23, 5)]
    [InlineData("1900101 14:30", 190, 1, 1, 14, 30, 0)]
    // 開頭四位數但不在 1800–2099，照民國年拆開
    [InlineData("9901-0114", 99, 1, 1, 14, 0, 0)]
    [InlineData("9901/0114", 99, 1, 1, 14, 0, 0)]
    [InlineData("9901/01 14:30", 99, 1, 1, 14, 30, 0)]
    [InlineData("9901-01 14:30", 99, 1, 1, 14, 30, 0)]
    [InlineData("1141-0214", 114, 1, 2, 14, 0, 0)]
    [InlineData("1141/02 14:30", 114, 1, 2, 14, 30, 0)]
    [InlineData("1141/0214:30", 114, 1, 2, 14, 30, 0)]
    [InlineData("9911-1430", 99, 11, 1, 4, 30, 0)]
    [InlineData("9911/1430", 99, 11, 1, 4, 30, 0)]
    [InlineData("9901-01", 99, 1, 1, 0, 0, 0)]
    [InlineData("1141-02", 114, 1, 2, 0, 0, 0)]
    // 民前：^、-、前、民前、民國前
    [InlineData("^40609", -4, 6, 9, 0, 0, 0)]
    [InlineData("^0040609", -4, 6, 9, 0, 0, 0)]
    [InlineData("^4/06/09", -4, 6, 9, 0, 0, 0)]
    [InlineData("-4/6/9", -4, 6, 9, 0, 0, 0)]
    [InlineData("前4年6月9日", -4, 6, 9, 0, 0, 0)]
    [InlineData("民國前4年6月9日", -4, 6, 9, 0, 0, 0)]
    [InlineData("民前4年6月9日 14:30", -4, 6, 9, 14, 30, 0)]
    [InlineData("^0040609 14:30", -4, 6, 9, 14, 30, 0)]
    [InlineData("-40609", -4, 6, 9, 0, 0, 0)]
    [InlineData("前40609", -4, 6, 9, 0, 0, 0)]
    [InlineData("民前40609 1430", -4, 6, 9, 14, 30, 0)]
    [InlineData("-0040609 14:30", -4, 6, 9, 14, 30, 0)]
    // 全形數字與中文數字
    [InlineData("1141024９:30", 114, 10, 24, 9, 30, 0)]
    [InlineData("民國一百一十四年十月二十四日", 114, 10, 24, 0, 0, 0)]
    [InlineData("２００１０１ 14:30", 20, 1, 1, 14, 30, 0)]
    [InlineData("２００１０１１４３０", 20, 1, 1, 14, 30, 0)]
    [InlineData("１１４/１０/２４ １４:３０", 114, 10, 24, 14, 30, 0)]
    [InlineData("民國二十年一月一日十四時", 20, 1, 1, 14, 0, 0)]
    [InlineData("二十年一月一日十四時三十分", 20, 1, 1, 14, 30, 0)]
    [InlineData("二〇〇一〇一 十四時", 20, 1, 1, 14, 0, 0)]
    [InlineData("二〇〇一〇一十四時", 20, 1, 1, 14, 0, 0)]
    [InlineData("二〇〇一〇一十四", 200, 10, 14, 0, 0, 0)]
    [InlineData("一一四一〇二四", 114, 10, 24, 0, 0, 0)]
    // 空白隔開的中文數字是兩段，不會併成一段（二十四 十四 不是 64）
    [InlineData("一一四/十/二十四 十四:三十", 114, 10, 24, 14, 30, 0)]
    [InlineData("一一四/十/二十四 十四:三十五", 114, 10, 24, 14, 35, 0)]
    [InlineData("一一四/十/二十四 十四", 114, 10, 24, 14, 0, 0)]
    [InlineData("一一四/十/二 十四", 114, 10, 2, 14, 0, 0)]
    [InlineData("一一四/十/二 十四:三十", 114, 10, 2, 14, 30, 0)]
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

    // 1800–2099 以外的西元年份只用一個分隔或寫成 8 位數，不會被當成西元；照民國的寫法讀得通就照讀，這是說明頁寫明的限制
    [Theory]
    [InlineData("1799/1231", 179, 9, 1, 2, 31, 0)]
    [InlineData("17010101", 17, 1, 1, 1, 0, 0)]
    [InlineData("21001231", 210, 1, 23, 1, 0, 0)]
    [InlineData("21010101", 21, 1, 1, 1, 0, 0)]
    public void TryParse_GregorianYearOutsideTheRejectedRange_IsSplitAsAnRocDate(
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
