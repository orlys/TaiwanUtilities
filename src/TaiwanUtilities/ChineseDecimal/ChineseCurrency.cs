namespace TaiwanUtilities;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text;

/// <summary>
/// 表示中文貨幣金額的值型別，支援解析與格式化中文貨幣表示法。
/// <list type="bullet">
///   <item><term>Parse</term><description>解析含「元」的中文貨幣字串（如「壹佰貳拾參元壹角整」）</description></item>
///   <item><term>ToString()</term><description>一般貨幣格式（twd），自動偵測精度</description></item>
///   <item><term>ToString("TWD")</term><description>支票模式，角、分不計，金額寫到元整</description></item>
/// </list>
/// </summary>
[DebuggerDisplay("{ToString(),nc}")]
public readonly partial struct ChineseCurrency :
    IFormattable,
    IEquatable<ChineseCurrency>,
    IComparable<ChineseCurrency>,
    IComparable
{
    private readonly decimal _value;

    /// <summary>
    /// 以金額建立中文貨幣
    /// </summary>
    /// <param name="value">金額（元）</param>
    public ChineseCurrency(decimal value)
    {
        _value = value;
    }

    /// <summary>
    /// 將 <see cref="ChineseCurrency"/> 隱含轉換為 <see cref="decimal"/>
    /// </summary>
    public static implicit operator decimal(ChineseCurrency c) => c._value;
    /// <summary>
    /// 將 <see cref="decimal"/> 隱含轉換為 <see cref="ChineseCurrency"/>
    /// </summary>
    public static implicit operator ChineseCurrency(decimal v) => new(v);
    /// <summary>
    /// 將 <see cref="ChineseCurrency"/> 隱含轉換為 <see cref="ChineseNumeric"/>
    /// </summary>
    public static implicit operator ChineseNumeric(ChineseCurrency c) => new(c._value);
    /// <summary>
    /// 將 <see cref="ChineseNumeric"/> 隱含轉換為 <see cref="ChineseCurrency"/>
    /// </summary>
    public static implicit operator ChineseCurrency(ChineseNumeric cn) => new((decimal)cn);

    #region Parse

    /// <summary>
    /// 解析中文貨幣字串。字串必須包含「元」或「圓」。
    /// </summary>
    /// <exception cref="ArgumentNullException" />
    /// <exception cref="FormatException" />
    public static ChineseCurrency Parse(string str)
    {
        Guard.ThrowIfNull(str);
        if (ParseCore(str.AsSpan(), out var result, throwError: true))
        {
            return result;
        }
        throw new FormatException($"Input string '{str}' is not a valid Chinese currency format.");
    }

    /// <summary>
    /// 嘗試解析中文貨幣字串
    /// </summary>
    /// <param name="str">含「元」或「圓」的中文貨幣字串</param>
    /// <param name="value">解析出的金額；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse([NotNullWhen(true)] string? str, out ChineseCurrency value)
    {
        return ParseCore(str.AsSpan(), out value, throwError: false);
    }

    /// <summary>
    /// 解析中文貨幣字串
    /// </summary>
    /// <param name="str">含「元」或「圓」的中文貨幣字串</param>
    /// <returns>解析出的金額</returns>
    /// <exception cref="FormatException"><paramref name="str"/> 為空白或不是合法的中文貨幣格式</exception>
    public static ChineseCurrency Parse(ReadOnlySpan<char> str)
    {
        if (ParseCore(str, out var result, throwError: true))
        {
            return result;
        }
        throw new FormatException("Input string is not a valid Chinese currency format.");
    }

    /// <summary>
    /// 嘗試解析中文貨幣字串
    /// </summary>
    /// <param name="str">含「元」或「圓」的中文貨幣字串</param>
    /// <param name="value">解析出的金額；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse(ReadOnlySpan<char> str, out ChineseCurrency value)
    {
        return ParseCore(str, out value, throwError: false);
    }

    private static bool ParseCore(ReadOnlySpan<char> str, out ChineseCurrency result, bool throwError)
    {
        try
        {
            return ParseCoreUnchecked(str, out result, throwError);
        }
        catch (OverflowException exception)
        {
            // 金額超出 decimal 可表示的範圍
            result = default;
            if (throwError)
            {
                throw new FormatException("The amount is too large to be represented.", exception);
            }

            return false;
        }
    }

    private static bool ParseCoreUnchecked(ReadOnlySpan<char> str, out ChineseCurrency result, bool throwError)
    {
        result = default;

        if (ChineseNumeric.Token.Tokenize(str, throwError) is not { } tokens)
        {
            return false;
        }

        // 處理負號前綴
        var isNegative = false;
        if (tokens.Count > 0 && tokens[0].IsNegative)
        {
            isNegative = true;
            tokens.RemoveAt(0);
            if (tokens.Count == 0)
            {
                if (throwError)
                {
                    throw new FormatException("Negative sign must be followed by a number");
                }
                return false;
            }
        }

        // 尋找貨幣單位「元/圓」
        var currencyUnitIndex = -1;
        for (var i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].IsCurrencyUnit)
            {
                currencyUnitIndex = i;
                break;
            }
        }

        if (currencyUnitIndex < 0)
        {
            if (throwError)
            {
                throw new FormatException("Input string does not contain a currency unit (元/圓).");
            }
            return false;
        }

        // 貨幣模式：以「元」分割整數與小數部分
        var integerTokens = currencyUnitIndex > 0 ? tokens.GetRange(0, currencyUnitIndex) : null;
        decimal integerPart = 0m;

        if (integerTokens is { Count: > 0 })
        {
            if (!ChineseNumeric.ParseIntegerTokens(integerTokens, out var integerResult, throwError))
            {
                return false;
            }
            integerPart = (decimal)integerResult;
        }

        // 取「元」之後的 token；「整」只能出現在最後
        var afterYuan = tokens.GetRange(currencyUnitIndex + 1, tokens.Count - currencyUnitIndex - 1);
        var misplacedTerminator = afterYuan.FindIndex(t => t.IsCurrencyTerminator);
        if ((misplacedTerminator >= 0) && (misplacedTerminator != afterYuan.Count - 1))
        {
            // 「整」後面還有內容（一百元整五角）
            if (throwError)
            {
                var token = afterYuan[misplacedTerminator];
                throw new FormatException($"Invalid character '{token.Value}' at index {token.Index}, reason: Invalid unit position");
            }

            return false;
        }

        afterYuan.RemoveAll(t => t.IsCurrencyTerminator);

        if ((integerTokens is not { Count: > 0 }) && (afterYuan.Count is 0))
        {
            // 只有「元」而沒有任何數字
            if (throwError)
            {
                throw new FormatException("Input string does not contain an amount.");
            }

            return false;
        }

        decimal decimalPart = 0m;
        if (afterYuan.Count > 0)
        {
            if (!ParseCurrencyDecimalWithMultipliers(afterYuan, out decimalPart, throwError))
            {
                return false;
            }
        }

        result = isNegative ? -(integerPart + decimalPart) : integerPart + decimalPart;
        return true;
    }

    private static bool ParseCurrencyDecimalWithMultipliers(List<ChineseNumeric.Token> tokens, out decimal result, bool throwError)
    {
        result = 0m;
        var lastMultiplierValue = 1m;

        var i = 0;
        while (i < tokens.Count)
        {
            var token = tokens[i];

            if (token.IsZero)
            {
                // 零角零分 → skip digit+multiplier pair
                if (i + 1 < tokens.Count && (tokens[i + 1].IsCurrencySubUnit || tokens[i + 1].IsDecimalMultiplier))
                {
                    i += 2;
                    continue;
                }
                i++;
                continue;
            }

            if (token.IsDigit)
            {
                if (i + 1 < tokens.Count)
                {
                    var multiplier = tokens[i + 1];

                    if (!multiplier.IsCurrencySubUnit && !multiplier.IsDecimalMultiplier)
                    {
                        if (throwError)
                        {
                            throw new FormatException($"Invalid character '{multiplier.Value}' at index {multiplier.Index}, reason: Unknown character");
                        }
                        return false;
                    }

                    // 貨幣模式統一除以10：角(1→0.1), 分(0.1→0.01), 厘(0.01→0.001)...
                    var multiplierValue = multiplier.Character.Value / 10m;

                    if (multiplierValue >= lastMultiplierValue)
                    {
                        if (throwError)
                        {
                            throw new FormatException($"Invalid character '{multiplier.Value}' at index {multiplier.Index}, reason: Invalid unit position");
                        }
                        return false;
                    }
                    lastMultiplierValue = multiplierValue;
                    result += token.Character.Value * multiplierValue;
                    i += 2;
                }
                else
                {
                    if (throwError)
                    {
                        throw new FormatException($"Invalid character '{token.Value}' at index {token.Index}, reason: Unknown character");
                    }
                    return false;
                }
            }
            else
            {
                if (throwError)
                {
                    throw new FormatException($"Invalid character '{token.Value}' at index {token.Index}, reason: Unknown character");
                }
                return false;
            }
        }

        return true;
    }

    #endregion

    #region ToString

    private static readonly string[] s_currencySubUnits = ["角", "分", "厘", "毫", "絲", "忽", "微", "纖", "沙", "塵"];

    /// <summary>
    /// 以一般貨幣格式（twd）輸出。
    /// </summary>
    public override string ToString()
    {
        return FormatCurrency(_value, checkMode: false);
    }

    /// <summary>
    /// <list type="bullet">
    ///   <item><term>TWD</term><description>支票大寫（角、分不計，金額寫到元整）</description></item>
    ///   <item><term>twd</term><description>一般貨幣大寫（精度自動偵測）</description></item>
    /// </list>
    /// </summary>
    /// <seealso cref="ChineseCurrencyFormats"/>
    public string ToString(string? format)
    {
        return ToString(format, null);
    }

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        return format switch
        {
            ChineseCurrencyFormats.Check => FormatCurrency(_value, checkMode: true),
            ChineseCurrencyFormats.Dollar or null or "" => FormatCurrency(_value, checkMode: false),
            // 純英文字母的多字元格式（如 Twd、twdx）會被 decimal 當成字面文字原樣輸出，明確擋下
            { Length: > 1 } when ChineseNumeric.IsLettersOnly(format)
                => throw new FormatException($"Unknown format '{format}'. Use '{ChineseCurrencyFormats.Dollar}' or '{ChineseCurrencyFormats.Check}' (case-sensitive)."),
            _ => _value.ToString(format, formatProvider),
        };
    }

    internal static string FormatCurrency(decimal value, bool checkMode)
    {
        var profile = ChineseNumeric.FormatterProfile.TraditionalUppercase;

        var sb = new StringBuilder();

        var isNegative = value < 0;
        value = Math.Abs(value);

        if (checkMode)
        {
            // 支票模式：角分不計，元以下直接捨去（不進位）
            value = Math.Truncate(value);
        }
        else
        {
            // 一般模式最小單位是「塵」（小數第十位），更小的部分無法表示，先捨去再決定負號
            const decimal CHEN_PER_DOLLAR = 10_000_000_000m;
            var whole = Math.Truncate(value);
            value = whole + (Math.Truncate((value - whole) * CHEN_PER_DOLLAR) / CHEN_PER_DOLLAR);
        }

        if (isNegative && (value is not 0m))
        {
            // 捨去後為零就不帶負號，避免輸出「負零元整」
            sb.Append(profile.NegativeSign);
        }

        var integerPart = Math.Truncate(value);
        var fractionalPart = value - integerPart;

        // 整數部分
        if (integerPart == 0)
        {
            sb.Append(profile.Digits[0]);
        }
        else
        {
            var integerStr = new ChineseNumeric.Builder().ToString(integerPart, profile);

            // 貨幣格式要求「壹拾」而非「拾」
            if ((profile.GroupTinyUnits[1] is { } tenUnit) && integerStr.StartsWith(tenUnit, StringComparison.Ordinal))
            {
                integerStr = profile.Digits[1] + integerStr;
            }

            sb.Append(integerStr);
        }

        sb.Append("元");

        if (checkMode || fractionalPart == 0)
        {
            sb.Append("整");
            return sb.ToString();
        }

        // 小數部分：逐位取出，自動偵測精度
        var remaining = fractionalPart;
        var lastUnitIndex = -1;
        var hasWrittenDigit = integerPart != 0;
        var skippedUnit = false;
        for (var i = 0; i < s_currencySubUnits.Length; i++)
        {
            remaining *= 10;
            var digit = (int)Math.Truncate(remaining);
            remaining -= digit;

            if (digit is 0)
            {
                // 前面寫過非零的位數，空著的單位要補一個「零」（壹佰元零伍分）；連續空著的單位只補一個
                skippedUnit = hasWrittenDigit;
            }
            else
            {
                if (skippedUnit)
                {
                    sb.Append(profile.Digits[0]);
                    skippedUnit = false;
                }

                sb.Append(profile.Digits[digit]);
                sb.Append(s_currencySubUnits[i]);
                lastUnitIndex = i;
                hasWrittenDigit = true;
            }

            if (remaining == 0)
            {
                break;
            }
        }

        // 角後無分時補「整」（最後輸出的單位是「角」）；小數小於最小單位「塵」而沒有任何子單位輸出時也補「整」
        if (lastUnitIndex <= 0)
        {
            sb.Append("整");
        }

        return sb.ToString();
    }

    #endregion

    #region Equality & Comparison

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return HashCode.Combine(typeof(ChineseCurrency), _value);
    }

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        return obj is ChineseCurrency c && Equals(c);
    }

    /// <inheritdoc/>
    public bool Equals(ChineseCurrency other)
    {
        return _value == other._value;
    }

    /// <inheritdoc/>
    public int CompareTo(ChineseCurrency other)
    {
        return _value.CompareTo(other._value);
    }

    /// <inheritdoc/>
    public int CompareTo(object? obj)
    {
        Guard.ThrowIfNull(obj);

        if (obj is not ChineseCurrency c)
        {
            throw new ArgumentException($"{nameof(obj)} is not a {nameof(ChineseCurrency)}", nameof(obj));
        }

        return CompareTo(c);
    }

    /// <summary>
    /// 判斷兩個中文貨幣金額是否相等
    /// </summary>
    public static bool operator ==(ChineseCurrency left, ChineseCurrency right) => left.Equals(right);
    /// <summary>
    /// 判斷兩個中文貨幣金額是否不相等
    /// </summary>
    public static bool operator !=(ChineseCurrency left, ChineseCurrency right) => !left.Equals(right);
    /// <summary>
    /// 判斷左邊的中文貨幣金額是否小於右邊
    /// </summary>
    public static bool operator <(ChineseCurrency left, ChineseCurrency right) => left._value < right._value;
    /// <summary>
    /// 判斷左邊的中文貨幣金額是否大於右邊
    /// </summary>
    public static bool operator >(ChineseCurrency left, ChineseCurrency right) => left._value > right._value;
    /// <summary>
    /// 判斷左邊的中文貨幣金額是否小於或等於右邊
    /// </summary>
    public static bool operator <=(ChineseCurrency left, ChineseCurrency right) => left._value <= right._value;
    /// <summary>
    /// 判斷左邊的中文貨幣金額是否大於或等於右邊
    /// </summary>
    public static bool operator >=(ChineseCurrency left, ChineseCurrency right) => left._value >= right._value;

    #endregion
}
