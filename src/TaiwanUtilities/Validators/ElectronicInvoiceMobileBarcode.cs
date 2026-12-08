// transpile from https://github.com/enylin/taiwan-id-validator/commit/6a673c608e5ec2287a58457a6dc2317f7a03f338
// license: MIT

namespace TaiwanUtilities;

using System;
using System.Text.RegularExpressions;

/// <summary>
/// 電子發票手機條碼
/// </summary>
/// <remarks>
/// 由 <see cref="TaiwanIdentifiers.ElectronicInvoiceMobileBarCode"/> 取得；
/// 開頭的 <c>/</c> 加 7 碼，如 <c>/2134567</c>，沒有檢查碼
/// </remarks>
public sealed partial class ElectronicInvoiceMobileBarCode : TaiwanIdentifier
{
    private const int LENGTH = 8;

    // 開頭的斜線之後可以出現的字元
    private const string ALPHABET = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ.-+";

    internal ElectronicInvoiceMobileBarCode()
    {
    }

    private protected override bool ValidateCore(string input)
    {
        return ValidatorUtils.MatchCore(GetEimBarcodePattern(), input);
    }

    private protected override string GenerateCore(Random random)
    {
        var buffer = new char[LENGTH];
        buffer[0] = '/';

        for (var i = 1; i < LENGTH; i++)
        {
            buffer[i] = ALPHABET[random.Next(ALPHABET.Length)];
        }

        return new string(buffer);
    }


#if NET7_0_OR_GREATER

    [GeneratedRegex(@"^\/[0-9A-Z.\-+]{7}\z", RegexOptions.Singleline)]
    private static partial Regex GetEimBarcodePattern();

#else

    private static readonly Lazy<Regex> s_eimBarcodePatternCache = new (() => new (@"^\/[0-9A-Z.\-+]{7}\z", RegexOptions.Compiled | RegexOptions.Singleline));
    private static Regex GetEimBarcodePattern() => s_eimBarcodePatternCache .Value;

#endif

}