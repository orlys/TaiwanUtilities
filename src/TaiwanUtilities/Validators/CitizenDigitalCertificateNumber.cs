// transpile from https://github.com/enylin/taiwan-id-validator/commit/6a673c608e5ec2287a58457a6dc2317f7a03f338
// license: MIT

namespace TaiwanUtilities;

using System;
using System.Text.RegularExpressions;

/// <summary>
/// 自然人憑證號碼
/// </summary>
public static partial class CitizenDigitalCertificateNumber
{
    /// <summary>
    /// 驗證是否為有效的自然人憑證號碼
    /// </summary>
    /// <param name="input">自然人憑證號碼</param>
    /// <returns>格式正確時為 <see langword="true"/>；<see langword="null"/> 或空白一律為 <see langword="false"/></returns>
    public static bool Validate(string input) => ValidatorUtils.MatchCore(GetCdcNumberPattern(), input);

#if NET7_0_OR_GREATER

    [GeneratedRegex(@"^[A-Z]{2}[0-9]{14}\z", RegexOptions.Singleline)]
    private static partial Regex GetCdcNumberPattern();

#else

    private static readonly Lazy<Regex> s_cdcNumberPatternCache = new (() => new (@"^[A-Z]{2}[0-9]{14}\z", RegexOptions.Compiled | RegexOptions.Singleline));
    private static Regex GetCdcNumberPattern() => s_cdcNumberPatternCache.Value;

#endif

}