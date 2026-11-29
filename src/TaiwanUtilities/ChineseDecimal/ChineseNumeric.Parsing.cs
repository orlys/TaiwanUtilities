namespace TaiwanUtilities;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;


partial struct ChineseNumeric
#if NET7_0_OR_GREATER
    : IParsable<ChineseNumeric>,
    ISpanParsable<ChineseNumeric>
#endif
{
    private enum ParsingErrorKind
    {
        UnknownCharacter,
        InvalidUnitPosition,
        SegmentOverflow
    }



    private static bool ParseCore(ReadOnlySpan<char> str, out ChineseNumeric result, bool throwError)
    {
        try
        {
            return ParseCoreUnchecked(str, out result, throwError);
        }
        catch (OverflowException exception)
        {
            // 數值超出 decimal 可表示的範圍（如「八穰」）
            result = Zero;
            if (throwError)
            {
                throw new FormatException("The number is too large to be represented.", exception);
            }

            return false;
        }
    }

    private static bool ParseCoreUnchecked(ReadOnlySpan<char> str, out ChineseNumeric result, bool throwError)
    {
        result = Zero;

        if (Token.Tokenize(str, throwError) is not { } tokens)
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

        // 貨幣格式（含「元/圓」）應使用 ChineseCurrency.Parse
        for (var i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].IsCurrencyUnit || tokens[i].IsCurrencyTerminator || tokens[i].IsCurrencySubUnit)
            {
                if (throwError)
                {
                    throw new FormatException($"Currency format detected. Use {nameof(ChineseCurrency)}.Parse() instead.");
                }
                return false;
            }
        }

        // 尋找小數分隔符（點/又）或小數位量詞（分/釐/毫）的位置
        var floatPointIndex = -1;
        var hasDecimalMultiplier = false;
        for (var i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].IsFloatPoint)
            {
                floatPointIndex = i;
                break;
            }
            if (tokens[i].IsDecimalMultiplier)
            {
                // 往前找，看是否有「又」；如果沒有，分釐毫前面的數字就是小數部分的開頭
                // 找到第一個 DecimalMultiplier 之前的數字起始位置
                hasDecimalMultiplier = true;
                // 找到此量詞前面的數字 token
                var digitStart = i - 1;
                if (digitStart >= 0 && tokens[digitStart].IsDigit)
                {
                    floatPointIndex = digitStart;
                }
                else
                {
                    floatPointIndex = i;
                }
                break;
            }
        }

        if (floatPointIndex >= 0)
        {
            // 分割整數部分和小數部分
            var integerTokens = floatPointIndex > 0 ? tokens.GetRange(0, floatPointIndex) : null;
            decimal integerPart = 0m;

            if (integerTokens is { Count: > 0 })
            {
                if (!ParseIntegerTokens(integerTokens, out var integerResult, throwError))
                {
                    return false;
                }
                integerPart = (decimal)integerResult;
            }

            // 解析小數部分
            var decimalStartIndex = floatPointIndex;
            var isYouOrDian = tokens[floatPointIndex].IsFloatPoint;
            if (isYouOrDian)
            {
                decimalStartIndex = floatPointIndex + 1; // 跳過「點」或「又」
            }

            var decimalTokens = tokens.GetRange(decimalStartIndex, tokens.Count - decimalStartIndex);

            if (decimalTokens.Count == 0)
            {
                if (throwError)
                {
                    throw new FormatException($"Invalid character '{tokens[floatPointIndex].Value}' at index {tokens[floatPointIndex].Index}, reason: Unknown character");
                }
                return false;
            }

            decimal decimalPart;
            if (hasDecimalMultiplier || decimalTokens.Exists(t => t.IsDecimalMultiplier))
            {
                // 「又分釐毫」格式
                if (!ParseDecimalWithMultipliers(decimalTokens, out decimalPart, throwError))
                {
                    return false;
                }
            }
            else
            {
                // 「點」格式：每個數字依位值排列
                if (!ParseDecimalDigits(decimalTokens, out decimalPart, throwError))
                {
                    return false;
                }
            }

            result = isNegative ? -(integerPart + decimalPart) : integerPart + decimalPart;
            return true;
        }

        // 沒有小數部分，走原有整數解析邏輯
        if (!ParseIntegerTokens(tokens, out result, throwError))
        {
            return false;
        }
        if (isNegative)
        {
            result = -(decimal)result;
        }
        return true;
    }

    private static bool ParseDecimalDigits(List<Token> tokens, out decimal result, bool throwError)
    {
        result = 0m;
        var position = 1;
        foreach (var token in tokens)
        {
            if (!token.IsDigit)
            {
                if (throwError)
                {
                    throw new FormatException($"Invalid character '{token.Value}' at index {token.Index}, reason: Unknown character");
                }
                return false;
            }
            // digitValue * 10^(-position)
            var placeValue = 1m;
            for (var i = 0; i < position; i++)
            {
                placeValue /= 10m;
            }
            result += token.Character.Value * placeValue;
            position++;
        }
        return true;
    }

    private static bool ParseDecimalWithMultipliers(List<Token> tokens, out decimal result, bool throwError)
    {
        result = 0m;
        var lastMultiplierValue = 1m; // 追蹤順序：分(0.1) > 釐(0.01) > 毫(0.001)

        var i = 0;
        while (i < tokens.Count)
        {
            var token = tokens[i];

            if (token.IsDigit)
            {
                // 數字後面應該跟著量詞
                if (i + 1 < tokens.Count && tokens[i + 1].IsDecimalMultiplier)
                {
                    var multiplier = tokens[i + 1];
                    if (multiplier.Character.Value >= lastMultiplierValue)
                    {
                        if (throwError)
                        {
                            throw new FormatException($"Invalid character '{multiplier.Value}' at index {multiplier.Index}, reason: Invalid unit position");
                        }
                        return false;
                    }
                    lastMultiplierValue = multiplier.Character.Value;
                    result += token.Character.Value * multiplier.Character.Value;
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
            else if (token.IsDecimalMultiplier)
            {
                // 量詞前面沒有數字，視為錯誤
                if (throwError)
                {
                    throw new FormatException($"Invalid character '{token.Value}' at index {token.Index}, reason: Unknown character");
                }
                return false;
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

    internal static bool ParseIntegerTokens(List<Token> tokens, out ChineseNumeric result, bool throwError)
    {
        result = Zero;

        var sumRoot = 0m;
        var digitStack = new Stack<decimal>(4);
        var hugeStack = new Stack<decimal>(7);

        var lastTinyMultiplerCharacter = default(Character);
        var lastLargeMultiplierCharacter = default(Character);
        var lastLargeMultiplierToken = default(Token);

        var previousUnit = 3;
        var previousIsZero = false;

        foreach (var token in tokens)
        {
            // 零~九
            if (token.IsDigit)
            {
                if (previousUnit < 3 &&
                    digitStack.TryPop(out var digit))
                {
                    if (lastTinyMultiplerCharacter is { } ltm)
                    {
                        lastTinyMultiplerCharacter = ltm.Previous;
                    }

                    if (previousIsZero)
                    {
                        previousIsZero = false;
                        digitStack.Push(token);
                    }
                    else
                    {
                        digitStack.Push((digit * Character.Ten) + token);
                    }
                }
                else
                {
                    if (lastTinyMultiplerCharacter is { } ltm && token.IsZero)
                    {
                        lastTinyMultiplerCharacter = ltm.Previous;
                        previousIsZero = true;
                        digitStack.Push(token);
                    }
                    else
                    {
                        digitStack.Push(token);
                        previousIsZero = false;
                        if (token.IsZero)
                        {
                            previousUnit++;
                        }
                    }
                }
                --previousUnit;
                continue;
            }

            // 千百十
            if (token.IsTinyMultipler)
            {
                if ((token.Previous is { IsTinyMultipler: true } adjacent) &&
                    (adjacent.Character.Value <= token.Character.Value))
                {
                    // 同級或更大的位數單位相連（一千千、十十）不是合法的數字；遞減的連寫（千百十）仍然接受
                    if (throwError)
                    {
                        throw InvalidToken.InvalidUnitPosition(token, token.Index);
                    }

                    return false;
                }

                var log10 = (int)Log10((int)token.Character.Value) - 1;
                if (previousUnit < log10)
                {
                    if (throwError)
                    {
                        throw InvalidToken.SegmentOverflow(token, token.Index);
                    }
                    else
                    {
                        return false;
                    }
                }

                if (lastTinyMultiplerCharacter is { } ltm &&
                    ltm.Value < token)
                {
                    if (throwError)
                    {
                        throw InvalidToken.InvalidUnitPosition(token, token.Index);
                    }
                    else
                    {
                        return false;
                    }
                }
                else
                {
                    lastTinyMultiplerCharacter = token.Character;
                }


                if (digitStack.TryPop(out var digit) && !previousIsZero)
                {
                    sumRoot += token * digit;
                }
                else
                {
                    sumRoot += token;
                }
                previousIsZero = false;
                previousUnit = 3;
                continue;
            }


            if (token.IsLargeMultiplier)
            {
                if (lastLargeMultiplierCharacter is { } previousLarge)
                {
                    var isRepeated = previousLarge.Value == token.Character.Value;
                    var isLargerAfterGap =
                        (token.Character.Value > previousLarge.Value) &&
                        (token.Previous is not { IsLargeMultiplier: true });
                    if (isRepeated || isLargerAfterGap)
                    {
                        // 一萬萬、一萬一萬、一億一萬一億：大數單位重複或順序顛倒
                        if (throwError)
                        {
                            throw InvalidToken.InvalidUnitPosition(token, token.Index);
                        }

                        return false;
                    }
                }

                lastLargeMultiplierCharacter = token.Character;
                lastLargeMultiplierToken = token;
                if (!previousIsZero && digitStack.TryPop(out var digit))
                {
                    hugeStack.Push(token * (sumRoot + digit));
                }
                else
                {
                    if (sumRoot is 0m)
                    {
                        hugeStack.Push(token);
                    }
                    else
                    {
                        hugeStack.Push(token * sumRoot);
                    }
                }
                sumRoot = 0;
                previousUnit = 3;
                previousIsZero = false;
                lastTinyMultiplerCharacter = default(Character);
                continue;
            }

            // 整數部分只能有數字與單位；其餘（如夾在中間的「負」「點」）不可靜默略過
            if (throwError)
            {
                throw InvalidToken.UnknownCharacter(token.Value, token.Index);
            }

            return false;
        }

        if (digitStack.TryPop(out var digit2))
        {
            if (lastTinyMultiplerCharacter is Character ltm)
            {
                if (ltm.Previous is { IsUnknown: false } previousMultiplier)
                {
                    sumRoot += digit2 * previousMultiplier;
                }
                else
                {
                    sumRoot += digit2;
                }

            }
            else
            {
                if (lastLargeMultiplierCharacter is Character lhm)
                {
                    if (lastLargeMultiplierToken is { Previous: { IsZero: true } })
                    {
                        if (lastLargeMultiplierToken.Next is { IsZero: true })
                        {
                            // 1000000000
                            if (lhm.Previous is not { } previousLargeMultiplier)
                            {
                                // 最小的大數單位沒有前一級；單位表正確時不會發生
                                throw new InvalidOperationException("Large multiplier has no previous unit.");
                            }

                            sumRoot += digit2 * previousLargeMultiplier;
                        }
                        else
                        {
                            // 1000000001
                            sumRoot += digit2 * (lhm / Character.Ten);
                        }
                    }
                    else if (lastLargeMultiplierToken?.Next is { IsZero: true } nextToken)
                    {
                        // 找到下個 large multiplier token
                        FindNext:
                        if (nextToken?.Next is { IsLargeMultiplier: true } n)
                        {
                            nextToken = n;
                        }
                        else
                        {
                            if (nextToken is not null)
                            {
                                nextToken = nextToken.Next;
                                goto FindNext;
                            }
                            else
                            {
                                nextToken = null;
                            }
                        }


                        // 1000000000
                        sumRoot += digit2 * (nextToken ?? 1m);
                    }
                    else
                    {

                        sumRoot += digit2 * (lhm / Character.Ten);
                    }

                }
                else
                {
                    sumRoot += digit2;
                }
            }
        }

        while (hugeStack.TryPop(out var huge))
        {
            sumRoot += huge;
        }

        // assign
        result = sumRoot;
        return true;



        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static decimal Log10(decimal value)
        {
            // LICENSE: MIT
            // SEE: https://github.com/raminrahimzada/CSharp-Helper-Classes/issues/10
            // SOURCE: https://github.com/raminrahimzada/CSharp-Helper-Classes/blob/master/Math/DecimalMath/DecimalMath.cs


            const decimal E_INV = 0.3678794411714423215955237701614608674458111310317678m;
            const decimal LOG10_INV = 0.434294481903251827651128918916605082294397005803666566114m;
            const decimal E = 2.7182818284590452353602874713526624977572470936999595749m;

            Guard.ThrowIfLessThanOrEqual(value, decimal.Zero);

            var count = 0;
            while (value >= decimal.One)
            {
                value *= E_INV;
                count++;
            }
            while (value <= E_INV)
            {
                value *= E;
                count--;
            }

            if (--value is decimal.Zero)
            {
                return count;
            }

            var result = decimal.Zero;
            var iteration = 0;
            var y = decimal.One;
            var cacheResult = result - decimal.One;
            while (cacheResult != result &&
                iteration < 100)
            {
                iteration++;
                cacheResult = result;
                y *= -value;
                result += y / iteration;
            }

            return (count - result) * LOG10_INV;
        }
    }

    /// <summary>
    /// 解析中文數字字串
    /// </summary>
    /// <param name="str">中文數字字串，如 <c>壹佰貳拾參</c>、<c>一百二十三</c></param>
    /// <returns>解析出的數值</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> 為 <see langword="null"/></exception>
    /// <exception cref="FormatException"><paramref name="str"/> 為空白或不是合法的中文數字</exception>
    public static ChineseNumeric Parse(string str)
    {
        return Parse(str, null);
    }

    /// <summary>
    /// 解析中文數字字串
    /// </summary>
    /// <param name="str">中文數字字串，如 <c>壹佰貳拾參</c>、<c>一百二十三</c></param>
    /// <param name="formatProvider">未使用，不影響解析結果</param>
    /// <returns>解析出的數值</returns>
    /// <exception cref="ArgumentNullException"><paramref name="str"/> 為 <see langword="null"/></exception>
    /// <exception cref="FormatException"><paramref name="str"/> 為空白或不是合法的中文數字</exception>
    public static ChineseNumeric Parse(string str, IFormatProvider? formatProvider)
    {
        Guard.ThrowIfNull(str);
        _ = ParseCore(str.AsSpan(), out var result, true);
        return result;
    }



    /// <summary>
    /// 嘗試解析中文數字字串
    /// </summary>
    /// <param name="str">中文數字字串</param>
    /// <param name="value">解析出的數值；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse([NotNullWhen(true)] string? str, out ChineseNumeric value)
    {
        return TryParse(str, null, out value);
    }
    /// <summary>
    /// 嘗試解析中文數字字串
    /// </summary>
    /// <param name="str">中文數字字串</param>
    /// <param name="formatProvider">未使用，不影響解析結果</param>
    /// <param name="value">解析出的數值；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse([NotNullWhen(true)] string? str, IFormatProvider? formatProvider, out ChineseNumeric value)
    {
        return ParseCore(str.AsSpan(), out value, false);
    }

    /// <summary>
    /// 解析中文數字字串
    /// </summary>
    /// <param name="str">中文數字字串</param>
    /// <returns>解析出的數值</returns>
    /// <exception cref="FormatException"><paramref name="str"/> 為空白或不是合法的中文數字</exception>
    public static ChineseNumeric Parse(ReadOnlySpan<char> str)
    {
        return Parse(str, null);
    }
    /// <summary>
    /// 解析中文數字字串
    /// </summary>
    /// <param name="str">中文數字字串</param>
    /// <param name="formatProvider">未使用，不影響解析結果</param>
    /// <returns>解析出的數值</returns>
    /// <exception cref="FormatException"><paramref name="str"/> 為空白或不是合法的中文數字</exception>
    public static ChineseNumeric Parse(ReadOnlySpan<char> str, IFormatProvider? formatProvider)
    {
        _ = ParseCore(str, out var result, true);
        return result;
    }

    /// <summary>
    /// 嘗試解析中文數字字串
    /// </summary>
    /// <param name="str">中文數字字串</param>
    /// <param name="value">解析出的數值；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse(ReadOnlySpan<char> str, out ChineseNumeric value)
    {
        return TryParse(str, null, out value);
    }
    /// <summary>
    /// 嘗試解析中文數字字串
    /// </summary>
    /// <param name="str">中文數字字串</param>
    /// <param name="formatProvider">未使用，不影響解析結果</param>
    /// <param name="value">解析出的數值；失敗時為預設值</param>
    /// <returns>解析成功時為 <see langword="true"/></returns>
    public static bool TryParse(ReadOnlySpan<char> str, IFormatProvider? formatProvider, out ChineseNumeric value)
    {
        return ParseCore(str, out value, false);
    }
}