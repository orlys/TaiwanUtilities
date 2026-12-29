// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

/// <summary>
/// 把投遞規則字串拆成規則詞（單、雙、全、以上、以下、至…）與地址部分
/// </summary>
internal class DeliveryRuleMatcher : AddressTokenizer
{
    /// <summary>
    /// 規則 token 集合（如：全、單、雙、以上、以下等）
    /// </summary>
    internal HashSet<string> RuleTokens { get; private set; }

    /// <summary>
    /// 規則 token 正規表達式
    /// </summary>
    private static readonly Regex s_ruleTokenRegex = new Regex(
        @"及以上附號|含附號以下|含附號全|含附號|以下|以上|附號全|[連至單雙全](?=[\d全]|$)",
        RegexOptions.Compiled);

    /// <summary>
    /// 從規則字串中提取規則 token 和地址部分
    /// </summary>
    internal static (HashSet<string> RuleTokens, string AddrStr) Part(string ruleStr)
    {
        var normalized = Normalize(ruleStr);
        var ruleTokens = new HashSet<string>();

        var addrStr = s_ruleTokenRegex.Replace(normalized, m =>
        {
            var token = m.Value;
            var retval = string.Empty;

            if (token == "連")
            {
                token = string.Empty;
            }
            else if (token == "附號全")
            {
                retval = "號";
            }

            if (!string.IsNullOrEmpty(token))
            {
                ruleTokens.Add(token);
            }

            return retval;
        });

        return (ruleTokens, addrStr);
    }

    internal DeliveryRuleMatcher(string ruleStr) : base(string.Empty)
    {
        (RuleTokens, var addrStr) = Part(ruleStr);
        Tokens = Tokenize(addrStr);
    }

    public override string ToString()
    {
        return $"DeliveryRuleMatcher('{Flat()}{string.Join("", RuleTokens)}')";
    }
}