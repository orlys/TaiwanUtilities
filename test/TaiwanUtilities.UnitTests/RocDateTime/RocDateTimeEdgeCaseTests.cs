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
            new RocDateTime(-4, 6, 9, 9, 5, 7),
            new RocDateTime(999, 12, 31, 23, 59, 59),
            new RocDateTime(-999, 1, 1),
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

    public static TheoryData<string> FormatsWithTime()
    {
        return
        [
            RocDateTimeFormats.ShortFull,
            RocDateTimeFormats.LongFull,
            RocDateTimeFormats.ShortGeneral,
            RocDateTimeFormats.LongGeneral,
            string.Empty,
        ];
    }

    // 空字串代表不帶格式的 ToString()，預設格式是 G
    [Theory]
    [MemberData(nameof(FormatsWithTime))]
    public void Parse_OutputOfFormatWithTime_RestoresTheSameValue(string format)
    {
        // Arrange
        RocDateTime[] samples =
        [
            new RocDateTime(114, 10, 24, 14, 30, 45),
            new RocDateTime(-4, 6, 9, 9, 5, 7),
            new RocDateTime(999, 12, 31, 23, 59, 59),
            new RocDateTime(20, 1, 1, 14, 0, 0),
            new RocDateTime(1, 1, 1),
        ];

        foreach (var sample in samples)
        {
            // Act
            var text = (format.Length == 0) ? sample.ToString() : sample.ToString(format);
            var parsed = RocDateTime.TryParse(text, out var restored);

            // Assert
            Assert.True(parsed, $"'{text}' (format {format}) could not be parsed");
            Assert.Equal(sample, restored);
        }
    }

    // 只有時間、年月或單一欄位的格式讀不回來；ShortYearMonth 在 origin/main 會讀成錯的日期（114/10 → 民國 11 年 4 月 10 日），現在丟例外
    [Theory]
    [InlineData(RocDateTimeFormats.ShortTime)]
    [InlineData(RocDateTimeFormats.LongTime)]
    [InlineData(RocDateTimeFormats.Time)]
    [InlineData(RocDateTimeFormats.ShortYearMonth)]
    [InlineData(RocDateTimeFormats.LongYearMonth)]
    [InlineData(RocDateTimeFormats.EraYear)]
    [InlineData(RocDateTimeFormats.Year)]
    [InlineData(RocDateTimeFormats.Month)]
    [InlineData(RocDateTimeFormats.Day)]
    [InlineData(RocDateTimeFormats.Hour)]
    [InlineData(RocDateTimeFormats.Minute)]
    [InlineData(RocDateTimeFormats.Second)]
    public void TryParse_OutputOfFormatWithoutAFullDate_ReturnsFalse(string format)
    {
        // Arrange
        RocDateTime[] samples =
        [
            new RocDateTime(114, 10, 24, 14, 30, 45),
            new RocDateTime(-4, 6, 9, 9, 5, 7),
        ];

        foreach (var sample in samples)
        {
            // Act
            var text = sample.ToString(format);
            var parsed = RocDateTime.TryParse(text, out _);

            // Assert
            Assert.False(parsed, $"'{text}' (format {format}) should not parse");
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
    // 出生年月日這類欄位常見的寫法：年月日標記或直接寫數字
    [InlineData("114年10月24日", 114, 10, 24)]
    [InlineData("民國114年10月24日", 114, 10, 24)]
    [InlineData("79年1月2日", 79, 1, 2)]
    [InlineData("一一四年十月二十四日", 114, 10, 24)]
    [InlineData("民國七十九年一月二日", 79, 1, 2)]
    [InlineData("1141024", 114, 10, 24)]
    [InlineData("0791024", 79, 10, 24)]
    [InlineData("791024", 79, 10, 24)]
    [InlineData("79.10.24", 79, 10, 24)]
    [InlineData("79/1/2", 79, 1, 2)]
    [InlineData("１１４年１０月２４日", 114, 10, 24)]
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
    // G1：第一段數字剛好四位數，後面接 / - . 年 或空白，不論年份都是西元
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
    [InlineData("２０２５／１０／２４")]
    [InlineData("２０２５－１０－２４")]
    [InlineData("二〇〇一年一月十四日")]
    [InlineData("2025-10")]
    [InlineData("2025/10")]
    [InlineData("2025/1")]
    [InlineData("2025年10月")]
    [InlineData("2025/10/24 14:30")]
    [InlineData("2025-102414")]
    [InlineData("2025/10 24")]
    [InlineData("2025/1024 9")]
    [InlineData("2001/02 14:30")]
    [InlineData("1801/01 14:30")]
    [InlineData("2025  1024")]
    [InlineData("1799-12-31")]
    [InlineData("1799/12/31 14:30")]
    [InlineData("1799年12月31日")]
    [InlineData("1799 12 31")]
    [InlineData("1799/1231")]
    [InlineData("2100/01/01")]
    [InlineData("2100-1-1")]
    [InlineData("0999/1/1")]
    [InlineData("0114/10/24")]
    // G1 也擋下民國年直接接月份的四位數寫法（origin/main 讀成民國 99 年 1 月 1 日、114 年 1 月 2 日這類值）
    [InlineData("9901/01 14:30")]
    [InlineData("9901-01 14:30")]
    [InlineData("9901-01")]
    [InlineData("9901-0114")]
    [InlineData("9901/0114")]
    [InlineData("1141-02")]
    [InlineData("1141-0214")]
    [InlineData("1141/02 14:30")]
    [InlineData("1141/0214:30")]
    [InlineData("9911-1430")]
    [InlineData("9911/1430")]
    // G3：讀不成合法 yyMMdd 的 6 位數，前 4 位是 1800–2099、後 2 位是 01–12，是西元年月
    [InlineData("202510")]
    [InlineData("202510 9")]
    [InlineData("180001")]
    [InlineData("209912")]
    // G2：開頭整段 8、10、12 或 14 位數，讀得成 1800–2099 年的 yyyyMMdd[HH[mm[ss]]]，後面是結尾或空白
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
    // 8 位數只拆成 6 位日期加兩位數的時，拆出來的日期或時間不合法
    [InlineData("17991231")]
    [InlineData("21000101")]
    [InlineData("21001231")]
    [InlineData("11410249")]
    [InlineData("11411014")]
    [InlineData("10131014")]
    // 有兩種以上合法讀法：114102 是 114/1/02 或 114/10/2，114101 是 114/1/01 或 114/10/1，10101 是 1/01/01 或 10/1/01，
    // 40609 是 4/06/09 或 40/6/09；20010114 後面接「時」或「:」，可以是 200101 加 14 時或 2001011 加 4 時
    [InlineData("114102")]
    [InlineData("114102 14")]
    [InlineData("114102-4")]
    [InlineData("114101-1")]
    [InlineData("10101")]
    [InlineData("^40609")]
    [InlineData("-40609")]
    [InlineData("前40609")]
    [InlineData("前 40609")]
    [InlineData("民前40609 1430")]
    [InlineData("20010114時")]
    [InlineData("20010114:30")]
    [InlineData("20010114:00")]
    [InlineData("01010110時9分")]
    [InlineData("99010114時")]
    // 拆法只看格式合法：03102310時 可以是 3/10/23 10 時，也可以是 31/02/31 0 時（不存在的日期也算一種讀法）
    [InlineData("03102310時")]
    [InlineData("05011319時")]
    // 7 位數後面接 - 與一或兩位數，前 6 位也是日期時，可以是 990/10/19 15 時或 99/01/01 9 時 15 分
    [InlineData("9901019-15")]
    [InlineData("9901019-5")]
    [InlineData("2001010-15")]
    // 語法以外的寫法：少於 5 位數、年月日標記與符號混用、只有一個分隔、只有年月、時間用 - 分隔、時間直接接在有分隔的日期後面、
    // 8 位數以上的緊湊寫法後面又接 - 或 :、3 位數的時間、日期與時間之間有兩個分隔、中文數字整段換不成數字
    [InlineData("1011")]
    [InlineData("111")]
    [InlineData("114年10-24")]
    [InlineData("114.10.24日")]
    [InlineData("114 10 24日")]
    [InlineData("11410/24")]
    [InlineData("114-1024")]
    [InlineData("114/1024")]
    [InlineData("114年10月")]
    [InlineData("990101 14-30-05")]
    [InlineData("1141024 14-30-05")]
    [InlineData("1141024-14-30")]
    [InlineData("200101 14-30")]
    [InlineData("114/10/2414:30")]
    [InlineData("114/10/24-14:30")]
    [InlineData("99010114-30-05")]
    [InlineData("11410241430-05")]
    [InlineData("19991231-1")]
    [InlineData("20010114-30")]
    [InlineData("20010114-30-05")]
    [InlineData("2001011430-05")]
    [InlineData("2001011423-05")]
    [InlineData("2001011430:05")]
    [InlineData("2001011423:05")]
    [InlineData("20251024-14:30")]
    [InlineData("2025102414:30")]
    [InlineData("990101:14:00")]
    [InlineData("990101 930")]
    // 隔了空白，9901019 是 7 位數的日期 990/10/19，「時」前面沒有時
    [InlineData("9901019 時")]
    [InlineData("1141024 1 5")]
    [InlineData("1141024 -")]
    [InlineData("1141024- 1430")]
    [InlineData("1141024 - 1430")]
    // 「日」只接在年月日標記的寫法後面
    [InlineData("114/10/24日")]
    [InlineData("二〇〇一〇一十四時")]
    [InlineData("二〇〇一〇一十四")]
    // 空白把中文數字分成兩段：二十 四 是 20 與 4，「4日」不是時間
    [InlineData("一一四年十月二十 四日")]
    // 超出範圍不改拆法；7 位數是 yyyMMdd，9901019-30 的 30 是時
    [InlineData("114/10/24 25")]
    [InlineData("114/10/32")]
    [InlineData("114/10/24 9:60")]
    [InlineData("114/13/01")]
    [InlineData("114/10/24 24:00")]
    [InlineData("114/10/24 14:30:60")]
    [InlineData("0/1/1")]
    [InlineData("000101")]
    [InlineData("民前0年1月1日")]
    [InlineData("9901019-30")]
    [InlineData("2001010-30")]
    [InlineData("2001010 30")]
    // 格式合法的拆法（月 01–12、日 01–31）日期不存在時不改拆法：791131 是 79/11/31，34229 可以是 34/2/29，20631 可以是 20/6/31
    [InlineData("791131")]
    [InlineData("101131")]
    [InlineData("111131")]
    [InlineData("34229")]
    [InlineData("20631")]
    // 5 位數也讀得成年月 yyyMM（年 1–999、月 01–12）：11410 可以是民國 114 年 10 月
    [InlineData("11410")]
    [InlineData("11001")]
    [InlineData("11410 9")]
    // 無效字元
    [InlineData("114,10,24")]
    [InlineData("114/10/24\n")]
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
    // D1 有分隔的日期：年 1–3 位、月與日 1–2 位，分隔是 /、-、. 或空白，可以不同，符號前後可以有空白
    [InlineData("114/10/24", 114, 10, 24, 0, 0, 0)]
    [InlineData("114-10-24", 114, 10, 24, 0, 0, 0)]
    [InlineData("114.10.24", 114, 10, 24, 0, 0, 0)]
    [InlineData("１１４／１０／２４", 114, 10, 24, 0, 0, 0)]
    [InlineData("114/10-24", 114, 10, 24, 0, 0, 0)]
    [InlineData("114 / 10 / 24", 114, 10, 24, 0, 0, 0)]
    [InlineData("99 12 1", 99, 12, 1, 0, 0, 0)]
    [InlineData("九九 一二 三一", 99, 12, 31, 0, 0, 0)]
    [InlineData("99 01/01 14:30", 99, 1, 1, 14, 30, 0)]
    [InlineData("114 1/02 14:30", 114, 1, 2, 14, 30, 0)]
    [InlineData("99/1/1", 99, 1, 1, 0, 0, 0)]
    [InlineData("1/1/1", 1, 1, 1, 0, 0, 0)]
    [InlineData("100/01/01", 100, 1, 1, 0, 0, 0)]
    // D1 年月日標記：「日」可以省略、可以寫成「號」，標記前後可以有空白
    [InlineData("民國99年1月1日", 99, 1, 1, 0, 0, 0)]
    [InlineData("114年10月24號", 114, 10, 24, 0, 0, 0)]
    [InlineData("114 年 10 月 24 日", 114, 10, 24, 0, 0, 0)]
    [InlineData("114年 10月 24日", 114, 10, 24, 0, 0, 0)]
    [InlineData("民國 114年10月24日", 114, 10, 24, 0, 0, 0)]
    // D2 補零的緊湊日期：6 位數 yyMMdd、7 位數 yyyMMdd
    [InlineData("990101", 99, 1, 1, 0, 0, 0)]
    [InlineData("0990101", 99, 1, 1, 0, 0, 0)]
    [InlineData("010101", 1, 1, 1, 0, 0, 0)]
    [InlineData("1001010", 100, 10, 10, 0, 0, 0)]
    [InlineData("1990102", 199, 1, 2, 0, 0, 0)]
    [InlineData("民國 1141024", 114, 10, 24, 0, 0, 0)]
    // 合法的 6 位數一律讀成 yyMMdd：100110 是民國 10 年 1 月 10 日，不是 100 年 1 月 10 日
    [InlineData("100110", 10, 1, 10, 0, 0, 0)]
    [InlineData("200101", 20, 1, 1, 0, 0, 0)]
    [InlineData("100110 9", 10, 1, 10, 9, 0, 0)]
    [InlineData("1000110 9", 100, 1, 10, 9, 0, 0)]
    // D3 沒補零的緊湊日期：5 位數或格式不像 yyMMdd 的 6 位數，所有拆法裡只有一種格式合法；5 位數也不能讀成年月
    [InlineData("114325", 114, 3, 25, 0, 0, 0)]
    [InlineData("99120", 99, 1, 20, 0, 0, 0)]
    // 年 00 不算一種讀法：001011 不是 00/10/11，是 001/01/1
    [InlineData("001011", 1, 1, 1, 0, 0, 0)]
    // D2 直接接時間：8、10、12 位數是 6 位日期加 HH、HHmm、HHmmss，9、11、13 位數是 7 位日期加這些
    [InlineData("99010114", 99, 1, 1, 14, 0, 0)]
    [InlineData("03102310", 3, 10, 23, 10, 0, 0)]
    [InlineData("9901011430", 99, 1, 1, 14, 30, 0)]
    [InlineData("990101143005", 99, 1, 1, 14, 30, 5)]
    [InlineData("11410241430", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024143005", 114, 10, 24, 14, 30, 5)]
    [InlineData("10010101430", 100, 10, 10, 14, 30, 0)]
    [InlineData("200101143005", 20, 1, 1, 14, 30, 5)]
    [InlineData("2001011430", 20, 1, 1, 14, 30, 0)]
    [InlineData("1801011430", 18, 1, 1, 14, 30, 0)]
    [InlineData("18001011430", 180, 1, 1, 14, 30, 0)]
    [InlineData("20001011430", 200, 1, 1, 14, 30, 0)]
    [InlineData("２００１０１１４３０", 20, 1, 1, 14, 30, 0)]
    // 補零的日期加一或兩位數的時，直接接「時」「點」或「:」：只有一種拆法合法才收
    [InlineData("9901019時", 99, 1, 1, 9, 0, 0)]
    [InlineData("00101010時", 1, 1, 1, 0, 0, 0)]
    [InlineData("9901019:30", 99, 1, 1, 9, 30, 0)]
    [InlineData("11410249:30", 114, 10, 24, 9, 30, 0)]
    [InlineData("1141024９:30", 114, 10, 24, 9, 30, 0)]
    // 時間接在空白後面：H:mm[:ss]、H時[mm分[ss秒]]，或純數字 H、HH、HHmm、HHmmss
    [InlineData("114/10/24 9:05", 114, 10, 24, 9, 5, 0)]
    [InlineData("114/10/24 14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("114-10-24 14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("114/10/24 14:30:15", 114, 10, 24, 14, 30, 15)]
    [InlineData("114/10/24 9", 114, 10, 24, 9, 0, 0)]
    [InlineData("114.10.24 14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("114/10/24 14時", 114, 10, 24, 14, 0, 0)]
    [InlineData("114/10/24 14時30", 114, 10, 24, 14, 30, 0)]
    [InlineData("114/10/24 14時30分", 114, 10, 24, 14, 30, 0)]
    [InlineData("114/10/24 14時30分15", 114, 10, 24, 14, 30, 15)]
    [InlineData("114/10/24 14時30分15秒", 114, 10, 24, 14, 30, 15)]
    [InlineData("114/10/24 14 時 30 分", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024 9:30", 114, 10, 24, 9, 30, 0)]
    [InlineData("1141024 14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("990101 9:30", 99, 1, 1, 9, 30, 0)]
    [InlineData("200101 14:30", 20, 1, 1, 14, 30, 0)]
    [InlineData("200101 09:30", 20, 1, 1, 9, 30, 0)]
    [InlineData("200101 14:00", 20, 1, 1, 14, 0, 0)]
    [InlineData("190105 08:00", 19, 1, 5, 8, 0, 0)]
    [InlineData("180101 23:59", 18, 1, 1, 23, 59, 0)]
    [InlineData("200112 12:00:00", 20, 1, 12, 12, 0, 0)]
    [InlineData("2000101 14:30", 200, 1, 1, 14, 30, 0)]
    [InlineData("1900101 14:30", 190, 1, 1, 14, 30, 0)]
    [InlineData("２００１０１ 14:30", 20, 1, 1, 14, 30, 0)]
    [InlineData("１１４/１０/２４ １４:３０", 114, 10, 24, 14, 30, 0)]
    // 時間不會吃掉日的末位（origin/main 把 114/10/12 3:30 讀成 114/10/01 23:30）
    [InlineData("114/10/12 3:30", 114, 10, 12, 3, 30, 0)]
    [InlineData("99/1/10 0:30", 99, 1, 10, 0, 30, 0)]
    [InlineData("114-10-12 3:30", 114, 10, 12, 3, 30, 0)]
    [InlineData("114年10月12 3:30", 114, 10, 12, 3, 30, 0)]
    [InlineData("114年10月12日 3:30", 114, 10, 12, 3, 30, 0)]
    [InlineData("114年10月12日3:30", 114, 10, 12, 3, 30, 0)]
    // 「日」後面的時間可以直接相連或隔空白
    [InlineData("114年10月24日14時30分", 114, 10, 24, 14, 30, 0)]
    [InlineData("114年10月24日 14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("114年10月24日10点30分", 114, 10, 24, 10, 30, 0)]
    [InlineData("114年10月24日10时30分", 114, 10, 24, 10, 30, 0)]
    // 緊湊日期後面可以隔一個 -，一位數的時也不會跟日期黏在一起；只有 - 沒有時間也可以
    [InlineData("1141024-1430", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024-14:30", 114, 10, 24, 14, 30, 0)]
    [InlineData("1141024-143005", 114, 10, 24, 14, 30, 5)]
    [InlineData("1141024-9:30", 114, 10, 24, 9, 30, 0)]
    [InlineData("990101-1430", 99, 1, 1, 14, 30, 0)]
    [InlineData("990101-14:30", 99, 1, 1, 14, 30, 0)]
    [InlineData("200101-1430", 20, 1, 1, 14, 30, 0)]
    [InlineData("1141024-15", 114, 10, 24, 15, 0, 0)]
    [InlineData("9901019 15", 990, 10, 19, 15, 0, 0)]
    [InlineData("2001010-9時", 200, 10, 10, 9, 0, 0)]
    [InlineData("010101-1009", 1, 1, 1, 10, 9, 0)]
    [InlineData("１１４１０２４-１４３０", 114, 10, 24, 14, 30, 0)]
    [InlineData("民國 1141024-1430", 114, 10, 24, 14, 30, 0)]
    [InlineData("990101 9", 99, 1, 1, 9, 0, 0)]
    [InlineData("990101-9", 99, 1, 1, 9, 0, 0)]
    [InlineData("200101 9", 20, 1, 1, 9, 0, 0)]
    [InlineData("1141024 9", 114, 10, 24, 9, 0, 0)]
    [InlineData("^0040609 9", -4, 6, 9, 9, 0, 0)]
    [InlineData("1141024-", 114, 10, 24, 0, 0, 0)]
    // 民前：^、-、前、民前、民國前；「民國」與「民国」也照舊
    [InlineData("^0040609", -4, 6, 9, 0, 0, 0)]
    [InlineData("^4/06/09", -4, 6, 9, 0, 0, 0)]
    [InlineData("-4/6/9", -4, 6, 9, 0, 0, 0)]
    [InlineData("前4年6月9日", -4, 6, 9, 0, 0, 0)]
    [InlineData("民國前4年6月9日", -4, 6, 9, 0, 0, 0)]
    [InlineData("民前4年6月9日 14:30", -4, 6, 9, 14, 30, 0)]
    [InlineData("^0040609 14:30", -4, 6, 9, 14, 30, 0)]
    [InlineData("-0040609 14:30", -4, 6, 9, 14, 30, 0)]
    [InlineData("民国114年10月24日", 114, 10, 24, 0, 0, 0)]
    [InlineData("民114/10/24", 114, 10, 24, 0, 0, 0)]
    [InlineData("民國^4/6/9", -4, 6, 9, 0, 0, 0)]
    // 中文數字每段各自換成數字
    [InlineData("民國一百一十四年十月二十四日", 114, 10, 24, 0, 0, 0)]
    [InlineData("民國二十年一月一日十四時", 20, 1, 1, 14, 0, 0)]
    [InlineData("二十年一月一日十四時三十分", 20, 1, 1, 14, 30, 0)]
    [InlineData("二〇〇一〇一 十四時", 20, 1, 1, 14, 0, 0)]
    [InlineData("一一四一〇二四", 114, 10, 24, 0, 0, 0)]
    // 空白隔開的中文數字是兩段（二十 九 是 20 與 9，不是 29）
    [InlineData("一一四/十/二十四 十四:三十", 114, 10, 24, 14, 30, 0)]
    [InlineData("一一四/十/二十四 十四:三十五", 114, 10, 24, 14, 35, 0)]
    [InlineData("一一四/十/二十四 十四", 114, 10, 24, 14, 0, 0)]
    [InlineData("一一四/十/二 十四", 114, 10, 2, 14, 0, 0)]
    [InlineData("一一四/十/二 十四:三十", 114, 10, 2, 14, 30, 0)]
    [InlineData("一百一十四/十/二十四 九", 114, 10, 24, 9, 0, 0)]
    [InlineData("一一四/十/二十 九", 114, 10, 20, 9, 0, 0)]
    [InlineData("一一四/十/十 九", 114, 10, 10, 9, 0, 0)]
    [InlineData("一一四/十/二十 四", 114, 10, 20, 4, 0, 0)]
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

    // 1800–2099 以外的西元年份寫成 8 位數，剛好讀得成 6 位日期加兩位數的時，就照民國的寫法讀；這是說明頁寫明的限制
    [Theory]
    [InlineData("17010101", 17, 1, 1, 1, 0, 0)]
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

    // ParseExact 讀得回 ToString 用同一個格式寫出的字串；fields 是格式寫到的欄位：1 只有年、2 到月、3 到日、6 到秒，
    // 沒寫到的欄位是月 1、日 1、00:00:00
    [Theory]
    [InlineData(RocDateTimeFormats.ShortDate, 3)]
    [InlineData(RocDateTimeFormats.LongDate, 3)]
    [InlineData(RocDateTimeFormats.ShortFull, 6)]
    [InlineData(RocDateTimeFormats.LongFull, 6)]
    [InlineData(RocDateTimeFormats.ShortGeneral, 6)]
    [InlineData(RocDateTimeFormats.LongGeneral, 6)]
    [InlineData(RocDateTimeFormats.ShortYearMonth, 2)]
    [InlineData(RocDateTimeFormats.LongYearMonth, 2)]
    [InlineData(RocDateTimeFormats.EraDate, 3)]
    [InlineData(RocDateTimeFormats.Date, 3)]
    [InlineData(RocDateTimeFormats.EraYear, 1)]
    [InlineData(RocDateTimeFormats.Year, 1)]
    [InlineData("yyy", 1)]
    [InlineData("year", 1)]
    [InlineData("date", 3)]
    [InlineData("DATE", 3)]
    [InlineData("full", 6)]
    [InlineData("FULL", 6)]
    [InlineData("yyy/MM/dd", 3)]
    [InlineData("yyyMMdd", 3)]
    [InlineData("yyy-MM-dd HH:mm:ss", 6)]
    // 自訂格式裡的「年」「月」「日」本身是格式，年月日各寫兩次
    [InlineData("yyy年MM月dd日", 3)]
    [InlineData("民國日期時間", 6)]
    [InlineData("datetime", 6)]
    [InlineData("Mdd", 3)]
    // 正規表示式的特殊字元在自訂格式裡是字面字元
    [InlineData("yyy|MM|dd", 3)]
    [InlineData("yyy(MM)dd", 3)]
    [InlineData("yyy[MM]dd", 3)]
    [InlineData("yyy{MM}dd", 3)]
    [InlineData("yyy+MM*dd?", 3)]
    [InlineData(@"yyy\MM$dd", 3)]
    [InlineData("^yyy.MM.dd", 3)]
    public void ParseExact_OutputOfTheSameFormat_RestoresTheWrittenFields(string format, int fields)
    {
        // Arrange
        RocDateTime[] samples =
        [
            new RocDateTime(114, 12, 31, 23, 59, 59),
            new RocDateTime(113, 2, 29, 9, 5, 7),
            new RocDateTime(110, 10, 10),
            // 中文數字中間的 0 寫成「〇」：一百〇五、民國前九百〇九
            new RocDateTime(105, 10, 10, 10, 5, 0),
            new RocDateTime(-909, 9, 9),
            new RocDateTime(1, 1, 1),
            new RocDateTime(-1, 12, 31, 23, 59, 59),
            new RocDateTime(-4, 6, 9, 9, 5, 7),
            new RocDateTime(-999, 1, 1),
            new RocDateTime(999, 12, 31, 23, 59, 59),
        ];

        foreach (var sample in samples)
        {
            var expected = new RocDateTime(
                sample.Year,
                (fields >= 2) ? sample.Month : 1,
                (fields >= 3) ? sample.Day : 1,
                (fields >= 6) ? sample.Hour : 0,
                (fields >= 6) ? sample.Minute : 0,
                (fields >= 6) ? sample.Second : 0);

            // Act
            var text = sample.ToString(format);
            var value = RocDateTime.ParseExact(text, format);
            var parsed = RocDateTime.TryParseExact(text, format, out var tried);
            var parsedFromList = RocDateTime.TryParseExact(text, [format], out var triedFromList);

            // Assert
            Assert.True(expected == value, $"'{text}' (format {format}) read as {value:F}, expected {expected:F}");
            Assert.True(parsed);
            Assert.Equal(expected, tried);
            Assert.True(parsedFromList);
            Assert.Equal(expected, triedFromList);
        }
    }

    // 沒寫年的格式讀不出 RocDateTime
    [Theory]
    [InlineData(RocDateTimeFormats.ShortTime)]
    [InlineData(RocDateTimeFormats.LongTime)]
    [InlineData(RocDateTimeFormats.Time)]
    [InlineData(RocDateTimeFormats.Month)]
    [InlineData(RocDateTimeFormats.Day)]
    [InlineData(RocDateTimeFormats.Hour)]
    [InlineData(RocDateTimeFormats.Minute)]
    [InlineData(RocDateTimeFormats.Second)]
    [InlineData("time")]
    [InlineData("TIME")]
    [InlineData("MM")]
    [InlineData("MM/dd HH:mm")]
    public void ParseExact_OutputOfFormatWithoutYear_IsRejected(string format)
    {
        // Arrange
        var text = new RocDateTime(114, 12, 31, 23, 59, 59).ToString(format);

        // Act
        var error = Record.Exception(delegate
        {
            RocDateTime.ParseExact(text, format);
        });
        var parsed = RocDateTime.TryParseExact(text, format, out var value);

        // Assert
        Assert.IsType<FormatException>(error);
        Assert.False(parsed);
        Assert.Equal(default(RocDateTime), value);
    }

    [Theory]
    // 字面字元要完全相同，空白也是
    [InlineData("114-12-01", "yyy/MM/dd")]
    [InlineData("114x12x01", "yyy.MM.dd")]
    [InlineData("1141024", "yyy|MM|dd")]
    [InlineData("114", "yyy|MM|dd")]
    [InlineData("1141024", "yyy(MM)dd")]
    [InlineData(" 114/12/01", "d")]
    [InlineData("114/12/01  10:23:45", "f")]
    [InlineData("114年12月1日10時23分45秒", "G")]
    // MM、dd、HH、mm、ss 都是兩位數
    [InlineData("114/1/01", "yyy/MM/dd")]
    [InlineData("114/12/1", "yyy/MM/dd")]
    [InlineData("114/12/01 9:05:07", "f")]
    // 多出來的字
    [InlineData("114/12/01x", "yyy/MM/dd")]
    [InlineData("114/12/01\n", "d")]
    [InlineData("114/12/01 10:23:45", "d")]
    // 日期不存在或超出範圍
    [InlineData("114/02/30", "yyy/MM/dd")]
    [InlineData("114/13/01", "yyy/MM/dd")]
    [InlineData("114/12/01 24:00:00", "f")]
    [InlineData("114/12/01 10:60:00", "f")]
    [InlineData("000/01/01", "yyy/MM/dd")]
    [InlineData("^0/01/01", "d")]
    // 年最多三位數，數字只收半形
    [InlineData("2025/01/01", "yyy/MM/dd")]
    [InlineData("１１４/12/01", "yyy/MM/dd")]
    // 空字串
    [InlineData("", "d")]
    // 中文數字要照 ToString 的寫法
    [InlineData("一一四年", "年")]
    [InlineData("民國一百十四年", "民國年")]
    [InlineData("民國114年", "民國年")]
    [InlineData("民國一百一十年十月十日零時零分零秒", "民國日期時間")]
    // 民前的寫法跟著格式：數字格式用 ^，D 用「民前」
    [InlineData("民前4/06/09", "d")]
    [InlineData("^4年6月9日", "D")]
    // 同一個欄位寫兩次時要相同
    [InlineData("114一百一十三年12十二月01一日", "yyy年MM月dd日")]
    // 不是格式
    [InlineData("114", "Q")]
    [InlineData("114", "")]
    [InlineData("114", " ")]
    // 病態的格式讓比對逾時（每次呼叫約 1 秒），當成不相符，TryParseExact 不拋例外：60 個 1 加 !，30 個 yyy
    [InlineData(
        "111111111111111111111111111111111111111111111111111111111111!",
        "yyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyyy")]
    public void ParseExact_TextThatDoesNotMatchTheFormat_IsRejected(string input, string format)
    {
        // Act
        var error = Record.Exception(delegate
        {
            RocDateTime.ParseExact(input, format);
        });
        var listError = Record.Exception(delegate
        {
            RocDateTime.ParseExact(input, format, format);
        });
        var parsed = RocDateTime.TryParseExact(input, format, out var value);
        var parsedFromList = RocDateTime.TryParseExact(input, [format], out _);

        // Assert
        Assert.IsType<FormatException>(error);
        Assert.IsType<FormatException>(listError);
        Assert.False(parsed);
        Assert.False(parsedFromList);
        Assert.Equal(default(RocDateTime), value);
    }

    // 例外訊息指出原因：不是格式、格式沒寫到年，或字串與格式不符
    [Theory]
    [InlineData("114", "Q", "Unknown format 'Q'.")]
    [InlineData("114", " ", "Unknown format ' '.")]
    [InlineData("12", "MM", "Format 'MM' does not write a year")]
    [InlineData("114-12-01", "yyy/MM/dd", "Input string does not match the format 'yyy/MM/dd'.")]
    public void ParseExact_Failure_MessageNamesTheCause(string input, string format, string expected)
    {
        // Act
        var error = Record.Exception(delegate
        {
            RocDateTime.ParseExact(input, format);
        });

        // Assert
        Assert.StartsWith(expected, Assert.IsType<FormatException>(error).Message, StringComparison.Ordinal);
    }

    [Theory]
    // yyy 是 1 到 3 位數，ToString 寫的是 3 位
    [InlineData("114/12/01", "yyy/MM/dd", 114, 12, 1)]
    [InlineData("99/12/01", "yyy/MM/dd", 99, 12, 1)]
    [InlineData("001/01/01", "yyy/MM/dd", 1, 1, 1)]
    [InlineData("^4/06/09", "yyy/MM/dd", -4, 6, 9)]
    // 後面直接接數字時，年的位數依後面的欄位決定
    [InlineData("991201", "yyyMMdd", 99, 12, 1)]
    [InlineData("民前四年", RocDateTimeFormats.Year, -4, 1, 1)]
    [InlineData("民國前四年", RocDateTimeFormats.EraYear, -4, 1, 1)]
    // g 與 G 兩種寫法都收
    [InlineData("114/12/01", RocDateTimeFormats.ShortGeneral, 114, 12, 1)]
    [InlineData("114年12月1日", RocDateTimeFormats.LongGeneral, 114, 12, 1)]
    // 自訂格式裡的「年」「月」「日」是格式，要讀 114年10月24日 這類寫法用 D，月與日補不補零都收
    [InlineData("114年10月24日", RocDateTimeFormats.LongDate, 114, 10, 24)]
    [InlineData("114年03月05日", RocDateTimeFormats.LongDate, 114, 3, 5)]
    public void ParseExact_WrittenDate_ReturnsTheDate(string input, string format, int year, int month, int day)
    {
        // Act
        var value = RocDateTime.ParseExact(input, format);

        // Assert
        Assert.Equal(new RocDateTime(year, month, day), value);
    }

    [Theory]
    [InlineData(new[] { "yyyMMdd", "ddMMyyy" }, 101, 1, 1)]
    [InlineData(new[] { "ddMMyyy", "yyyMMdd" }, 101, 10, 10)]
    [InlineData(new[] { "yyy/MM/dd", "Q", "yyyMMdd" }, 101, 1, 1)]
    public void ParseExact_SeveralFormats_FirstMatchingFormatWins(string[] formats, int year, int month, int day)
    {
        // Act
        var value = RocDateTime.ParseExact("1010101", formats);
        var parsed = RocDateTime.TryParseExact("1010101", formats, out var tried);

        // Assert
        Assert.Equal(new RocDateTime(year, month, day), value);
        Assert.True(parsed);
        Assert.Equal(new RocDateTime(year, month, day), tried);
    }

    [Fact]
    public void ParseExact_NoFormatMatches_IsRejected()
    {
        // Arrange
        string[][] formatLists =
        [
            ["yyy/MM/dd", RocDateTimeFormats.ShortDate, RocDateTimeFormats.LongDate],
            [],
        ];

        foreach (var formats in formatLists)
        {
            // Act
            var error = Record.Exception(delegate
            {
                RocDateTime.ParseExact("114-12-01", formats);
            });
            var parsed = RocDateTime.TryParseExact("114-12-01", formats, out _);

            // Assert
            Assert.IsType<FormatException>(error);
            Assert.False(parsed);
        }
    }

    [Fact]
    public void ParseExact_NullArgument_ThrowsArgumentNullException()
    {
        // Act
        var nullText = Record.Exception(delegate
        {
            RocDateTime.ParseExact(null!, "d");
        });
        var nullFormat = Record.Exception(delegate
        {
            RocDateTime.ParseExact("114/12/01", (string)null!);
        });
        var nullFormats = Record.Exception(delegate
        {
            RocDateTime.ParseExact("114/12/01", (string[])null!);
        });
        var nullInFormats = Record.Exception(delegate
        {
            RocDateTime.ParseExact("114/12/01", "d", null!);
        });
        var tryNullFormat = Record.Exception(delegate
        {
            RocDateTime.TryParseExact("114/12/01", (string)null!, out _);
        });
        var tryNullFormats = Record.Exception(delegate
        {
            RocDateTime.TryParseExact("114/12/01", (string[])null!, out _);
        });
        var tryNullText = RocDateTime.TryParseExact(null, "d", out _);
        var tryNullTextFromList = RocDateTime.TryParseExact(null, ["d"], out _);

        // Assert
        Assert.Equal("s", Assert.IsType<ArgumentNullException>(nullText).ParamName);
        Assert.Equal("format", Assert.IsType<ArgumentNullException>(nullFormat).ParamName);
        Assert.Equal("formats", Assert.IsType<ArgumentNullException>(nullFormats).ParamName);
        Assert.Equal("formats", Assert.IsType<ArgumentNullException>(nullInFormats).ParamName);
        Assert.Equal("format", Assert.IsType<ArgumentNullException>(tryNullFormat).ParamName);
        Assert.Equal("formats", Assert.IsType<ArgumentNullException>(tryNullFormats).ParamName);
        Assert.False(tryNullText);
        Assert.False(tryNullTextFromList);
    }
}
