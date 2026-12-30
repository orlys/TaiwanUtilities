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
    /// 年份寫成四位數的西元日期（如 <c>2025-10-24</c>、<c>2025/10/24</c>、<c>20251024</c>）視為格式錯誤，不會被當成民國年。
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

    // 把全形數字轉成半形，並把連續的中文數字整段換成阿拉伯數字（一百一十 → 110）
    private static string NormalizeNumerals(string text)
    {
        const string CHINESE_NUMERALS = "〇零一二三四五六七八九十百壹貳參肆伍陸柒捌玖拾佰贰参陆";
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

        // 移除空白
        var emptyRemoved = Regex.Replace(str.ToString(), @"\s", string.Empty);
        var normalized = NormalizeNumerals(emptyRemoved);

        var m = GetPattern().Match(emptyRemoved);
        if (!m.Success)
        {
            // 原樣比對不到時，把全形數字與中文數字（一百一十、十二）換成阿拉伯數字再試一次；
            // ToString("日期")、ToString("民國日期") 的輸出就屬於這種寫法
            m = GetPattern().Match(normalized);
        }

        if (!m.Success || IsGregorianDate(normalized, NormalizeNumerals(str.ToString().Trim())))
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
        // withoutSpaces 去掉了空白，withSpaces 保留空白；兩者的數字都已換成半形阿拉伯數字
        static bool IsGregorianDate(string withoutSpaces, string withSpaces)
        {
            // 恰好四位數的年份再接分隔，後面是月與日（2025-10-24）或四位數的月日（2025/1024）；
            // 不寫成四位以上，否則 99010114-30-05、1141024-1430 這類用連字號隔開時間的民國寫法也會被擋
            if (Regex.IsMatch(withoutSpaces, @"^[0-9]{4}[年\/\-]([0-9]{1,2}[月\/\-][0-9]|[0-9]{4}(?![0-9]))"))
            {
                return true;
            }

            // 沒有分隔時，開頭的數字要整段讀得成 yyyyMMdd、yyyyMMddHH、yyyyMMddHHmm 或 yyyyMMddHHmmss，後面接結尾或空白，年份在 1800–2099。
            // 民國三位數年份的緊湊寫法再接時間是奇數位；兩位數年份 yyMMdd 直接接時間時，只有民國 18–20 年湊得成西元日期（20010114），這時當成西元
            var digitCount = 0;
            while ((digitCount < withSpaces.Length) && (withSpaces[digitCount] is >= '0' and <= '9'))
            {
                digitCount++;
            }

            if ((digitCount is not (8 or 10 or 12 or 14)) ||
                ((digitCount < withSpaces.Length) && !char.IsWhiteSpace(withSpaces[digitCount])))
            {
                return false;
            }

            // shortcut: 2100 年以後與 1800 年以前的西元緊湊寫法仍照民國年解析；往下放寬會讓民國 10–17 年的 yyMMdd 接時間也被當成西元
            return DateTime.TryParseExact(
                    withSpaces.Substring(0, digitCount),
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