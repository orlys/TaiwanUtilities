// transpile from https://github.com/enylin/taiwan-id-validator/commit/6a673c608e5ec2287a58457a6dc2317f7a03f338
// license: MIT

namespace TaiwanUtilities;

using System;
using System.Text.RegularExpressions;

/// <summary>
/// 自然人憑證號碼
/// </summary>
/// <remarks>
/// 由 <see cref="TaiwanIdentifiers.CitizenDigitalCertificateNumber"/> 取得；2 碼英文字母加 14 碼數字，沒有檢查碼
/// </remarks>
public sealed partial class CitizenDigitalCertificateNumber : TaiwanIdentifier
{
    private const int LETTERS = 2;
    private const int LENGTH = 16;

    internal CitizenDigitalCertificateNumber()
    {
    }

    private protected override bool ValidateCore(string input)
    {
        return ValidatorUtils.MatchCore(GetCdcNumberPattern(), input);
    }

    private protected override string GenerateCore(Random random)
    {
        var buffer = new char[LENGTH];

        for (var i = 0; i < LENGTH; i++)
        {
            buffer[i] = (i < LETTERS) ? (char)('A' + random.Next(26)) : (char)('0' + random.Next(10));
        }

        return new string(buffer);
    }

#if NET7_0_OR_GREATER

    [GeneratedRegex(@"^[A-Z]{2}[0-9]{14}\z", RegexOptions.Singleline)]
    private static partial Regex GetCdcNumberPattern();

#else

    private static readonly Lazy<Regex> s_cdcNumberPatternCache = new (() => new (@"^[A-Z]{2}[0-9]{14}\z", RegexOptions.Compiled | RegexOptions.Singleline));
    private static Regex GetCdcNumberPattern() => s_cdcNumberPatternCache.Value;

#endif

}