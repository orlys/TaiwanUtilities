namespace TaiwanUtilities;

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;


partial struct RocDateTime
#if NET7_0_OR_GREATER
    : IParsable<RocDateTime>,
    ISpanParsable<RocDateTime>
#endif
{

#if NET7_0_OR_GREATER
    // https://github.com/dotnet/runtime/issues/104212
    [GeneratedRegex(
        pattern: @"^(?<DATE>(民[國国]?)?(?<BEFORE_ERA>[前\-\^])?(?<YEAR>[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九][百佰]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]?[百佰]?[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[百佰]?[0０零〇]?[十拾]?[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])[年\/\-]?(?<MONTH>[1１壹一][十拾]?[0-2０１２零〇壹一貳贰二]|[0０零〇]?[十拾]?[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])[月\-\/]?(?<DAY>[3３參参三][十拾]?[0-1]|[1-2１２壹一貳贰二][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[十拾]?[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])([號号日])?)(?<TIME>(?<HOUR>[2２貳贰二][十拾]?[0-3０１２３零〇壹一貳贰二參参三]|[1１壹一][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])[時點点时\-\:]?((?<MINUTE>[1-5１２３４５壹一貳贰二參参三肆四伍五][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])[分\-\:]?)??((?<SECOND>[1-5１２３４５壹一貳贰二參参三肆四伍五][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])秒?)??)??$",
        options: RegexOptions.ExplicitCapture | RegexOptions.Compiled | RegexOptions.RightToLeft | RegexOptions.IgnoreCase | RegexOptions.Singleline,
        matchTimeoutMilliseconds: 1000)]
    private static partial Regex GetPattern();
#else
    private static Regex BuildPattern()
    {
        return new (
        pattern: @"^(?<DATE>(民[國国]?)?(?<BEFORE_ERA>[前\-\^])?(?<YEAR>[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九][百佰]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]?[百佰]?[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[百佰]?[0０零〇]?[十拾]?[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])[年\/\-]?(?<MONTH>[1１壹一][十拾]?[0-2０１２零〇壹一貳贰二]|[0０零〇]?[十拾]?[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])[月\-\/]?(?<DAY>[3３參参三][十拾]?[0-1]|[1-2１２壹一貳贰二][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[十拾]?[1-9１２３４５６７８９壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])([號号日])?)(?<TIME>(?<HOUR>[2２貳贰二][十拾]?[0-3０１２３零〇壹一貳贰二參参三]|[1１壹一][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])[時點点时\-\:]?((?<MINUTE>[1-5１２３４５壹一貳贰二參参三肆四伍五][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])[分\-\:]?)??((?<SECOND>[1-5１２３４５壹一貳贰二參参三肆四伍五][十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九]|[0０零〇]?[十拾]?[0-9０１２３４５６７８９零〇壹一貳贰二參参三肆四伍五陸陆六柒七捌八玖九])秒?)??)??$",
        options: RegexOptions.ExplicitCapture | RegexOptions.Compiled | RegexOptions.RightToLeft | RegexOptions.IgnoreCase | RegexOptions.Singleline,
            matchTimeout: TimeSpan.FromMilliseconds(1000));
    }
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static readonly Lazy<Regex> s_patternCache = new (BuildPattern);
    private static Regex GetPattern() => s_patternCache.Value;
#endif

    /// <summary>
    /// 解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>115/11/29</c>、<c>民國115年11月29日</c></param>
    /// <returns>解析出的值</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> 為 <see langword="null"/></exception>
    /// <exception cref="FormatException"><paramref name="s"/> 為空白、格式錯誤或日期不存在</exception>
    /// <remarks>
    /// 數字可以是半形、全形或中文數字。認得的寫法：
    /// <list type="bullet">
    /// <item><description>開頭可加「民國」；民前寫成「民前」「民國前」「前」、<c>^</c> 或 <c>-</c>。</description></item>
    /// <item><description>有分隔的日期：年 1–3 位、月與日 1–2 位，用「年」「月」「日」、<c>/</c> 或 <c>-</c> 分隔，可以混用或省略其中一個（<c>114年10-24</c>、<c>114/1024</c>）。</description></item>
    /// <item><description>緊湊日期：6 位數是 yyMMdd、7 位數是 yyyMMdd；直接接時間時，時寫兩位數再接分、秒，總位數偶數時日期取 6 位、奇數取 7 位（<c>11410241430</c>）；
    /// 時只有一位數時後面要接 <c>:</c>、<c>-</c>、「時」或「點」（<c>11410249:30</c>），或是 8 位數拆成 6 位日期不合法，改讀成 7 位日期加一位數的時（<c>11410249</c>）。
    /// 拆不出合法的月、日、時、分、秒就是格式錯誤。
    /// 少於 6 位數時月與日可以只有一位數（<c>11410</c> 是民國 11 年 4 月 10 日）。</description></item>
    /// <item><description>時間接在日期後面，可以直接相連或隔空白，緊湊日期後面也可以隔 <c>-</c>（<c>990101 9</c>、<c>1141024-1430</c>）；
    /// 時、分、秒用 <c>:</c>、<c>-</c>、「時」「點」「分」「秒」分隔或不分隔。</description></item>
    /// <item><description>空白比對前會去掉；緊湊日期後面的空白是日期與時間的分界，兩段中文數字之間的空白也會把它們分開。</description></item>
    /// </list>
    /// 西元日期是格式錯誤，看第一段數字判斷：
    /// <list type="bullet">
    /// <item><description>剛好四位數，年月日都用分隔寫開，不論年份（<c>1799-12-31</c>、<c>2100/01/01</c>、<c>1799 12 31</c>）：第一個分隔是 <c>/</c>、<c>-</c> 或「年」，
    /// 第二個是 <c>/</c>、<c>-</c> 或「月」；兩個都是空白時，第三段後面要是結尾或空白。</description></item>
    /// <item><description>剛好四位數、介於 1800–2099，後面接 <c>/</c>、<c>-</c>、「年」或空白（<c>2025/1024</c>）。</description></item>
    /// <item><description>8、10、12 或 14 位數，後面是結尾或空白，整段讀得成年份在 1800–2099 的 yyyyMMdd、yyyyMMddHH、yyyyMMddHHmm 或 yyyyMMddHHmmss（<c>20251024</c>）。</description></item>
    /// </list>
    /// 1800 年以前、2099 年以後的年份只用一個分隔或寫成 8 位數時不會被認成西元，照民國的寫法讀（<c>1799/1231</c> 是民國 179 年 9 月 1 日 2:31，<c>17010101</c> 是民國 17 年 1 月 1 日 1 時，<c>21001231</c> 是民國 210 年 1 月 23 日 1 時）。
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
        ' ', '\t',
        '/','-',':','^',
        '年','月','日','時','分','秒','民','國','前','国','点','时','号','點','號',
        '0','1','2','3','4','5','6','7','8','9',
        '０','１','２','３','４','５','６','７','８','９',
        '〇','一','二','三','四','五','六','七','八','九','十','百',
        '零','壹','貳','參','肆','伍','陸','柒','捌','玖','拾','佰',
                 '贰','参',         '陆'
    ]);

    private const string CHINESE_NUMERALS = "〇零一二三四五六七八九十百壹貳參肆伍陸柒捌玖拾佰贰参陆";

    // 把全形數字轉成半形，並把連續的中文數字整段換成阿拉伯數字（一百一十 → 110）
    private static string NormalizeNumerals(string text)
    {
        var builder = new System.Text.StringBuilder(text.Length);
        var index = 0;
        while (index < text.Length)
        {
            var character = text[index];
            if (character is >= '０' and <= '９')
            {
                builder.Append((char)('0' + (character - '０')));
                index++;
                continue;
            }

            if (CHINESE_NUMERALS.IndexOf(character) < 0)
            {
                builder.Append(character);
                index++;
                continue;
            }

            var start = index;
            while ((index < text.Length) && (CHINESE_NUMERALS.IndexOf(text[index]) >= 0))
            {
                index++;
            }

            var run = text.Substring(start, index - start);
            if (ChineseNumeric.TryParse(run, out var number))
            {
                builder.Append(((decimal)number).ToString("0", System.Globalization.CultureInfo.InvariantCulture));
            }
            else
            {
                // 不是合法的中文數字就保留原樣，交給後面的比對回報格式錯誤
                builder.Append(run);
            }
        }

        return builder.ToString();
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

        var text = str.ToString();
        // 先換數字再去空白；先去空白會把「二十四 十四」併成一段，換成 64
        var normalized = NormalizeNumerals(text).Trim();
        var expanded = ExpandCompactDate(normalized);

        // 原樣比對只留給含中文數字的寫法（二〇〇一〇一十四時 整段換不成阿拉伯數字）；緊湊日期照固定位數拆開，
        // 空白隔開的兩段中文數字原樣去掉空白會黏成一段（二 十四 → 二十四），這兩種只比對換過數字的字串
        var m = ((expanded == normalized) &&
                (text.IndexOfAny(CHINESE_NUMERALS.ToCharArray()) >= 0) &&
                !Regex.IsMatch(text, $"[{CHINESE_NUMERALS}]\\s+[{CHINESE_NUMERALS}]"))
            ? GetPattern().Match(Regex.Replace(text, @"\s", string.Empty))
            : Match.Empty;
        if (!m.Success && (expanded is not null))
        {
            // 原樣比對不到時，把全形數字與中文數字（一百一十、十二）換成阿拉伯數字再試一次；
            // ToString("日期")、ToString("民國日期") 的輸出就屬於這種寫法
            m = GetPattern().Match(Regex.Replace(expanded, @"\s", string.Empty));
        }

        if (!m.Success || IsGregorianDate(NormalizeNumerals(text)))
        {
            if (throwError)
            {
                // 無法識別的格式
                throw new FormatException("Invalid format");
            }
            return false;
        }


        var year = ParseNumeric(m, "YEAR", false, 0);
        var month = ParseNumeric(m, "MONTH", false, 1);
        var day = ParseNumeric(m, "DAY", false, 1);
        var hour = ParseNumeric(m, "HOUR", false, 0);
        var minute = ParseNumeric(m, "MINUTE", false, 0);
        var second = ParseNumeric(m, "SECOND", false, 0);

        var isBeforeEra = CanParse(m, "BEFORE_ERA");

        try
        {
            rocDateTime = new RocDateTime(isBeforeEra ? -year : year, month, day, hour, minute, second, 0);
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

        // 開頭是 6–13 位數的緊湊寫法照固定位數拆開，改寫成「年月日時:分:秒」再交給正規表示式；
        // 正規表示式自己拆會把月、日拆成一位數（17991231 → 民國 17 年 9 月 9 日 12:31）。
        // - 6 或 7 位數後面接空白或連字號：整段是日期（yyMMdd、yyyMMdd），分隔後面是時間（990101 9、1141024-1430）；
        // - 其餘：偶數位時前 6 位、奇數位時前 7 位是日期，剩下的是兩位數的時再接分、秒；
        //   時只有一位數時後面要接「-」「:」或「時」（11410249:30），這時改取另一種長度的日期；
        //   8 位數拆成 6 位日期不合法時，也可以讀成 7 位日期加一位數的時（11410249）。7 位數照舊是 yyyMMdd。
        // 拆不出合法的月、日、時、分、秒回傳 null；不是這種寫法原樣回傳
        static string? ExpandCompactDate(string text)
        {
            var match = Regex.Match(text, @"^(?<PREFIX>(民[國国]?)?[前\-\^]?)(?<DIGITS>[0-9]{6,13})(?<REST>.*)$", RegexOptions.Singleline);
            if (!match.Success)
            {
                return text;
            }

            var prefix = match.Groups["PREFIX"].Value;
            var digits = match.Groups["DIGITS"].Value;
            var rest = match.Groups["REST"].Value;
            var boundary = Regex.Match(rest, @"^(\s*-\s*|\s+)");
            if ((digits.Length <= 7) && boundary.Success)
            {
                return FormatDate(digits) is { } date ? prefix + date + rest.Substring(boundary.Length) : null;
            }

            // 後面接 /、年、日這類日期的字就不是緊湊寫法，交給正規表示式
            if (!Regex.IsMatch(rest, @"^([\s\-:時點点时]|$)"))
            {
                return text;
            }

            var timeFollows = Regex.IsMatch(rest, @"^[\-:時點点时]");
            foreach (var dateLength in (digits.Length % 2 == 0) ? new[] { 6, 7 } : new[] { 7, 6 })
            {
                var time = digits.Substring(Math.Min(dateLength, digits.Length));
                var hourLength = (time.Length % 2 == 0) ? 2 : 1;
                if ((dateLength > digits.Length) || (time.Length > 6) ||
                    ((hourLength == 1) && !timeFollows && !((dateLength == 7) && (time.Length == 1))))
                {
                    continue;
                }

                if ((FormatDate(digits.Substring(0, dateLength)) is { } date) && (FormatTime(time, hourLength) is { } clock))
                {
                    return prefix + date + clock + rest;
                }
            }

            return null;
        }

        // 時（一或兩位數）、分、秒改寫成「時:分:秒」；時超過 23 或分、秒超過 59 回傳 null
        static string? FormatTime(string digits, int hourLength)
        {
            var parts = new List<string>();
            for (var index = 0; index < digits.Length; index += (index == 0) ? hourLength : 2)
            {
                var part = digits.Substring(index, (index == 0) ? hourLength : 2);
                if (int.Parse(part, CultureInfo.InvariantCulture) > ((index == 0) ? 23 : 59))
                {
                    return null;
                }
                parts.Add(part);
            }

            return string.Join(":", parts);
        }

        // yyMMdd、yyyMMdd 改寫成「年月日」；月不在 1–12 或日不在 1–31 時回傳 null
        static string? FormatDate(string digits)
        {
            var yearLength = digits.Length - 4;
            var month = digits.Substring(yearLength, 2);
            var day = digits.Substring(yearLength + 2, 2);
            return (int.Parse(month, CultureInfo.InvariantCulture) is >= 1 and <= 12) &&
                (int.Parse(day, CultureInfo.InvariantCulture) is >= 1 and <= 31)
                ? $"{digits.Substring(0, yearLength)}年{month}月{day}日"
                : null;
        }

        static int ParseNumeric(Match match, string groupName, bool throwError, int defaultValue)
        {
            var str = match.Groups[groupName].Value;

            if (throwError)
            {
                return (int)ChineseNumeric.Parse(str);
            }

            if (ChineseNumeric.TryParse(str, out var result))
            {
                return (int)result;
            }
            return defaultValue;
        }

        static bool CanParse(Match m, string groupName)
        {
            return m.Groups[groupName].Success;
        }

        // 年份寫成四位數的是西元日期，正規表示式會把 2025-10-24 拆成民國 202 年、20251024 拆成民國 2 年，這裡先擋下。
        // text 保留空白，數字已換成半形阿拉伯數字；只看第一段數字。
        // shortcut: 1800 年以前、2099 年以後只用一個分隔或寫成緊湊的西元寫法不擋，往外放寬會擋到 1141/02、9901/01 這類民國寫法
        static bool IsGregorianDate(string text)
        {
            // 開頭恰好四位數、年月日都用分隔寫開（1799-12-31、2100/01/01、1799 12 31）不論年份都是西元；
            // 只有一個分隔的 9901/01、1141/02 是民國年直接接月份。全用空白分隔時第三段後面要是結尾或空白，否則 9901 01 14:30 的時也會被當成日
            if (Regex.IsMatch(text, @"^[^0-9]*[0-9]{4}([\/\-.年][0-9]{1,2}[\/\-.月][0-9]{1,2}(?![0-9])|\s+[0-9]{1,2}\s+[0-9]{1,2}(?!\S))"))
            {
                return true;
            }

            var start = 0;
            while ((start < text.Length) && (text[start] is not (>= '0' and <= '9')))
            {
                start++;
            }

            var end = start;
            while ((end < text.Length) && (text[end] is >= '0' and <= '9'))
            {
                end++;
            }

            var run = text.Substring(start, end - start);
            var next = (end < text.Length) ? text[end] : (char?)null;

            // 恰好四位數、介於 1800–2099，後面接日期分隔或空白（2025-10-24、2025/1024、2025 10 24）；
            // 範圍外的四位數（9901/01、1141/02）是民國年直接接月份，照民國年解析
            if (run.Length == 4)
            {
                return ((next is '/' or '-' or '.' or '年') || ((next is { } separator) && char.IsWhiteSpace(separator))) &&
                    (int.Parse(run, CultureInfo.InvariantCulture) is >= 1800 and <= 2099);
            }

            // 8、10、12 或 14 位數，後面是結尾或空白，整段讀得成 yyyyMMdd、yyyyMMddHH、yyyyMMddHHmm 或 yyyyMMddHHmmss，年份在 1800–2099。
            // 民國 18–20 年的 yyMMdd 直接接時間（20010114）也湊得成西元日期，這時當成西元
            if ((run.Length is not (8 or 10 or 12 or 14)) || ((next is { } after) && !char.IsWhiteSpace(after)))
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