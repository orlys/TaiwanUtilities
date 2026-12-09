// transpile from https://github.com/enylin/taiwan-id-validator/commit/6a673c608e5ec2287a58457a6dc2317f7a03f338
// license: MIT

namespace TaiwanUtilities;

using System;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

/// <summary>
/// 營利事業統一編號
/// </summary>
/// <remarks>
/// 由 <see cref="TaiwanIdentifiers.UnifiedBusinessNumber"/> 取得
/// </remarks>
public sealed partial class UnifiedBusinessNumber : TaiwanIdentifier
{
    private const int LENGTH = 8;

    // 各位數的權重；乘完之後取十位數與個位數相加
    private static readonly byte[] s_weights = [1, 2, 1, 2, 1, 2, 4, 1];

    internal UnifiedBusinessNumber()
    {
    }

    /// <summary>
    /// 驗證是否為有效的營利事業統一編號，可指定改用舊規則
    /// </summary>
    /// <remarks>
    /// 財政部自 2023 年起將檢查邏輯由「可被 10 整除」放寬為「可被 5 整除」以擴充號碼容量；
    /// 不指定規則的 <see cref="TaiwanIdentifier.Validate(string?)"/> 採新規則，舊規則核發的號碼同樣能通過
    /// </remarks>
    /// <param name="input">8 碼數字的統一編號</param>
    /// <param name="applyOldRules">為 <see langword="true"/> 時改用舊規則（可被 10 整除），會拒絕只符合新規則的號碼</param>
    /// <returns>格式與檢查碼皆正確時為 <see langword="true"/>；<see langword="null"/> 或空白一律為 <see langword="false"/></returns>
    public bool Validate(string? input, bool applyOldRules)
    {
        return
            !string.IsNullOrWhiteSpace(input) &&
            ValidatorUtils.MatchCore(GetBaNumberPattern(), input!) &&
            ValidateChecksum(input!, applyOldRules);
    }

    private protected override bool ValidateCore(string input)
    {
        return Validate(input, applyOldRules: false);
    }

    // 產生可被 10 整除的號碼，新舊規則都能通過
    private protected override string GenerateCore(Random random)
    {
        var buffer = new char[LENGTH];
        var checksum = default(int);

        for (var i = 0; i < (LENGTH - 1); i++)
        {
            var digit = random.Next(10);
            buffer[i] = (char)('0' + digit);
            checksum += Fusion(buffer[i], s_weights[i]);
        }

        // 最後一碼的權重是 1，直接補到 10 的倍數
        buffer[LENGTH - 1] = (char)('0' + ((10 - (checksum % 10)) % 10));

        return new string(buffer);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | (MethodImplOptions)512)]
    private static bool ValidateChecksum(string input, bool applyOldRules)
    {
        var checksum = default(int);

        for (var i = 0; i < LENGTH; i++)
        {
            checksum += Fusion(input[i], s_weights[i]);
        }

        var divisor = applyOldRules ? 10 : 5;

        if (checksum % divisor is 0)
        {
            return true;
        }

        // 第 7 碼是 7 時乘積為 28，2 + 8 = 10 可以再取 1 或 0，兩種算法有一種成立即可
        return (input[6] is '7') && ((checksum + 1) % divisor is 0);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining | (MethodImplOptions)512)]
    private static int Fusion(char c, byte @base)
    {
        var n = (byte)(c - '0') * @base;
        return (n % 10) + (n / 10);
    }

#if NET7_0_OR_GREATER

    [GeneratedRegex(@"^[0-9]{8}\z", RegexOptions.Singleline)]
    private static partial Regex GetBaNumberPattern();

#else

    private static readonly Lazy<Regex> s_baNumberPatternCache = new (() => new (@"^[0-9]{8}\z", RegexOptions.Compiled | RegexOptions.Singleline));
    private static Regex GetBaNumberPattern() => s_baNumberPatternCache.Value;

#endif

}
