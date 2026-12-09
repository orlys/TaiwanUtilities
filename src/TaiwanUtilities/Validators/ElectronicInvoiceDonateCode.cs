// transpile from https://github.com/enylin/taiwan-id-validator/commit/6a673c608e5ec2287a58457a6dc2317f7a03f338
// license: MIT

namespace TaiwanUtilities;

using System;
using System.Text.RegularExpressions;

/// <summary>
/// 電子發票捐贈碼
/// </summary>
/// <remarks>
/// 由 <see cref="TaiwanIdentifiers.ElectronicInvoiceDonateCode"/> 取得；3 至 7 碼數字，沒有檢查碼
/// </remarks>
public sealed partial class ElectronicInvoiceDonateCode : TaiwanIdentifier
{
    private const int MIN_LENGTH = 3;
    private const int MAX_LENGTH = 7;

    internal ElectronicInvoiceDonateCode()
    {
    }

    private protected override bool ValidateCore(string input)
    {
        return ValidatorUtils.MatchCore(GetEidCodePattern(), input);
    }

    private protected override string GenerateCore(Random random)
    {
        var buffer = new char[random.Next(MIN_LENGTH, MAX_LENGTH + 1)];

        for (var i = 0; i < buffer.Length; i++)
        {
            buffer[i] = (char)('0' + random.Next(10));
        }

        return new string(buffer);
    }

#if NET7_0_OR_GREATER

    [GeneratedRegex(@"^[0-9]{3,7}\z", RegexOptions.Singleline)]
    private static partial Regex GetEidCodePattern();

#else

    private static readonly Lazy<Regex> s_eidCodePatternCache = new (() => new (@"^[0-9]{3,7}\z", RegexOptions.Compiled | RegexOptions.Singleline));
    private static Regex GetEidCodePattern() => s_eidCodePatternCache.Value;

#endif

}