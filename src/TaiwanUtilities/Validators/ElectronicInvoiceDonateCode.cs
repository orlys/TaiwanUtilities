// transpile from https://github.com/enylin/taiwan-id-validator/commit/6a673c608e5ec2287a58457a6dc2317f7a03f338
// license: MIT

namespace TaiwanUtilities;

using System;
using System.Text.RegularExpressions;

/// <summary>
/// 電子發票捐贈碼
/// </summary>
public static partial class ElectronicInvoiceDonateCode
{

    /// <summary>
    /// 驗證是否為有效的電子發票捐贈碼
    /// </summary>
    /// <param name="input">3 至 7 碼數字的捐贈碼</param>
    /// <returns>格式正確時為 <see langword="true"/>；<see langword="null"/> 或空白一律為 <see langword="false"/></returns>
    public static bool Validate(string input) => ValidatorUtils.MatchCore(GetEidCodePattern(), input);

#if NET7_0_OR_GREATER

    [GeneratedRegex(@"^[0-9]{3,7}\z", RegexOptions.Singleline)]
    private static partial Regex GetEidCodePattern();

#else

    private static readonly Lazy<Regex> s_eidCodePatternCache = new (() => new (@"^[0-9]{3,7}\z", RegexOptions.Compiled | RegexOptions.Singleline));
    private static Regex GetEidCodePattern() => s_eidCodePatternCache.Value;

#endif

}