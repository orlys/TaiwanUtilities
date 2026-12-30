namespace TaiwanUtilities;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

partial struct RocDateTime
{
    /// <summary>
    /// 依指定格式解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>114/10/24</c></param>
    /// <param name="format">格式字串，與 <see cref="ToString(string?)"/> 相同，見 <see cref="RocDateTimeFormats"/></param>
    /// <returns>解析出的值</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> 或 <paramref name="format"/> 為 <see langword="null"/></exception>
    /// <exception cref="FormatException"><paramref name="s"/> 與格式不符、日期不存在，或 <paramref name="format"/> 不是格式、沒有寫到年</exception>
    /// <remarks>
    /// 格式的寫法與 <see cref="ToString(string?)"/> 相同，<c>ToString</c> 用某個格式寫出的字串，<c>ParseExact</c> 用同一個格式就讀得回來：
    /// <list type="bullet">
    /// <item><description><c>yyy</c>（或整個格式寫 <c>year</c>）是 1 到 3 位數的年，前面可以有 <c>^</c> 表示民前；<c>ToString</c> 寫 3 位，<c>114</c>、<c>99</c>、<c>001</c> 都收。後面直接接數字時，年的位數依後面的欄位決定（<c>991201</c> 用 <c>yyyMMdd</c> 是民國 99 年 12 月 1 日）。</description></item>
    /// <item><description><c>MM</c>、<c>dd</c>、<c>HH</c>、<c>mm</c>、<c>ss</c> 是兩位數；<c>D</c>、<c>T</c> 這類格式裡沒補零的月、日、時、分、秒是 1 到 2 位數。數字只收半形。</description></item>
    /// <item><description><c>d</c>、<c>D</c>、<c>f</c>、<c>F</c>、<c>m</c>、<c>M</c> 等具名格式照 <c>ToString</c> 的寫法比對，民前跟著格式寫成 <c>^</c> 或「民前」；<c>g</c>、<c>G</c> 只有日期與日期加時間兩種寫法都收。</description></item>
    /// <item><description>中文格式（「民國年」「年」「月」「日」「時」「分」「秒」「民國日期」「日期」「時間」）的中文數字要與 <c>ToString</c> 寫的相同：114 是「一百一十四」，「一一四」「一百十四」都不收；民前寫成「民前」或「民國前」，跟著格式。</description></item>
    /// <item><description>其他字元照字面比對，空白也是。自訂格式裡的「年」「月」「日」本身就是格式（<c>yyy年MM月dd日</c> 會寫出 <c>114一百一十四年10十月24二十四日</c>），同一個欄位寫兩次時兩處要相同；要讀 <c>114年10月24日</c>、<c>114年03月05日</c> 這類寫法，格式用 <c>D</c>。</description></item>
    /// </list>
    /// 格式沒寫到的欄位：月與日是 1，時、分、秒是 0。沒寫到年的格式（如 <c>MM</c>、<c>t</c>、「時間」）讀不出值，一律是格式錯誤。
    /// 年在民前 999 到民國 999 之間且不為 0、日期要存在、時 0–23、分與秒 0–59，超出範圍是格式錯誤。結果不受文化設定影響。
    /// </remarks>
    public static RocDateTime ParseExact(string s, string format)
    {
        Guard.ThrowIfNull(s);
        if (!TryParseExact(s, format, out var result))
        {
            throw new FormatException(FormatProvider.FailureMessage(format));
        }
        return result;
    }

    /// <summary>
    /// 依多個格式之一解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>114/10/24</c></param>
    /// <param name="formats">依序嘗試的格式字串，寫法見 <see cref="ParseExact(string, string)"/></param>
    /// <returns>第一個相符的格式解析出的值</returns>
    /// <exception cref="ArgumentNullException"><paramref name="s"/>、<paramref name="formats"/> 或其中的格式為 <see langword="null"/></exception>
    /// <exception cref="FormatException">沒有任何一個格式相符</exception>
    /// <remarks>
    /// 依陣列順序嘗試，第一個相符的格式勝出；不是格式、沒寫到年的格式視為不相符。
    /// </remarks>
    public static RocDateTime ParseExact(string s, params string[] formats)
    {
        Guard.ThrowIfNull(s);
        if (!TryParseExact(s, formats, out var result))
        {
            throw new FormatException("Input string does not match any of the formats.");
        }
        return result;
    }

    /// <summary>
    /// 嘗試依指定格式解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>114/10/24</c></param>
    /// <param name="format">格式字串，寫法見 <see cref="ParseExact(string, string)"/></param>
    /// <param name="result">解析出的值；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/>；<paramref name="s"/> 為 <see langword="null"/>、與格式不符、日期不存在，或 <paramref name="format"/> 不是格式、沒有寫到年時為 <see langword="false"/></returns>
    /// <exception cref="ArgumentNullException"><paramref name="format"/> 為 <see langword="null"/></exception>
    public static bool TryParseExact([NotNullWhen(true)] string? s, string format, out RocDateTime result)
    {
        Guard.ThrowIfNull(format);
        return FormatProvider.TryParseExact(s, format, out result);
    }

    /// <summary>
    /// 嘗試依多個格式之一解析民國日期時間字串
    /// </summary>
    /// <param name="s">民國日期時間字串，如 <c>114/10/24</c></param>
    /// <param name="formats">依序嘗試的格式字串，寫法見 <see cref="ParseExact(string, string)"/></param>
    /// <param name="result">第一個相符的格式解析出的值；失敗時為預設值</param>
    /// <returns>有格式相符時為 <see langword="true"/></returns>
    /// <exception cref="ArgumentNullException"><paramref name="formats"/> 或其中的格式為 <see langword="null"/></exception>
    public static bool TryParseExact([NotNullWhen(true)] string? s, string[] formats, out RocDateTime result)
    {
        Guard.ThrowIfNull(formats);
        foreach (var format in formats)
        {
            Guard.ThrowIfNull(format, nameof(formats));
        }

        foreach (var format in formats)
        {
            if (FormatProvider.TryParseExact(s, format, out result))
            {
                return true;
            }
        }

        result = default;
        return false;
    }

    private partial class FormatProvider
    {
        // 把格式照 FormatCore 的語法組成正規表示式來比對：每個欄位是一個具名群組，同一個欄位寫兩次時要相同
        public static bool TryParseExact(string? s, string format, out RocDateTime result)
        {
            const string FIELDS = "yMdHms";
            result = default;

            var groups = new List<string>();
            if ((s is null) || (BuildExactPattern(format, groups) is not { } pattern))
            {
                return false;
            }

            Match match;
            try
            {
                match = Regex.Match(
                    input: s,
                    pattern: $@"\A(?:{pattern})\z",
                    options: RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant,
                    matchTimeout: TimeSpan.FromMilliseconds(1000));
            }
            catch (RegexMatchTimeoutException)
            {
                // 輸入是外來的字串，比對逾時當成不相符，TryParseExact 不拋例外
                return false;
            }

            if (!match.Success)
            {
                return false;
            }

            // 依欄位收集數字；g、G 沒用到的那種寫法，群組不會成功
            var fields = new int?[FIELDS.Length];
            foreach (var name in groups)
            {
                var group = match.Groups[name];
                if (!group.Success)
                {
                    continue;
                }

                var index = FIELDS.IndexOf(name[0]);
                if ((ReadNumber(group.Value) is not { } value) || ((fields[index] ?? value) != value))
                {
                    return false;
                }
                fields[index] = value;
            }

            if (fields[0] is not { } year)
            {
                // 沒寫到年的格式讀不出 RocDateTime
                return false;
            }

            try
            {
                result = new RocDateTime(year, fields[1] ?? 1, fields[2] ?? 1, fields[3] ?? 0, fields[4] ?? 0, fields[5] ?? 0);
            }
            catch (ArgumentOutOfRangeException)
            {
                // 格式相符但日期不存在或超出範圍；範圍由建構式檢查
                return false;
            }
            return true;
        }

        // ParseExact 失敗時的訊息，指出原因：不是格式、格式沒寫到年，或字串與格式不符
        public static string FailureMessage(string format)
        {
            var groups = new List<string>();
            if (BuildExactPattern(format, groups) is null)
            {
                return $"Unknown format '{format}'. See {nameof(RocDateTimeFormats)}.";
            }

            return groups.Exists(delegate (string name) { return name[0] is 'y'; })
                ? $"Input string does not match the format '{format}'."
                : $"Format '{format}' does not write a year, so it cannot produce a {nameof(RocDateTime)}.";
        }

        // 每個 case 對應 FormatCore 的同一個 case；群組名稱是欄位字母加流水號，記在 groups。不是格式時回傳 null
        private static string? BuildExactPattern(string format, List<string> groups)
        {
            const string CHINESE = "[〇一二三四五六七八九十百]+";
            const string YEAR = @"\^?[0-9]{1,3}";
            const string TWO_DIGITS = "[0-9]{2}";
            const string ONE_OR_TWO_DIGITS = "[0-9]{1,2}";

            return format switch
            {
                RocDateTimeFormats.EraYear => Field('y', $"民國前?{CHINESE}") + "年",
                RocDateTimeFormats.Year => Field('y', $"(?:民前)?{CHINESE}") + "年",
                RocDateTimeFormats.Month => Field('M', CHINESE) + "月",
                RocDateTimeFormats.Hour => Field('H', CHINESE) + "時",
                RocDateTimeFormats.Day => Field('d', CHINESE) + "日",
                RocDateTimeFormats.Minute => Field('m', CHINESE) + "分",
                RocDateTimeFormats.Second => Field('s', CHINESE) + "秒",

                "yyy" or "year" => Field('y', YEAR),
                "MM" or "month" => Field('M', TWO_DIGITS),
                "dd" or "day" => Field('d', TWO_DIGITS),
                "HH" or "hour" => Field('H', TWO_DIGITS),
                "mm" or "min" or "minute" => Field('m', TWO_DIGITS),
                "ss" or "sec" or "second" => Field('s', TWO_DIGITS),

                RocDateTimeFormats.ShortYearMonth => Field('y', YEAR) + "/" + Field('M', TWO_DIGITS),
                RocDateTimeFormats.LongYearMonth => Field('y', YEAR) + "年" + Field('M', TWO_DIGITS) + "月",
                RocDateTimeFormats.ShortDate or "date" => Field('y', YEAR) + "/" + Field('M', TWO_DIGITS) + "/" + Field('d', TWO_DIGITS),
                RocDateTimeFormats.LongDate or "DATE"
                    => Field('y', "(?:民前)?[0-9]{1,3}") + "年" + Field('M', ONE_OR_TWO_DIGITS) + "月" + Field('d', ONE_OR_TWO_DIGITS) + "日",
                RocDateTimeFormats.ShortTime or "time" => Field('H', TWO_DIGITS) + ":" + Field('m', TWO_DIGITS) + ":" + Field('s', TWO_DIGITS),
                RocDateTimeFormats.LongTime or "TIME"
                    => Field('H', ONE_OR_TWO_DIGITS) + "時" + Field('m', ONE_OR_TWO_DIGITS) + "分" + Field('s', ONE_OR_TWO_DIGITS) + "秒",

                RocDateTimeFormats.ShortFull or "full" => BuildExactPattern("date", groups) + " " + BuildExactPattern("time", groups),
                RocDateTimeFormats.LongFull or "FULL" => BuildExactPattern("DATE", groups) + BuildExactPattern("TIME", groups),

                // 時間是午夜時 ToString 只寫日期，兩種寫法都收
                RocDateTimeFormats.ShortGeneral
                    => $"(?:{BuildExactPattern("date", groups)}|{BuildExactPattern("date", groups)} {BuildExactPattern("time", groups)})",
                RocDateTimeFormats.LongGeneral
                    => $"(?:{BuildExactPattern("DATE", groups)}|{BuildExactPattern("DATE", groups)} {BuildExactPattern("TIME", groups)})",

                RocDateTimeFormats.EraDate => BuildExactPattern("民國年", groups) + BuildExactPattern("月", groups) + BuildExactPattern("日", groups),
                RocDateTimeFormats.Date => BuildExactPattern("年", groups) + BuildExactPattern("月", groups) + BuildExactPattern("日", groups),
                RocDateTimeFormats.Time => BuildExactPattern("時", groups) + BuildExactPattern("分", groups) + BuildExactPattern("秒", groups),

                var custom when !string.IsNullOrWhiteSpace(custom) && GetFormatPattern().IsMatch(custom) => BuildCustomExactPattern(custom, groups),

                _ => null,
            };

            string Field(char field, string pattern)
            {
                var name = $"{field}{groups.Count}";
                groups.Add(name);
                return $"(?<{name}>{pattern})";
            }
        }

        // 自訂組合格式：認得的片段換成對應的格式，其餘字元照字面比對
        private static string BuildCustomExactPattern(string format, List<string> groups)
        {
            var builder = new StringBuilder();
            var position = 0;
            foreach (Match token in GetFormatPattern().Matches(format))
            {
                builder.Append(Regex.Escape(format.Substring(position, token.Index - position)));
                builder.Append(BuildExactPattern(token.Groups["FORMAT"].Value, groups));
                position = token.Index + token.Length;
            }
            builder.Append(Regex.Escape(format.Substring(position)));
            return builder.ToString();
        }

        // 群組裡的數字：有「前」或 ^ 是民前，「民國」「民前」這些字不算數字；
        // 其餘是半形數字，或與 ToString 寫法相同的中文數字（114 是「一百一十四」，不收「一一四」）
        private static int? ReadNumber(string text)
        {
            var sign = (text.IndexOfAny(['前', '^']) >= 0) ? -1 : 1;
            var digits = text.TrimStart('民', '國', '前', '^');

            if (int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                return sign * number;
            }

            if (!ChineseNumeric.TryParse(digits, out var chinese) || ((decimal)chinese is not (>= 0m and <= 999m)))
            {
                return null;
            }

            var value = (int)(decimal)chinese;
            if (!string.Equals(ChineseNumeric.ToString(value, ChineseNumericFormats.TraditionalLowercase), digits, StringComparison.Ordinal))
            {
                return null;
            }
            return sign * value;
        }
    }
}
