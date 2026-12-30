namespace TaiwanUtilities;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

using DateParts = (int Year, int Month, int Day);
using DateTimeParts = (int Year, int Month, int Day, int Hour, int Minute, int Second);
using TimeParts = (int Hour, int Minute, int Second);


partial struct RocDateTime
#if NET7_0_OR_GREATER
    : IParsable<RocDateTime>,
    ISpanParsable<RocDateTime>
#endif
{

    /// <summary>
    /// 解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>115/11/29</c>、<c>民國115年11月29日</c></param>
    /// <returns>解析出的值</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> 為 <see langword="null"/></exception>
    /// <exception cref="FormatException"><paramref name="s"/> 為空白、格式錯誤或日期不存在</exception>
    /// <remarks>
    /// 數字可以是半形、全形或中文數字。每段中文數字各自換算，中間隔空白就是兩段（<c>二十 九</c> 是 20 與 9）。
    /// 認得的寫法如下，其他寫法都是格式錯誤：
    /// <list type="bullet">
    /// <item><description>開頭可加「民國」；民前寫成「民前」「民國前」「前」、<c>^</c> 或 <c>-</c>，後面可以隔空白（<c>^0040609</c>）。</description></item>
    /// <item><description>有分隔的日期：年 1–3 位、月與日 1–2 位，分隔是 <c>/</c>、<c>-</c>、<c>.</c> 或空白，兩個分隔可以不同，符號前後可以有空白（<c>114.10.24</c>、<c>99 12 1</c>）。</description></item>
    /// <item><description>年月日標記：「日」可以省略或寫成「號」，標記前後可以有空白（<c>114年10月24日</c>）。標記不能與 <c>/</c>、<c>-</c>、<c>.</c> 或當分隔的空白混用（<c>114.10.24日</c>、<c>114 10 24日</c> 是格式錯誤）。</description></item>
    /// <item><description>補零的緊湊日期：年不為 00、月在 01–12、日在 01–31 的 6 位數是 yyMMdd，7 位數是 yyyMMdd（<c>990101</c>、<c>1141024</c>）；日期不存在是格式錯誤，不會改用別的拆法（<c>791131</c>）。</description></item>
    /// <item><description>沒補零的緊湊日期：5 位數，或年、月、日不像 yyMMdd 的 6 位數。試遍年 1–3 位、月與日 1–2 位的拆法，只有一種拆法的年不為 0、月在 1–12、日在 1–31 才收，那一種的日期不存在也是格式錯誤
    /// （<c>99120</c> 是民國 99 年 1 月 20 日，<c>114325</c> 是 114 年 3 月 25 日，<c>001011</c> 的年 00 不算，是民國 1 年 1 月 1 日；<c>114102</c> 可以是 114/1/02 或 114/10/2，<c>34229</c> 可以是 34/2/29 或 342/2/9，都是格式錯誤）。
    /// 5 位數也讀得成年月 yyyMM（年 1–999、月 01–12）時是格式錯誤（<c>11410</c> 可以是民國 114 年 10 月）。</description></item>
    /// <item><description>補零的日期直接接時間：8 到 13 位數，偶數位時日期取 6 位、奇數取 7 位，剩下的是 HH、HHmm 或 HHmmss（<c>11410241430</c>）。</description></item>
    /// <item><description>7 到 9 位數直接接「時」「點」或 <c>:</c>：是補零的日期（6 或 7 位數）加一或兩位數的時，只有一種拆法的年不為 0、月在 1–12、日在 1–31、時在 0–23 才收，那一種的日期不存在也是格式錯誤（<c>9901019時</c>、<c>11410249:30</c>、<c>00101010時</c> 是民國 1 年 1 月 1 日 0 時；<c>03102310時</c> 也可以是 31/02/31 0 時，是格式錯誤）。
    /// <c>99010114時</c> 可以是 99/01/01 14 時或 990/10/11 4 時，是格式錯誤；不接「時」的 <c>99010114</c> 是 99/01/01 14 時。</description></item>
    /// <item><description>時間接在空白後面；「日」後面可以直接相連；緊湊日期後面也可以隔一個 <c>-</c>，只有 <c>-</c> 沒有時間也可以。
    /// 寫法是 <c>H:mm[:ss]</c>，「H時」或「H點」再接可有可無的「mm分」與「ss秒」（省略「分」時後面不能再接秒），或純數字 H、HH、HHmm、HHmmss
    /// （<c>114/10/24 14:30</c>、<c>114年10月24日14時30分</c>、<c>1141024-1430</c>、<c>990101 9</c>）。時間後面不能再接別的字。
    /// 7 位數隔 <c>-</c> 接一或兩位數，而前 6 位也是日期時，也讀得成 6 位日期加一位數的時、<c>-</c> 後面是分，是格式錯誤（<c>9901019-15</c>）。</description></item>
    /// <item><description>時 0–23、分與秒 0–59，日期要存在；超出範圍是格式錯誤，不會改用別的拆法（<c>114/10/32</c>）。</description></item>
    /// </list>
    /// 西元日期是格式錯誤，看第一段數字判斷：
    /// <list type="bullet">
    /// <item><description>剛好四位數，後面接分隔、空白或「年」，不論年份；民國年最多三位數（<c>2025/10/24</c>、<c>9901-01</c>）。</description></item>
    /// <item><description>8、10、12 或 14 位數，後面是結尾或空白，整段讀得成年份在 1800–2099 的 yyyyMMdd、yyyyMMddHH、yyyyMMddHHmm 或 yyyyMMddHHmmss（<c>20251024</c>）。</description></item>
    /// <item><description>讀不成合法 yyMMdd 的 6 位數，前 4 位是 1800–2099、後 2 位是 01–12，是西元年月（<c>202510</c>）；<c>200101</c> 讀得成 yyMMdd，仍是民國 20 年 1 月 1 日。</description></item>
    /// </list>
    /// 1800 年以前、2099 年以後的西元日期寫成 8 位數，剛好讀得成 6 位日期加兩位數的時，會照民國的寫法讀（<c>17010101</c> 是民國 17 年 1 月 1 日 1 時）。
    /// </remarks>
    public static RocDateTime Parse(string s)
    {
        Guard.ThrowIfNull(s);
        if (string.IsNullOrWhiteSpace(s))
        {
            // 空白字串屬於格式錯誤，與 ChineseNumeric／ChineseCurrency 一致
            throw new FormatException("Input string is empty or whitespace.");
        }
        _ = ParseCore(s, true, out var rocDateTime);
        return rocDateTime;
    }

    /// <summary>
    /// 解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>115/11/29</c>、<c>民國115年11月29日</c></param>
    /// <param name="formatProvider">未使用，不影響解析結果</param>
    /// <returns>解析出的值</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> 為 <see langword="null"/></exception>
    /// <exception cref="FormatException"><paramref name="s"/> 為空白、格式錯誤或日期不存在</exception>
    public static RocDateTime Parse(string s, IFormatProvider? formatProvider)
    {
        Guard.ThrowIfNull(s);
        if (string.IsNullOrWhiteSpace(s))
        {
            // 空白字串屬於格式錯誤，與 ChineseNumeric／ChineseCurrency 一致
            throw new FormatException("Input string is empty or whitespace.");
        }
        _ = ParseCore(s, true, out var rocDateTime);
        return rocDateTime;
    }

    /// <summary>
    /// 嘗試解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>115/11/29</c>、<c>民國115年11月29日</c></param>
    /// <param name="rocDateTime">解析出的值；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse([NotNullWhen(true)] string? s, out RocDateTime rocDateTime)
    {
        return ParseCore(s, false, out rocDateTime);
    }
    /// <summary>
    /// 嘗試解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>115/11/29</c>、<c>民國115年11月29日</c></param>
    /// <param name="formatProvider">未使用，不影響解析結果</param>
    /// <param name="rocDateTime">解析出的值；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse([NotNullWhen(true)] string? s, IFormatProvider? formatProvider, out RocDateTime rocDateTime)
    {
        return ParseCore(s, false, out rocDateTime);
    }


    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private readonly static ISet<char> s_validCharacters = FrozenSet.ToFrozenSet([
        ' ', '\t', '\u3000',
        '/','-','.',':','^',
        '／','－','．','：',
        '年','月','日','時','分','秒','民','國','前','国','点','时','号','點','號',
        '0','1','2','3','4','5','6','7','8','9',
        '０','１','２','３','４','５','６','７','８','９',
        '〇','一','二','三','四','五','六','七','八','九','十','百',
        '零','壹','貳','參','肆','伍','陸','柒','捌','玖','拾','佰',
                 '贰','参',         '陆'
    ]);

    // 正規化之後字串裡的記號
    private enum Token
    {
        End,
        Digit,
        Whitespace,
        Separator,
        Hyphen,
        Colon,
        YearMarker,
        MonthMarker,
        DayMarker,
        HourMarker,
        MinuteMarker,
        SecondMarker,
        Other,
    }

    private static bool EnsureNoInvalidCharacter(ReadOnlySpan<char> s, out int index)
    {
        for (index = 0; index < s.Length; index++)
        {
            var current = s[index];
            if (!s_validCharacters.Contains(current))
            {
                return false;
            }
        }
        return true;
    }

    private static bool ParseCore(
        string? str,
        bool throwError,
        out RocDateTime rocDateTime,
        [CallerArgumentExpression(nameof(str))] string? paramName = default)
    {
        return ParseCore(
            str.AsSpan(),
            throwError,
            out rocDateTime,
            paramName);
    }

    private static bool ParseCore(
        ReadOnlySpan<char> str,
        bool throwError,
        out RocDateTime rocDateTime,
        [CallerArgumentExpression(nameof(str))] string? paramName = default)
    {
        rocDateTime = default;

        if (str.IsEmpty || str.IsWhiteSpace())
        {
            if (throwError)
            {
                // 空白屬於格式錯誤；string 與 span 兩種多載一致
                throw new FormatException("Input string is empty or whitespace.");
            }
            return false;
        }


        if (!EnsureNoInvalidCharacter(str, out var index))
        {
            if (throwError)
            {
                // 無法識別的字元
                throw new FormatException($"Invalid character '{str[index]}' at index {index}");
            }
            return false;
        }

        if ((Normalize(str) is not { } text) || (ReadDateTime(text) is not { } parts))
        {
            if (throwError)
            {
                // 無法識別的格式
                throw new FormatException("Invalid format");
            }
            return false;
        }

        try
        {
            rocDateTime = new RocDateTime(parts.Year, parts.Month, parts.Day, parts.Hour, parts.Minute, parts.Second, 0);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            // 格式合法但日期不存在（例：民國 88 年 2 月 29 日），TryParse 不該拋例外
            if (throwError)
            {
                throw new FormatException("Invalid date", ex);
            }
            return false;
        }

        return true;
    }

    // 去掉頭尾空白，全形數字與全形的 ／－．：、全形空白換成半形，每段中文數字各自換成阿拉伯數字，中間的空白照留（二十 九 → 20 9）。
    // 有一段中文數字換不成數字時回傳 null
    private static string? Normalize(ReadOnlySpan<char> input)
    {
        const string CHINESE_NUMERALS = "〇零一二三四五六七八九十百壹貳參肆伍陸柒捌玖拾佰贰参陆";
        const string CHINESE_UNITS = "十百拾佰";
        const string FULL_WIDTH = "０１２３４５６７８９／－．：\u3000";
        const string HALF_WIDTH = "0123456789/-.: ";

        var text = input.Trim(" \t\u3000".AsSpan());
        var builder = new StringBuilder(text.Length);
        var index = 0;
        while (index < text.Length)
        {
            if (CHINESE_NUMERALS.IndexOf(text[index]) < 0)
            {
                var fullWidth = FULL_WIDTH.IndexOf(text[index]);
                builder.Append((fullWidth >= 0) ? HALF_WIDTH[fullWidth] : text[index]);
                index++;
                continue;
            }

            var start = index;
            while ((index < text.Length) && (CHINESE_NUMERALS.IndexOf(text[index]) >= 0))
            {
                index++;
            }

            var run = text.Slice(start, index - start);
            if (!ChineseNumeric.TryParse(run, out var number))
            {
                // 不是合法的中文數字
                return null;
            }

            // 沒有十、百的寫法一個字是一位數，〇九 要留下開頭的 0
            var digits = ((decimal)number).ToString("0", CultureInfo.InvariantCulture);
            builder.Append((run.IndexOfAny(CHINESE_UNITS.AsSpan()) < 0) ? digits.PadLeft(run.Length, '0') : digits);
        }

        return builder.ToString();
    }

    // 依語法讀整個字串，回傳年（民前為負）、月、日、時、分、秒；讀不通、讀完還有剩，或有兩種以上讀法都回傳 null。
    // 範圍（時 0–23、日期存在）由建構式檢查，超出範圍不改用別的拆法
    private static DateTimeParts? ReadDateTime(string text)
    {
        var position = 0;
        var sign = ReadEra(text, ref position);
        _ = SkipWhitespace(text, ref position);
        var run = ReadDigits(text, ref position);
        var next = PeekToken(text, position);
        if ((run.Length == 0) || IsGregorianDate(run, next))
        {
            // 開頭不是數字，或是西元日期
            return null;
        }

        // 第一段數字的位數與後面接的記號決定是哪一種寫法
        var parts = (run.Length, next) switch
        {
            (<= 3, Token.Separator or Token.Hyphen or Token.Whitespace or Token.YearMarker)
                => ReadSeparatedDate(text, ref position, sign, run),
            (>= 5 and <= 7, Token.End or Token.Whitespace or Token.Hyphen)
                => ReadCompactDate(text, ref position, sign, run),
            (>= 7 and <= 9, Token.HourMarker or Token.Colon)
                => ReadCompactDateWithHour(text, ref position, sign, run),
            (>= 8 and <= 13, Token.End)
                => ReadCompactDateTime(sign, run),
            _ => null,
        };
        return (position == text.Length) ? parts : null;
    }

    // 開頭的「民國」「民前」「民國前」「前」、^ 或 -，照舊也認「民国」與單獨的「民」；民前回傳 -1，其他回傳 1
    private static int ReadEra(string text, ref int position)
    {
        if (PeekCharacter(text, position) is '民')
        {
            position++;
            if (PeekCharacter(text, position) is '國' or '国')
            {
                position++;
            }
        }

        if (PeekCharacter(text, position) is not ('前' or '^' or '-'))
        {
            return 1;
        }

        position++;
        return -1;
    }

    // G1：剛好四位數，後面接分隔、空白或「年」，不論年份（民國年最多三位數）。
    // G2：8、10、12 或 14 位數，後面是結尾或空白，整段讀得成年份在 1800–2099 的 yyyyMMdd[HH[mm[ss]]]；
    // 民國 18–20 年的 yyMMdd 直接接時間（20010114）也湊得成西元日期，這時當成西元。
    // G3：讀不成合法 yyMMdd 的 6 位數，前 4 位是 1800–2099、後 2 位是 01–12，是西元年月（202510）
    private static bool IsGregorianDate(string run, Token next)
    {
        if (run.Length == 4)
        {
            return next is Token.Separator or Token.Hyphen or Token.Whitespace or Token.YearMarker;
        }

        if (run.Length == 6)
        {
            return !IsValidDate(SplitDate(run, 6, 1, 2, 2)) &&
                (ToNumber(run, 0, 4) is >= 1800 and <= 2099) &&
                (ToNumber(run, 4, 2) is >= 1 and <= 12);
        }

        if ((run.Length is not (8 or 10 or 12 or 14)) || (next is not (Token.End or Token.Whitespace)))
        {
            return false;
        }

        return DateTime.TryParseExact(
                run,
                ["yyyyMMdd", "yyyyMMddHH", "yyyyMMddHHmm", "yyyyMMddHHmmss"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date) &&
            (date.Year is >= 1800 and <= 2099);
    }

    // 有分隔的日期：年 s 月 s 日，s 是 /、-、. 或空白；或是年月日標記的寫法
    private static DateTimeParts? ReadSeparatedDate(string text, ref int position, int sign, string year)
    {
        if (AcceptMarker(text, ref position, Token.YearMarker))
        {
            return ReadMarkedDate(text, ref position, sign, year);
        }

        if (!ReadDateSeparator(text, ref position) ||
            (ReadDigits(text, ref position) is not { Length: 1 or 2 } month) ||
            !ReadDateSeparator(text, ref position) ||
            (ReadDigits(text, ref position) is not { Length: 1 or 2 } day) ||
            (ReadTime(text, ref position, true) is not { } time))
        {
            return null;
        }

        return Combine((sign * ToNumber(year)), ToNumber(month), ToNumber(day), time);
    }

    // 年月日標記（「年」已經讀過）：「日」可以省略或寫成「號」；有「日」時時間可以直接接在後面，沒有時要隔空白
    private static DateTimeParts? ReadMarkedDate(string text, ref int position, int sign, string year)
    {
        if ((ReadDigits(text, ref position) is not { Length: 1 or 2 } month) ||
            !AcceptMarker(text, ref position, Token.MonthMarker) ||
            (ReadDigits(text, ref position) is not { Length: 1 or 2 } day))
        {
            return null;
        }

        var dayMarker = AcceptMarker(text, ref position, Token.DayMarker);
        if (ReadTime(text, ref position, !dayMarker) is not { } time)
        {
            return null;
        }

        return Combine((sign * ToNumber(year)), ToNumber(month), ToNumber(day), time);
    }

    // 5 到 7 位數的緊湊日期；後面可以隔空白接時間，或隔一個 - 接時間（- 後面也可以什麼都沒有）
    private static DateTimeParts? ReadCompactDate(string text, ref int position, int sign, string run)
    {
        if (ReadCompactDigits(run, sign) is not { } date)
        {
            return null;
        }

        var hyphen = Accept(text, ref position, Token.Hyphen);
        var timeStart = position;
        if (ReadTime(text, ref position, !hyphen) is not { } time)
        {
            return null;
        }

        if (hyphen &&
            (run.Length == 7) &&
            ((position - timeStart) is 1 or 2) &&
            (PeekToken(text, position - 1) is Token.Digit) &&
            IsValidDate(SplitDate(run, 6, sign, 2, 2)))
        {
            // 9901019-15 也讀得成 6 位日期加一位數的時、- 後面是分（099/01/01 09:15），有兩種讀法
            return null;
        }

        return Combine(date.Year, date.Month, date.Day, time);
    }

    // 7 位數是 yyyMMdd；6 位數格式像 yyMMdd 就讀成 yyMMdd。5 位數與格式不像 yyMMdd 的 6 位數，
    // 試遍年 1–3 位、月與日 1–2 位的拆法，只有一種格式合法才收；日期存不存在由建構式檢查，不改用別的拆法
    private static DateParts? ReadCompactDigits(string run, int sign)
    {
        if (run.Length is 6 or 7)
        {
            var padded = SplitDate(run, run.Length, sign, run.Length - 4, 2);
            if ((run.Length == 7) || IsWellFormedDate(padded))
            {
                return padded;
            }
        }

        if ((run.Length == 5) && (ToNumber(run, 0, 3) >= 1) && (ToNumber(run, 3, 2) is >= 1 and <= 12))
        {
            // 也讀得成年月 yyyMM（11410 可以是民國 114 年 10 月）
            return null;
        }

        var found = default(DateParts?);
        for (var yearLength = 1; yearLength <= 3; yearLength++)
        {
            for (var monthLength = 1; monthLength <= 2; monthLength++)
            {
                if (((run.Length - yearLength - monthLength) is < 1 or > 2) ||
                    !IsWellFormedDate(SplitDate(run, run.Length, sign, yearLength, monthLength)))
                {
                    continue;
                }

                if (found is not null)
                {
                    // 有兩種以上合法的拆法
                    return null;
                }
                found = SplitDate(run, run.Length, sign, yearLength, monthLength);
            }
        }

        return found;
    }

    // 7 到 9 位數直接接「時」「點」或「:」：補零的日期（6 或 7 位數）加一或兩位數的時，只有一種拆法格式合法才收；
    // 日期存不存在由建構式檢查，不存在的日期也算一種讀法
    private static DateTimeParts? ReadCompactDateWithHour(string text, ref int position, int sign, string run)
    {
        var found = default((DateParts Date, int Hour)?);
        for (var dateLength = 6; dateLength <= 7; dateLength++)
        {
            var hourLength = run.Length - dateLength;
            if ((hourLength is < 1 or > 2) ||
                !IsWellFormedDate(SplitDate(run, dateLength, sign, dateLength - 4, 2)) ||
                (ToNumber(run, dateLength, hourLength) > 23))
            {
                continue;
            }

            if (found is not null)
            {
                // 有兩種以上合法的拆法
                return null;
            }
            found = (SplitDate(run, dateLength, sign, dateLength - 4, 2), ToNumber(run, dateLength, hourLength));
        }

        if (found is not { } reading)
        {
            return null;
        }

        var time = Accept(text, ref position, Token.Colon)
            ? ReadAfterColon(text, ref position, reading.Hour)
            : ReadAfterHourMarker(text, ref position, reading.Hour);
        return (time is { } clock) ? Combine(reading.Date.Year, reading.Date.Month, reading.Date.Day, clock) : null;
    }

    // 8 到 13 位數：偶數位時日期取 6 位、奇數取 7 位，剩下的 2、4、6 位數是 HH、HHmm、HHmmss
    private static DateTimeParts ReadCompactDateTime(int sign, string run)
    {
        var dateLength = ((run.Length % 2) == 0) ? 6 : 7;
        var timeLength = run.Length - dateLength;
        var date = SplitDate(run, dateLength, sign, dateLength - 4, 2);
        return (
            date.Year,
            date.Month,
            date.Day,
            ToNumber(run, dateLength, 2),
            (timeLength >= 4) ? ToNumber(run, dateLength + 2, 2) : 0,
            (timeLength >= 6) ? ToNumber(run, dateLength + 4, 2) : 0);
    }

    // 日期後面可有可無的時間，whitespaceFirst 時要先隔空白：H:mm[:ss]、H時[mm[分[ss[秒]]]]，或純數字 H、HH、HHmm、HHmmss
    private static TimeParts? ReadTime(string text, ref int position, bool whitespaceFirst)
    {
        if (position == text.Length)
        {
            return (0, 0, 0);
        }

        if (whitespaceFirst && !SkipWhitespace(text, ref position))
        {
            // 時間前面要有空白
            return null;
        }

        var digits = ReadDigits(text, ref position);
        if ((digits.Length is 1 or 2) && Accept(text, ref position, Token.Colon))
        {
            return ReadAfterColon(text, ref position, ToNumber(digits));
        }

        if ((digits.Length is 1 or 2) && (PeekToken(text, position) is Token.HourMarker or Token.Whitespace))
        {
            return ReadAfterHourMarker(text, ref position, ToNumber(digits));
        }

        return digits.Length switch
        {
            1 or 2 => (ToNumber(digits), 0, 0),
            4 => (ToNumber(digits, 0, 2), ToNumber(digits, 2, 2), 0),
            6 => (ToNumber(digits, 0, 2), ToNumber(digits, 2, 2), ToNumber(digits, 4, 2)),
            _ => null,
        };
    }

    // 「H:」後面的 mm[:ss]，分、秒都是兩位數
    private static TimeParts? ReadAfterColon(string text, ref int position, int hour)
    {
        if (ReadDigits(text, ref position) is not { Length: 2 } minute)
        {
            return null;
        }

        if (!Accept(text, ref position, Token.Colon))
        {
            return (hour, ToNumber(minute), 0);
        }

        return (ReadDigits(text, ref position) is { Length: 2 } second) ? (hour, ToNumber(minute), ToNumber(second)) : null;
    }

    // 「H時」「H點」與後面可有可無的 mm[分[ss[秒]]]，各一或兩位數；省略「分」時後面不能再接秒
    private static TimeParts? ReadAfterHourMarker(string text, ref int position, int hour)
    {
        if (!AcceptMarker(text, ref position, Token.HourMarker))
        {
            return null;
        }

        var minute = ReadDigits(text, ref position);
        if (minute.Length is 0 or > 2)
        {
            return (minute.Length == 0) ? (hour, 0, 0) : null;
        }

        if (!AcceptMarker(text, ref position, Token.MinuteMarker))
        {
            return (hour, ToNumber(minute), 0);
        }

        var second = ReadDigits(text, ref position);
        if (second.Length is 0 or > 2)
        {
            return (second.Length == 0) ? (hour, ToNumber(minute), 0) : null;
        }

        _ = AcceptMarker(text, ref position, Token.SecondMarker);
        return (hour, ToNumber(minute), ToNumber(second));
    }

    // 日期的分隔：/、-、. 或空白，符號前後可以有空白
    private static bool ReadDateSeparator(string text, ref int position)
    {
        var whitespace = SkipWhitespace(text, ref position);
        if (!Accept(text, ref position, Token.Separator) && !Accept(text, ref position, Token.Hyphen))
        {
            return whitespace;
        }

        _ = SkipWhitespace(text, ref position);
        return true;
    }

    // 年月日時分秒的標記，前後的空白不算；沒有這個標記時位置不動
    private static bool AcceptMarker(string text, ref int position, Token marker)
    {
        var start = position;
        _ = SkipWhitespace(text, ref position);
        if (!Accept(text, ref position, marker))
        {
            position = start;
            return false;
        }

        _ = SkipWhitespace(text, ref position);
        return true;
    }

    private static bool Accept(string text, ref int position, Token token)
    {
        if (PeekToken(text, position) != token)
        {
            return false;
        }

        position++;
        return true;
    }

    private static bool SkipWhitespace(string text, ref int position)
    {
        var start = position;
        while (PeekToken(text, position) is Token.Whitespace)
        {
            position++;
        }
        return position > start;
    }

    private static string ReadDigits(string text, ref int position)
    {
        var start = position;
        while (PeekToken(text, position) is Token.Digit)
        {
            position++;
        }
        return text.Substring(start, position - start);
    }

    private static Token PeekToken(string text, int position)
    {
        return PeekCharacter(text, position) switch
        {
            '\0' => Token.End,
            >= '0' and <= '9' => Token.Digit,
            ' ' or '\t' => Token.Whitespace,
            '/' or '.' => Token.Separator,
            '-' => Token.Hyphen,
            ':' => Token.Colon,
            '年' => Token.YearMarker,
            '月' => Token.MonthMarker,
            '日' or '號' or '号' => Token.DayMarker,
            '時' or '點' or '时' or '点' => Token.HourMarker,
            '分' => Token.MinuteMarker,
            '秒' => Token.SecondMarker,
            _ => Token.Other,
        };
    }

    private static char PeekCharacter(string text, int position)
    {
        return (position < text.Length) ? text[position] : '\0';
    }

    // digits 前 dateLength 位拆成年、月、日（年取 yearLength 位、月取 monthLength 位，其餘是日）
    private static DateParts SplitDate(string digits, int dateLength, int sign, int yearLength, int monthLength)
    {
        return (
            sign * ToNumber(digits, 0, yearLength),
            ToNumber(digits, yearLength, monthLength),
            ToNumber(digits, yearLength + monthLength, dateLength - yearLength - monthLength));
    }

    // 格式合法：民國年不為 0、介於 -999–999，月 1–12，日 1–31
    private static bool IsWellFormedDate(DateParts date)
    {
        return (date.Year is >= -999 and <= 999 and not 0) && (date.Month is >= 1 and <= 12) && (date.Day is >= 1 and <= 31);
    }

    // 格式合法，而且日不超過該月天數
    private static bool IsValidDate(DateParts date)
    {
        return IsWellFormedDate(date) && (date.Day <= DateTime.DaysInMonth(YearConversion.MinguoToEra(date.Year), date.Month));
    }

    private static DateTimeParts Combine(int year, int month, int day, TimeParts time)
    {
        return (year, month, day, time.Hour, time.Minute, time.Second);
    }

    private static int ToNumber(string digits)
    {
        return ToNumber(digits, 0, digits.Length);
    }

    private static int ToNumber(string digits, int start, int length)
    {
        var value = 0;
        for (var index = start; index < (start + length); index++)
        {
            value = (value * 10) + (digits[index] - '0');
        }
        return value;
    }

    /// <summary>
    /// 解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>115/11/29</c>、<c>民國115年11月29日</c></param>
    /// <returns>解析出的值</returns>
    /// <exception cref="FormatException"><paramref name="s"/> 為空白、格式錯誤或日期不存在</exception>
    public static RocDateTime Parse(ReadOnlySpan<char> s)
    {
        _ = ParseCore(s, true, out var rocDateTime);
        return rocDateTime;
    }
    /// <summary>
    /// 解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>115/11/29</c>、<c>民國115年11月29日</c></param>
    /// <param name="provider">未使用，不影響解析結果</param>
    /// <returns>解析出的值</returns>
    /// <exception cref="FormatException"><paramref name="s"/> 為空白、格式錯誤或日期不存在</exception>
    public static RocDateTime Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        _ = ParseCore(s, true, out var rocDateTime);
        return rocDateTime;
    }

    /// <summary>
    /// 嘗試解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>115/11/29</c>、<c>民國115年11月29日</c></param>
    /// <param name="result">解析出的值；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse(ReadOnlySpan<char> s, out RocDateTime result)
    {
        return ParseCore(s, false, out result);
    }
    /// <summary>
    /// 嘗試解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>115/11/29</c>、<c>民國115年11月29日</c></param>
    /// <param name="provider">未使用，不影響解析結果</param>
    /// <param name="result">解析出的值；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out RocDateTime result)
    {
        return ParseCore(s, false, out result);
    }
}