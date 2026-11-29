namespace TaiwanUtilities;

using System;
using System.Diagnostics;
using System.Text.RegularExpressions;

[DebuggerDisplay("{ToString(),nc}")]
partial struct RocDateTime : IFormattable
{

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static readonly IFormatProvider s_formatProvider = new FormatProvider();

    /// <inheritdoc/>
    public override string ToString()
    {
        return ToStringCore(null, s_formatProvider);
    }
    /// <summary>
    /// 以指定格式輸出
    /// </summary>
    /// <param name="format">格式字串，見 <see cref="RocDateTimeFormats"/>；<see langword="null"/> 表示使用 <see cref="DefaultFormat"/></param>
    /// <returns>格式化後的字串</returns>
    public string ToString(string? format)
    {
        return ToStringCore(format, s_formatProvider);
    }
    /// <summary>
    /// 以預設格式輸出
    /// </summary>
    /// <param name="formatProvider">格式提供者；輸出固定為民國紀年，不受文化設定影響</param>
    /// <returns>格式化後的字串</returns>
    public string ToString(IFormatProvider? formatProvider)
    {
        return ToStringCore(null, formatProvider ?? s_formatProvider);
    }
    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        return ToStringCore(format, formatProvider ?? s_formatProvider);
    }

    private string ToStringCore(string? format, IFormatProvider formatProvider)
    {
        // 外來 provider（如 CultureInfo）不提供自訂格式器時，改用內建格式器
        var formatter = formatProvider.GetFormat(typeof(ICustomFormatter)) as ICustomFormatter
            ?? (ICustomFormatter)s_formatProvider;
        return formatter.Format(format, this, formatProvider);
    }


    private partial class FormatProvider : IFormatProvider, ICustomFormatter
    {
        public string Format(string? format, object? arg, IFormatProvider? fp)
        {
            return arg switch
            {
                null => string.Empty,
                RocDateTime rdt => FormatCore(format, rdt, fp),
                IFormattable fmt => fmt.ToString(format, fp),
                string s => s,
                var o => o.ToString() ?? string.Empty,
            };
        }


#if NET7_0_OR_GREATER
        // https://github.com/dotnet/runtime/issues/104212
        [GeneratedRegex(
            pattern: @"(?<FORMAT>(民國日期|date|DATE|time|TIME|full|FULL|民國年|yyy|MM|dd|HH|mm|ss|日期|時間|[年月日時分秒]|[GgTtFfMmDd]))",
            options: RegexOptions.ExplicitCapture | RegexOptions.Singleline,
            matchTimeoutMilliseconds: 1000)]
        private static partial Regex GetFormatPattern();
#else
    private static Regex BuildPattern()
    {
        return new (
            pattern: @"(?<FORMAT>(民國日期|date|DATE|time|TIME|full|FULL|民國年|yyy|MM|dd|HH|mm|ss|日期|時間|[年月日時分秒]|[GgTtFfMmDd]))",
            options: RegexOptions.ExplicitCapture | RegexOptions.Singleline | RegexOptions.Compiled ,
            matchTimeout: TimeSpan.FromMilliseconds(1000));
    }
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static readonly Lazy<Regex> s_patternCache = new (BuildPattern);
    private static Regex GetFormatPattern() => s_patternCache.Value;
#endif


        static string FormatCore(string? format, RocDateTime rdt, IFormatProvider? fp)
        {
            format ??= DefaultFormat;

            return format switch
            {
                RocDateTimeFormats.EraYear => rdt.IsBeforeEra
                    ? $"民國前{ChineseNumeric.ToString(rdt.YearMagnitude, ChineseNumericFormats.TraditionalLowercase)}年"
                    : $"民國{ChineseNumeric.ToString(rdt.YearMagnitude, ChineseNumericFormats.TraditionalLowercase)}年",

                RocDateTimeFormats.Year => rdt.IsBeforeEra
                    ? $"民前{ChineseNumeric.ToString(rdt.YearMagnitude, ChineseNumericFormats.TraditionalLowercase)}年"
                    : $"{ChineseNumeric.ToString(rdt.YearMagnitude, ChineseNumericFormats.TraditionalLowercase)}年",

                RocDateTimeFormats.Month => $"{ChineseNumeric.ToString(rdt.Month, ChineseNumericFormats.TraditionalLowercase)}月",
                RocDateTimeFormats.Hour => $"{ChineseNumeric.ToString(rdt.Hour, ChineseNumericFormats.TraditionalLowercase)}時",
                RocDateTimeFormats.Day => $"{ChineseNumeric.ToString(rdt.Day, ChineseNumericFormats.TraditionalLowercase)}日",
                RocDateTimeFormats.Minute => $"{ChineseNumeric.ToString(rdt.Minute, ChineseNumericFormats.TraditionalLowercase)}分",
                RocDateTimeFormats.Second => $"{ChineseNumeric.ToString(rdt.Second, ChineseNumericFormats.TraditionalLowercase)}秒",

                "yyy" or "year" => rdt.IsBeforeEra
                    ? $"{BEFORE_ERA_SYMBOL}{rdt.YearMagnitude:D3}"
                    : $"{rdt.YearMagnitude:D3}",

                "MM" or "month" => rdt.Month.ToString("D2"),
                "dd" or "day" => rdt.Day.ToString("D2"),
                "HH" or "hour" => rdt.Hour.ToString("D2"),
                "mm" or "min" or "minute" => rdt.Minute.ToString("D2"),
                "ss" or "sec" or "second" => rdt.Second.ToString("D2"),

                // 年月模式
                RocDateTimeFormats.ShortYearMonth => $"{(rdt.IsBeforeEra ? BEFORE_ERA_SYMBOL : null)}{rdt.YearMagnitude:D}/{rdt.Month:D2}",
                // 年月模式
                RocDateTimeFormats.LongYearMonth => $"{(rdt.IsBeforeEra ? BEFORE_ERA_SYMBOL : null)}{rdt.YearMagnitude:D}年{rdt.Month:D2}月",

                // 簡短日期模式
                RocDateTimeFormats.ShortDate or "date" => $"{(rdt.IsBeforeEra ? BEFORE_ERA_SYMBOL : null)}{rdt.YearMagnitude:D}/{rdt.Month:D2}/{rdt.Day:D2}",

                // 完整日期模式
                RocDateTimeFormats.LongDate or "DATE" => $"{(rdt.IsBeforeEra ? "民前" : null)}{rdt.YearMagnitude:D}年{rdt.Month:D}月{rdt.Day:D}日",

                // 簡短時間模式
                RocDateTimeFormats.ShortTime or "time" => $"{rdt.Hour:D2}:{rdt.Minute:D2}:{rdt.Second:D2}",

                // 完整時間模式
                RocDateTimeFormats.LongTime or "TIME" => $"{rdt.Hour:D}時{rdt.Minute:D}分{rdt.Second:D}秒",

                // 完整日期/時間模式 (簡短時間)
                RocDateTimeFormats.ShortFull or "full" => string.Format(fp, "{0:date} {0:time}", rdt),

                // 完整日期/時間模式 (完整時間)
                RocDateTimeFormats.LongFull or "FULL" => string.Format(fp, "{0:DATE}{0:TIME}", rdt),

                // 簡短通用模式
                RocDateTimeFormats.ShortGeneral => (rdt.YearMagnitude, rdt.Month, rdt.Day, rdt.Hour, rdt.Minute, rdt.Second) switch
                {
                    (_, _, _, 0, 0, 0) => string.Format(fp, "{0:date}", rdt),
                    _ => string.Format(fp, "{0:date} {0:time}", rdt)
                },

                // 完整通用模式
                RocDateTimeFormats.LongGeneral => (rdt.YearMagnitude, rdt.Month, rdt.Day, rdt.Hour, rdt.Minute, rdt.Second) switch
                {
                    (_, _, _, 0, 0, 0) => string.Format(fp, "{0:DATE}", rdt),
                    _ => string.Format(fp, "{0:DATE} {0:TIME}", rdt)
                },

                RocDateTimeFormats.EraDate => string.Format(fp, "{0:民國年}{0:月}{0:日}", rdt),
                RocDateTimeFormats.Date => string.Format(fp, "{0:年}{0:月}{0:日}", rdt),
                RocDateTimeFormats.Time => string.Format(fp, "{0:時}{0:分}{0:秒}", rdt),

                //var formats when !string.IsNullOrWhiteSpace(formats) && GetFormatPattern().Replace(formats, x=>)
                //    .Matches(formats) is { Count: > 0 } m
                //=> string.Join(null, m.Cast<Match>().Select(m => FormatCore(m.Groups["FORMAT"].Value, rdt, fp))),

                // 自訂組合格式（如 yyy/MM/dd）；完全沒有可辨識的片段（如 Q）就不是格式
                var formats when !string.IsNullOrWhiteSpace(formats) && GetFormatPattern().IsMatch(formats)
                    => GetFormatPattern().Replace(formats, x => FormatCore(x.Groups["FORMAT"].Value, rdt, fp)),


                _ => throw new FormatException($"Unknown format '{format}'. See {nameof(RocDateTimeFormats)}."),
            };
        }

        object? IFormatProvider.GetFormat(Type? formatType)
        {
            if (typeof(ICustomFormatter) == formatType)
            {
                return this;
            }

            return default;
        }

    }
}