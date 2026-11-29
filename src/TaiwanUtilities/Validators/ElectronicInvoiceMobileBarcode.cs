// transpile from https://github.com/enylin/taiwan-id-validator/commit/6a673c608e5ec2287a58457a6dc2317f7a03f338
// license: MIT

namespace TaiwanUtilities;

using System;
using System.Text.RegularExpressions;

/// <summary>
/// 電子發票手機條碼
/// </summary>
public static partial class ElectronicInvoiceMobileBarCode
{

    /// <summary>
    /// 驗證是否為有效的電子發票手機條碼
    /// </summary>
    /// <param name="input">含開頭 <c>/</c> 共 8 碼的手機條碼，如 <c>/2134567</c></param>
    /// <returns>格式正確時為 <see langword="true"/>；<see langword="null"/> 或空白一律為 <see langword="false"/></returns>
    public static bool Validate(string input) => ValidatorUtils.MatchCore(GetEimBarcodePattern(), input);

#if NET7_0_OR_GREATER

    [GeneratedRegex(@"^\/[0-9A-Z.\-+]{7}\z", RegexOptions.Singleline)]
    private static partial Regex GetEimBarcodePattern();

#else

    private static readonly Lazy<Regex> s_eimBarcodePatternCache = new (() => new (@"^\/[0-9A-Z.\-+]{7}\z", RegexOptions.Compiled | RegexOptions.Singleline));
    private static Regex GetEimBarcodePattern() => s_eimBarcodePatternCache .Value;

#endif

}