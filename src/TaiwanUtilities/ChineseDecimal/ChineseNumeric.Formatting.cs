namespace TaiwanUtilities;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;

using TaiwanUtilities.Internals;

[DebuggerDisplay("{ToString(),nc}")]
partial struct ChineseNumeric : IFormattable
{

    private static readonly IFormatProvider s_formatProvider = new FormatProvider();
    private static readonly Formatter s_formatter = new Formatter();

    /// <inheritdoc/>
    public override string ToString()
    {
        return ToString(string.Empty, s_formatProvider);
    }

    /// <summary>
    /// 以指定格式輸出
    /// </summary>
    /// <remarks>
    /// <see cref="ChineseNumericFormats"/> 以外的格式會交給 <see cref="decimal"/> 處理（如 <c>N2</c>、<c>#,##0.00</c>）
    /// </remarks>
    /// <param name="format">格式字串，見 <see cref="ChineseNumericFormats"/>；區分大小寫</param>
    /// <returns>格式化後的字串</returns>
    /// <exception cref="FormatException"><paramref name="format"/> 是不認得的純英文字母格式（如 <c>Tw</c>）</exception>
    public string ToString(string? format)
    {
        return ToString(format, s_formatProvider);
    }

    /// <summary>
    /// 以預設格式輸出
    /// </summary>
    /// <param name="formatProvider">格式提供者；不影響 <see cref="ChineseNumericFormats"/> 的內建格式</param>
    /// <returns>格式化後的字串</returns>
    public string ToString(IFormatProvider? formatProvider)
    {
        return ToString(null, formatProvider ?? s_formatProvider);
    }

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        formatProvider ??= s_formatProvider;

        // 外來 provider（如 CultureInfo）也要認得 TW/tw/CN/cn/FW/HW，否則會被 decimal 當成字面格式原樣輸出
        var formatter = formatProvider.GetFormat(typeof(Formatter)) as Formatter ?? s_formatter;
        return formatter.Format(format, this, formatProvider);
    }

    private class FormatProvider : IFormatProvider
    {
        private Formatter _formatter;

        public FormatProvider()
        {
            _formatter = new Formatter();
        }
        public object? GetFormat(Type? formatType)
        {
            if (formatType == typeof(Formatter))
            {
                return _formatter;
            }
            return Constants.CultureInfo;
        }
    }


    private class Formatter : ICustomFormatter
    {

        public string Format(string? format, object? arg, IFormatProvider? formatProvider)
        {
            if (arg is ChineseNumeric cn)
            {
                return format switch
                {
                    ChineseNumericFormats.TraditionalUppercase or "zh-TW" => Format(cn, FormatterProfile.TraditionalUppercase),
                    ChineseNumericFormats.TraditionalLowercase or "zh-tw" => Format(cn, FormatterProfile.TraditionalLowercase),
                    ChineseNumericFormats.SimplifiedUppercase or "zh-CN" => Format(cn, FormatterProfile.SimplifiedUppercase),
                    ChineseNumericFormats.SimplifiedLowercase or "zh-cn" => Format(cn, FormatterProfile.SimplifiedLowercase),
                    ChineseNumericFormats.FullWidth or "fw" => Format(cn, FormatterProfile.FullwidthWestern),
                    ChineseNumericFormats.HalfWidth or "hw" => Format(cn, FormatterProfile.HalfwidthWestern),
                    // 純英文字母的多字元格式（如 Tw、twx）不是合法的數值格式，decimal 會當成字面文字原樣輸出，明確擋下
                    { Length: > 1 } when IsLettersOnly(format)
                        => throw new FormatException($"Unknown format '{format}'. See {nameof(ChineseNumericFormats)} (case-sensitive)."),
                    // 其餘視為 decimal 的標準／自訂數值格式
                    _ => cn.GetRawValue().ToString(format, formatProvider is FormatProvider ? CultureInfo.CurrentCulture : formatProvider),
                };
            }
            else
            {
                if (arg is IFormattable formattable)
                {
                    return formattable.ToString(format, formatProvider);
                }

                return arg?.ToString() ?? string.Empty;
            }
        }


        private static string Format(ChineseNumeric input, FormatterProfile profile)
        {
            return profile.Mode.HasFlag(FormatterFlags.CrawlStack)
                ? CrawlStack(input, profile)
                : DirectTranslate(input, profile);
        }

        private static string DirectTranslate(ChineseNumeric input, FormatterProfile profile)
        {
            var cn = input.GetRawValue();

            // 固定用 InvariantCulture：負號與小數點不可跟著執行環境的文化設定變動
            var str = cn.ToString("G", CultureInfo.InvariantCulture);

            if (!profile.Mode.HasFlag(FormatterFlags.Mapping))
            {
                return str;
            }

            var sb = new StringBuilder(str.Length);

            foreach (var c in str)
            {
                if (c is '-')
                {
                    sb.Append(profile.NegativeSign);
                }
                else if (c is '.')
                {
                    // 全形小數點
                    sb.Append('．');
                }
                else
                {
                    sb.Append(profile.Digits[c - '0']);
                }
            }

            return sb.ToString();
        }

        //private static string CrawlStack(ChineseNumeric input, FormatterProfile profile)
        //{
        //    var cn = input.GetRawValue();

        //    // 寫得有夠醜，但我暫時沒想法，笑死
        //    var segments = new Stack<(decimal currentSectionValue, string segmentString, bool directPop)>();

        //    var groupUnits = profile.GroupUnits;

        //    var ic = 0;

        //    ProcessGroup:
        //    var floor = Math.Floor(cn / 10000m);
        //    if (floor > 0)
        //    {
        //        // currentSectionValue: 0 ~ 9999
        //        var currentSectionValue = (cn % 10000m);


        //        segments.Push(HandleTinySegment(false, currentSectionValue, profile));

        //        if (currentSectionValue >= 100 && currentSectionValue % 10 == 0)
        //        {
        //            segments.Push((0, profile.Digits[0], true));
        //            ic++;
        //        }
        //        cn = floor;
        //        goto ProcessGroup;
        //    }
        //    else
        //    {
        //        segments.Push(HandleTinySegment(true, cn, profile));
        //    }

        //    var sb = new StringBuilder();
        //    var isPreviousZero = false;
        //    while (segments.TryPop(out var pair))
        //    {
        //        if (pair.directPop)
        //        {
        //            if (!isPreviousZero &&
        //                segments.Count is 0 &&
        //                pair.currentSectionValue is 0)
        //            {

        //                isPreviousZero = true;
        //                ic--;
        //                continue;
        //            }

        //            isPreviousZero = true;
        //            sb.Append(pair.segmentString);
        //            ic--;
        //            continue;
        //        }


        //        if (pair.currentSectionValue > 0)
        //        {
        //            isPreviousZero = false;
        //            sb.Append(pair.segmentString);
        //            var group = groupUnits[segments.Count - ic];
        //            sb.Append(group);
        //            continue;
        //        }


        //        if (!isPreviousZero)
        //        {
        //            if (segments.Count is 0)
        //            {
        //                sb.Append(pair.segmentString);
        //            }
        //        }
        //        isPreviousZero = true;
        //    }

        //    return sb.ToString();


        //}



        private static string CrawlStack(ChineseNumeric input, FormatterProfile profile)
        {
            var value = input.GetRawValue();
            var magnitude = Math.Abs(value);
            var integerPart = Math.Truncate(magnitude);
            var text = new Builder().ToString(integerPart, profile) + FormatFraction(magnitude - integerPart, profile);
            return value < 0 ? profile.NegativeSign + text : text;
        }

        // 小數部分以「點」加逐位數字表示（一千二百三十四點五），可由 Parse 讀回
        private static string FormatFraction(decimal fraction, FormatterProfile profile)
        {
            if (fraction is 0m)
            {
                return string.Empty;
            }

            // decimal 的字串會保留尾端的零（1.50），先去掉；開頭固定是 "0."
            var digits = fraction.ToString(CultureInfo.InvariantCulture).Substring(2).TrimEnd('0');
            var isSimplified = profile.NegativeSign is "负";
            var sb = new StringBuilder(digits.Length + 1);
            sb.Append(isSimplified ? '点' : '點');
            foreach (var digit in digits)
            {
                sb.Append(profile.Digits[digit - '0']);
            }

            return sb.ToString();
        }
    }

    internal class Builder
    {
        private readonly record struct TinySection(decimal Value, string Content, bool IsLead)
        {
            /// <summary>
            /// 是否為補償段落，補償段落是指當 Value 為 1000 的倍數時，會在前面補上零。
            /// </summary>
            public bool Compensation => Value >= 1000 && Value % 10 == 0;

        }


        public string ToString(decimal cn, FormatterProfile profile)
        {
            var sb = new StringBuilder();

            var sections = new Queue<TinySection>();
            PrepareSections(cn, profile, sections);

            // 大單位群組位置
            var groupPosition = -1;

            // 用來記錄上個處理過的段落是否為 0
            var lastIsZero = false;
            var compensated = false;
            while (sections.TryDequeue(out var section))
            {
                var currentSectionValue = section.Value;
                var currentIsZero = currentSectionValue is 0;
                groupPosition++;

                if (currentIsZero)
                {
                    if (lastIsZero && !section.IsLead)
                    {
                        // 如果上個段落也是 0，則不需要處理
                        continue;
                    }
                    else if (section.IsLead)
                    {
                        // 如果是最後一個段落，則需要處理
                        sb.Append(profile.Digits[0]);
                        lastIsZero = true;
                        continue;
                    }
                    else if (groupPosition is 0)
                    {
                        lastIsZero = true;
                        continue;
                    }
                    else if (compensated)
                    {
                        lastIsZero = true;
                        compensated = false;
                        continue;
                    }
                }

                if (section.Compensation && !lastIsZero && groupPosition is not 0)
                {
                    // 如果是補償段落，則需要在前面補上零
                    if (compensated)
                    {
                        compensated = false;
                    }
                    else
                    {

                        sb.Insert(0, profile.Digits[0]);
                    }
                }

                if (section.Content.StartsWith(profile.Digits[0]) &&
                    section.Content.Length > 1)
                {
                    compensated = true;
                }


                if (groupPosition is not 0 &&
                   section.Value is 0)
                {
                    sb.Insert(0, profile.Digits[0]);
                    compensated = true;
                }
                else
                {

                    var group = profile.GroupUnits[groupPosition];

                    sb.Insert(0, $"{section.Content}{group}");
                }




                lastIsZero = currentIsZero;
            }

            var result = sb.ToString();

            return result;
        }

        static void PrepareSections(decimal cn, FormatterProfile profile, Queue<TinySection> sections)
        {
            ProcessGroup:
            if (Math.Floor(cn / 10000m) is var floor &&
                floor > 0)
            {
                // currentSectionValue: 0 ~ 9999
                var value = (cn % 10000m);
                sections.Enqueue(ProcessTinySection(false, value, profile));
                cn = floor;
                goto ProcessGroup;
            }
            else
            {
                // floor == 0
                sections.Enqueue(ProcessTinySection(true, cn, profile));
            }
        }

        /// <summary>
        /// 處理小於萬的數字段落，
        /// </summary>
        static TinySection ProcessTinySection(bool isLead, decimal v, FormatterProfile profile)
        {
            var digits = profile.Digits;
            var groupTinyUnits = profile.GroupTinyUnits;

            if (!isLead && v is 0)
            {
                return new(v, digits[0], isLead);
            }

            var input = v;
            var segments = new Stack<string?>();
            var tiny = 0;
            Scan:
            var floor = (int)Math.Floor(input / 10m);
            if (floor > 0)
            {
                // currentSectionValue: 0 ~ 9
                var value = (input % 10);
                if (value > 0)
                {
                    segments.Push(groupTinyUnits[tiny]);
                    segments.Push(digits[(int)value]);
                }
                else
                {
                    segments.Push(digits[(int)value]);
                }
                tiny++;
                input = floor;
                goto Scan;
            }
            else
            {
                // 是最後一個段落
                if (isLead)
                {
                    if (tiny == 1)
                    {
                        segments.Push(groupTinyUnits[tiny]);
                        if (input > 1m)
                        {
                            // 不為 1 跟 0
                            segments.Push(digits[(int)input]);
                        }
                    }
                    else
                    {
                        segments.Push(groupTinyUnits[tiny]);
                        segments.Push(digits[(int)input]);
                    }
                }

                // 不是最後一個段落
                else
                {
                    if (tiny == 0)
                    {
                        segments.Push(digits[(int)input]);
                    }
                    else
                    {
                        segments.Push(groupTinyUnits[tiny]);
                        segments.Push(digits[(int)input]);
                    }

                    if (tiny < 3)
                    {
                        // 最前面補 0
                        segments.Push(digits[0]);
                    }
                }
            }

            // todo: Pooling
            var sb = new StringBuilder();

            var lastIsZero = false;
            while (segments.TryPop(out var segment))
            {
                if (segment == digits[0])
                {
                    if (!lastIsZero)
                    {
                        lastIsZero = true;
                        sb.Append(segment);
                    }
                }
                else
                {
                    lastIsZero = false;
                    sb.Append(segment);
                }
            }

            if (EndsWith(sb, digits[0]))
            {
                // 當不為個位數時才移除最後的零
                if (sb.Length > 1)
                {
                    RemoveLast(sb);
                }
            }

            return new(v, sb.ToString(), isLead);

            static bool EndsWith(StringBuilder sb, string str)
            {
                if (sb.Length >= str.Length)
                {
                    var flag = true;
                    for (int offset = sb.Length - str.Length, i = 0; offset < sb.Length; offset++, i++)
                    {
                        if (sb[offset] != str[i])
                        {
                            flag = false;
                            break;
                        }
                    }
                    return flag;
                }
                return false;
            }


            static StringBuilder RemoveLast(StringBuilder sb)
            {
                if (sb.Length > 0)
                {
                    return sb.Remove(sb.Length - 1, 1);
                }
                return sb;
            }
        }
    }


    [Flags]
    internal enum FormatterFlags
    {
        Mapping = 1,
        CrawlStack = 2,
        DirectTranslate = 4,
    }

    internal class FormatterProfile
    {

        /// <summary>
        /// 繁體大寫
        /// </summary>
        public static FormatterProfile TraditionalUppercase { get; } = new(FormatterFlags.CrawlStack, "負", "零", "壹", "貳", "參", "肆", "伍", "陸", "柒", "捌", "玖", "拾", "佰", "仟", "萬", "億", "兆", "京", "垓", "秭", "穰");

        /// <summary>
        /// 繁體小寫
        /// </summary>
        public static FormatterProfile TraditionalLowercase { get; } = new(FormatterFlags.CrawlStack, "負", "〇", "一", "二", "三", "四", "五", "六", "七", "八", "九", "十", "百", "千", "萬", "億", "兆", "京", "垓", "秭", "穰");

        /// <summary>
        /// 簡體大寫
        /// </summary>
        public static FormatterProfile SimplifiedUppercase { get; } = new(FormatterFlags.CrawlStack, "负", "零", "壹", "贰", "参", "肆", "伍", "陆", "柒", "捌", "玖", "拾", "佰", "仟", "万", "亿", "兆", "京", "垓", "秭", "穰");

        /// <summary>
        /// 簡體小寫
        /// </summary>
        public static FormatterProfile SimplifiedLowercase { get; } = new(FormatterFlags.CrawlStack, "负", "〇", "一", "二", "三", "四", "五", "六", "七", "八", "九", "十", "百", "千", "万", "亿", "兆", "京", "垓", "秭", "穰");

        /// <summary>
        /// 全形數字
        /// </summary>
        public static FormatterProfile FullwidthWestern { get; } = new(FormatterFlags.DirectTranslate | FormatterFlags.Mapping, "－", "０", "１", "２", "３", "４", "５", "６", "７", "８", "９", null, null, null, null, null, null, null, null, null, null);

        /// <summary>
        /// 半形數字
        /// </summary>
        public static FormatterProfile HalfwidthWestern { get; } = new(FormatterFlags.DirectTranslate, "-", "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", null, null, null, null, null, null, null, null, null, null);




        internal string NegativeSign { get; }
        internal IReadOnlyList<string> Digits { get; }
        internal IReadOnlyList<string?> GroupTinyUnits { get; }
        internal IReadOnlyList<string?> GroupUnits { get; }
        public FormatterFlags Mode { get; }

        public FormatterProfile(
            FormatterFlags mode,
            string negativeSign,
            string zero,
            string one,
            string two,
            string three,
            string four,
            string five,
            string six,
            string seven,
            string eight,
            string nine,
            string? ten,
            string? hundred,
            string? thousand,
            string? tenThousand,
            string? hundredMillion,
            string? trillion,
            string? tenQuadrillion,
            string? hundredQuintillion,
            string? septillion,
            string? tenOctillion)
        {
            Mode = mode;
            NegativeSign = negativeSign;

            Digits = [
                zero,
                one,
                two,
                three,
                four,
                five,
                six,
                seven,
                eight,
                nine
            ];

            GroupTinyUnits = [
                null,
                ten,
                hundred,
                thousand
            ];

            GroupUnits = [
                null,
                tenThousand,
                hundredMillion,
                trillion,
                tenQuadrillion,
                hundredQuintillion,
                septillion,
                tenOctillion
            ];
        }

    }

}