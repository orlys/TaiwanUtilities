// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

using System;
using System.Collections.Generic;

using TaiwanUtilities.Internals;

/// <summary>
/// 台灣郵遞區號查詢工具
/// </summary>
public static class ZipCode
{
    /// <summary>
    /// 套件內嵌的中華郵政資料版本
    /// </summary>
    /// <remarks>
    /// 資料每季由 CI 依中華郵政公布的檔案自動更新並隨套件發佈，執行期不會變動
    /// </remarks>
    public static PostalDatabaseVersionInfo DataVersion { get; } = new()
    {
        Version = PostalData.GeneratedDate,
        RecordCount = PostalData.RecordCount,
    };

    /// <summary>
    /// 查詢地址的郵遞區號
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><description>地址開頭的 3 碼或 6 碼郵遞區號（<c>110</c>、<c>110204</c>、<c>110-204</c>）與「臺灣」「臺灣省」「中華民國」，後面接縣市時會先拿掉，只照地址查，寫的郵遞區號不影響結果；要比對寫的郵遞區號請用 <see cref="ValidateAddress(string)"/>。</description></item>
    /// <item><description>沒有門牌時，只有整條路都是同一個郵遞區號才查得到；路依門牌分成好幾個郵遞區號時（<c>臺北市信義區市府路</c>）回傳 <see cref="ZipCodeNotFoundResult"/>。</description></item>
    /// </list>
    /// </remarks>
    /// <param name="address">台灣地址字串</param>
    /// <returns>查到時為 <see cref="ZipCodeFoundResult"/>，查不到時為 <see cref="ZipCodeNotFoundResult"/></returns>
    public static ZipCodeResult Find(string address)
    {
        var addr = PostalAddress.ParseLenient(address);
        if (string.IsNullOrWhiteSpace(address))
        {
            return ZipCodeResult.NotFound(addr);
        }

        var found = PostalRulesEngine.Find(addr);
        if ((found is null) && (addr.NormalizedAddress is { Length: > 0 }))
        {
            found = FindByExactTextMatch(addr);
        }

        if (found is null)
        {
            // 規則與特殊地區的完整比對都沒有命中
            return ZipCodeResult.NotFound(addr);
        }

        return found;
    }

    /// <summary>
    /// 驗證地址是否合法且門牌號碼在合理範圍內
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><description>地址要寫到門牌：只寫到路名時，即使 <see cref="Find(string)"/> 查得到（整條路同一個郵遞區號），驗證仍以 <see cref="PostalValidationFailureReason.NumberRuleMismatch"/> 失敗。</description></item>
    /// <item><description>地址開頭寫的郵遞區號（3 碼或 6 碼）不影響驗證結果；和查到的郵遞區號不一致時驗證照樣通過，<see cref="PostalValidationResult.Messages"/> 多一則說明。</description></item>
    /// </list>
    /// </remarks>
    /// <param name="address">完整地址字串</param>
    /// <returns>驗證結果，包含是否有效、郵遞區號、錯誤訊息等</returns>
    public static PostalValidationResult ValidateAddress(string address)
    {
        var addr = PostalAddress.ParseLenient(address);
        var normalized = addr?.NormalizedAddress ?? address;

        if (addr == null || string.IsNullOrEmpty(addr.City))
        {
            var msg = string.IsNullOrWhiteSpace(address) ? "地址不能為空" : "地址格式無效";
            return Fail(PostalValidationFailureReason.InvalidFormat, normalized, msg);
        }

        // Build key with section (same logic as PostalRulesEngine.Find)
        var road = addr.Road ?? string.Empty;
        if (addr.Section is { Length: > 0 } addressSection)
        {
            road = road + PostalRulesEngine.ToChineseSection(addressSection);
        }

        // 複合路名鍵以完整原生鍵優先查詢（未拆解時 RoadKey == road，行為不變）
        PostalRuleSet ruleSet = default;
        bool found = false;
        if (!string.IsNullOrEmpty(addr.RoadKey))
            found = PostalLookup.TryFind(addr.City, addr.District, addr.RoadKey, out ruleSet);
        if (!found)
            found = PostalLookup.TryFind(addr.City, addr.District, road, out ruleSet);
        if (!found && !string.IsNullOrEmpty(road))
        {
            var chineseRoad = PostalRulesEngine.ArabicToChineseInRoad(road);
            if (!ReferenceEquals(chineseRoad, road))
                found = PostalLookup.TryFind(addr.City, addr.District, chineseRoad, out ruleSet);
        }

        if (!found && string.IsNullOrEmpty(addr.Road))
        {
            if (!string.IsNullOrEmpty(addr.Locality))
                found = PostalLookup.TryFind(addr.City, addr.District, addr.Locality, out ruleSet);
            if (!found && !string.IsNullOrEmpty(addr.Village) && !string.IsNullOrEmpty(addr.Locality))
                found = PostalLookup.TryFind(addr.City, addr.District, addr.Village + addr.Locality, out ruleSet);
            if (!found && !string.IsNullOrEmpty(addr.Village))
                found = PostalLookup.TryFind(addr.City, addr.District, addr.Village, out ruleSet);

            // 郵局有時只用村里名去掉村／里當路名鍵（如 嘉義市東區 後湖）；單字村里去掉後是空鍵，不查
            if (!found && (addr.Village is { Length: > 1 }))
            {
                found = PostalLookup.TryFind(addr.City, addr.District, addr.Village[..^1], out ruleSet);
            }
        }

        if (!found)
        {
            if (!PostalRulesEngine.CityExists(addr.City!))
                return Fail(PostalValidationFailureReason.AddressNotFound, normalized, "找不到此地址");
            if (!string.IsNullOrEmpty(addr.District) && !PostalRulesEngine.DistrictExists(addr.City!, addr.District!))
                return Fail(PostalValidationFailureReason.DistrictNotFound, normalized, "找不到此行政區");
            return Fail(PostalValidationFailureReason.RoadNotFound, normalized, "找不到此街道");
        }

        if (!addr.Number.HasValue)
        {
            return Fail(PostalValidationFailureReason.NumberRuleMismatch, normalized, "地址缺少門牌號碼");
        }

        int lane      = addr.LaneNumber ?? 0;
        int alley     = addr.AlleyNumber ?? 0;
        int subNumber = (addr.SubNumbers != null && addr.SubNumbers.Count > 0)
                        ? addr.SubNumbers[0] : 0;

        if (!ruleSet.TryMatch(addr.Number.Value, subNumber, lane, PostalAddress.GetSubNumber(addr.Lane), alley, PostalAddress.GetSubNumber(addr.Alley), addr.GetFloorNumber(), out int matched))
        {
            return Fail(PostalValidationFailureReason.NumberOutOfRange, normalized, "門牌號碼不在任何投遞規則範圍內");
        }

        var zipCode = PostalData.ZipCodePool[ruleSet.ZipCodeIndex(matched)];
        var messages = new List<string> { "驗證通過" };

        // 寫 3 碼比前 3 碼、寫 6 碼比整組；比的是比對到的投遞範圍，不是行政區的區號
        if ((addr.WrittenZipCode is { } written) && !zipCode.StartsWith(written, StringComparison.Ordinal))
        {
            messages.Add($"地址開頭的郵遞區號 {written} 和查到的 {zipCode} 不一致");
        }

        return new PostalValidationResult
        {
            IsValid = true,
            ZipCode = zipCode,
            NormalizedAddress = normalized,
            Messages = messages
        };
    }

    /// <summary>
    /// 取得地址的所有可能投遞規則
    /// </summary>
    /// <param name="address">地址字串</param>
    /// <returns>郵遞區號和投遞規則的清單</returns>
    internal static IReadOnlyList<ZipCodeDeliveryRule> GetDeliveryRules(string address)
    {
        var addr = PostalAddress.ParseLenient(address);
        if (addr == null || (string.IsNullOrEmpty(addr.Road) && string.IsNullOrEmpty(addr.RoadKey)))
        {
            return new List<ZipCodeDeliveryRule>();
        }

        // Same road normalization as Find/ValidateAddress: append section,
        // fall back to Chinese ordinals (Parse normalizes "四維三路" → "四維3路" but DBF stores Chinese)
        var road = addr.Road ?? string.Empty;
        if (!string.IsNullOrEmpty(addr.Section))
            road += PostalRulesEngine.ToChineseSection(addr.Section!);

        // 複合路名鍵以完整原生鍵優先查詢（未拆解時 RoadKey == road，行為不變）
        PostalRuleSet ruleSet = default;
        bool found = false;
        if (!string.IsNullOrEmpty(addr.RoadKey))
            found = PostalLookup.TryFind(addr.City, addr.District, addr.RoadKey, out ruleSet);
        if (!found)
            found = PostalLookup.TryFind(addr.City, addr.District, road, out ruleSet);
        if (!found)
        {
            var chineseRoad = PostalRulesEngine.ArabicToChineseInRoad(road);
            if (ReferenceEquals(chineseRoad, road) ||
                !PostalLookup.TryFind(addr.City, addr.District, chineseRoad, out ruleSet))
            {
                return new List<ZipCodeDeliveryRule>();
            }
        }

        var result = new List<ZipCodeDeliveryRule>(ruleSet.Count);

        // 範圍迄點拆出的附號段整列沿用範圍的 SCOOP、郵遞區號、收件單位與投遞局，同一組只列一次，產生器才不會多抽那段範圍
        var listed = new HashSet<(int Scope, int ZipCode, int Department, int Office)>();
        for (int i = 0; i < ruleSet.Count; i++)
        {
            if (!listed.Add((ruleSet.ScopeIndex(i), ruleSet.ZipCodeIndex(i), ruleSet.DeptIndex(i), ruleSet.OfficeIndex(i))))
            {
                continue;
            }

            var zipCode  = PostalData.ZipCodePool[ruleSet.ZipCodeIndex(i)];
            var scopeStr = ruleSet.ScopeIndex(i) > 0 ? PostalData.Scopes[ruleSet.ScopeIndex(i)] : "全";
            try
            {
                var parsed = PostalDeliveryRule.Parse(scopeStr);

                // 巷弄從結構化欄位填入（scope 文字解析不含巷弄）
                if (ruleSet.HasLane(i))
                {
                    parsed.LaneStart = ruleSet.LaneStart(i);
                    parsed.LaneEnd   = ruleSet.LaneEnd(i);
                }
                if (ruleSet.HasAlley(i))
                {
                    parsed.AlleyStart = ruleSet.AlleyStart(i);
                    parsed.AlleyEnd   = ruleSet.AlleyEnd(i);
                }

                result.Add(new ZipCodeDeliveryRule(zipCode, parsed));
            }
            catch
            {
                // 忽略規則解析失敗
            }
        }

        return result;
    }

    /// <summary>
    /// 取得地址候選清單（詳細版，包含郵遞區號和地址組件）
    /// </summary>
    /// <param name="partialAddress">部分地址</param>
    /// <param name="maxResults">最大返回數量（預設 10）</param>
    /// <returns>候選地址清單（包含郵遞區號和組件）</returns>
    public static IReadOnlyList<PostalAddressSuggestion> GetSuggestions(string partialAddress, int maxResults = 10)
    {
        if (string.IsNullOrWhiteSpace(partialAddress))
        {
            return new List<PostalAddressSuggestion>();
        }

        var normalized = AddressTokenizer.Normalize(partialAddress);
        var matches = new List<(int City, int District, int Group)>();
        PostalLookup.CollectPrefixMatches(normalized, maxResults, matches);

        var results = new List<PostalAddressSuggestion>(matches.Count);
        foreach (var (city, district, group) in matches)
        {
            // 命中才組出完整地址字串
            var fullAddress = string.Concat(
                PostalData.CityNames[city],
                PostalData.DistrictNames[district],
                PostalLookup.GetRoad(group));
            var zipCode = PostalData.ZipCodePool[PostalLookup.GetRuleSet(group).ZipCodeIndex(0)];
            results.Add(new PostalAddressSuggestion(fullAddress, zipCode, PostalAddress.ParseLenient(fullAddress)));
        }

        return results;
    }

    // 沒寫門牌的地址（如「高雄市旗津區東沙」）：串接後的鍵與正規化後的輸入完全相同才算命中，
    // 而且整條路只有一個郵遞區號才回傳；有好幾個時要門牌才分得出來，算查不到
    private static ZipCodeFoundResult? FindByExactTextMatch(PostalAddress address)
    {
        var group = PostalLookup.FindGroupByFullText(address.NormalizedAddress);
        if (group < 0)
        {
            return null;
        }

        var ruleSet = PostalLookup.GetRuleSet(group);
        var zipCodeIndex = ruleSet.ZipCodeIndex(0);
        for (var i = 1; i < ruleSet.Count; i++)
        {
            if (ruleSet.ZipCodeIndex(i) != zipCodeIndex)
            {
                return null;
            }
        }

        return ZipCodeResult.Found(address, PostalData.ZipCodePool[zipCodeIndex], address.NormalizedAddress);
    }

    private static PostalValidationResult Fail(PostalValidationFailureReason reason, string normalized, string message)
        => new PostalValidationResult
        {
            IsValid = false,
            NormalizedAddress = normalized,
            FailureReason = reason,
            Messages = new List<string> { message }
        };
}
