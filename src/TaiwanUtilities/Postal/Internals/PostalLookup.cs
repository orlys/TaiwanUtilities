// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities.Internals;

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

/// <summary>
/// 郵遞規則查詢入口：對 PostalData 的階層資料做三層二分搜尋
/// （縣市 → 行政區 → 路名）。熱路徑零配置：路名比對直接掃
/// RoadBlob 字元，不建立字串、不串接鍵、不算 hash。
/// </summary>
internal static class PostalLookup
{
    internal static int GroupCount => PostalData.RoadOffsets.Length - 1;

    /// <summary>取得第 group 組規則的視圖。</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static PostalRuleSet GetRuleSet(int group)
    {
        int start = PostalData.GroupRuleOffsets[group];
        return new PostalRuleSet(start, PostalData.GroupRuleOffsets[group + 1] - start);
    }

    /// <summary>取得第 group 組的路名（配置字串；僅供列舉／除錯，熱路徑不呼叫）。</summary>
    internal static string GetRoad(int group)
    {
        int start = PostalData.RoadOffsets[group];
        return PostalData.RoadBlob.Substring(start, PostalData.RoadOffsets[group + 1] - start);
    }

    /// <summary>取得第 group 組的官方英文路名（配置字串；英文地址格式化用）。</summary>
    internal static string GetEnglishRoad(int group)
    {
        int start = PostalData.EnglishRoadOffsets[group];
        return PostalData.EnglishRoadBlob.Substring(start, PostalData.EnglishRoadOffsets[group + 1] - start);
    }

    internal static bool TryFind(string? city, string? district, string? road, out PostalRuleSet ruleSet)
    {
        int g = FindGroup(city, district, road);
        if (g < 0)
        {
            ruleSet = default;
            return false;
        }
        ruleSet = GetRuleSet(g);
        return true;
    }

    /// <summary>
    /// 找出「縣市＋行政區＋路名」串接後恰好等於 <paramref name="text"/> 的群組
    /// </summary>
    /// <remarks>
    /// 供斷詞器切不出縣市／行政區／路名的特殊地區（南海諸島、釣魚臺）使用
    /// 只走訪縣市與行政區名稱，路名以二分搜尋查詢，不列舉全部路名
    /// </remarks>
    /// <returns>群組索引；找不到時為 <c>-1</c></returns>
    internal static int FindGroupByFullText(string text)
    {
        var cityNames = PostalData.CityNames;
        var districtNames = PostalData.DistrictNames;

        for (var c = 0; c < cityNames.Length; c++)
        {
            var city = cityNames[c];
            if (!text.StartsWith(city, StringComparison.Ordinal))
            {
                continue;
            }

            for (var d = PostalData.CityDistrictOffsets[c]; d < PostalData.CityDistrictOffsets[c + 1]; d++)
            {
                var district = districtNames[d];
                var roadStart = city.Length + district.Length;
                if ((text.Length < roadStart) ||
                    (string.CompareOrdinal(text, city.Length, district, 0, district.Length) is not 0))
                {
                    continue;
                }

                var group = FindRoad(
                    PostalData.DistrictGroupOffsets[d],
                    PostalData.DistrictGroupOffsets[d + 1],
                    text.Substring(roadStart));
                if (group >= 0)
                {
                    return group;
                }
            }
        }

        return -1;
    }

    /// <summary>
    /// 依列舉順序收集「縣市＋行政區＋路名」與 <paramref name="text"/> 互為前綴的群組
    /// </summary>
    /// <remarks>
    /// 先以縣市名、行政區名剪枝，路名直接對 <c>RoadBlob</c> 做 span 比對；命中之前不建立任何字串
    /// </remarks>
    internal static void CollectPrefixMatches(
        string text,
        int maxResults,
        List<(int City, int District, int Group)> results)
    {
        var cityNames = PostalData.CityNames;
        var districtNames = PostalData.DistrictNames;
        var roadBlob = PostalData.RoadBlob.AsSpan();
        var roadOffsets = PostalData.RoadOffsets;

        for (var c = 0; c < cityNames.Length; c++)
        {
            if (!TryConsumeName(text.AsSpan(), cityNames[c].AsSpan(), out var afterCity))
            {
                continue;
            }

            for (var d = PostalData.CityDistrictOffsets[c]; d < PostalData.CityDistrictOffsets[c + 1]; d++)
            {
                if (!TryConsumeName(afterCity, districtNames[d].AsSpan(), out var afterDistrict))
                {
                    continue;
                }

                for (var g = PostalData.DistrictGroupOffsets[d]; g < PostalData.DistrictGroupOffsets[d + 1]; g++)
                {
                    if (results.Count >= maxResults)
                    {
                        return;
                    }

                    var road = roadBlob.Slice(roadOffsets[g], roadOffsets[g + 1] - roadOffsets[g]);
                    if (TryConsumeName(afterDistrict, road, out _))
                    {
                        results.Add((c, d, g));
                    }
                }
            }
        }
    }

    // remaining 與 name 互為前綴時成立；rest 是 remaining 扣掉 name 之後還沒比對的部分
    private static bool TryConsumeName(
        ReadOnlySpan<char> remaining,
        ReadOnlySpan<char> name,
        out ReadOnlySpan<char> rest)
    {
        if (remaining.Length <= name.Length)
        {
            rest = default;
            return StartsWithTaiEquivalent(name, remaining);
        }

        rest = remaining.Slice(name.Length);
        return StartsWithTaiEquivalent(remaining, name);
    }

    // 「台」與「臺」視為同一個字：資料用「臺北市」，使用者多半打「台北市」
    private static bool StartsWithTaiEquivalent(ReadOnlySpan<char> text, ReadOnlySpan<char> prefix)
    {
        for (var i = 0; i < prefix.Length; i++)
        {
            var actual = text[i];
            var expected = prefix[i];
            var isSameTai = (actual is '台' or '臺') && (expected is '台' or '臺');
            if ((actual != expected) && !isSameTai)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>回傳群組索引，-1 = 找不到。</summary>
    internal static int FindGroup(string? city, string? district, string? road)
    {
        if (string.IsNullOrEmpty(city) || string.IsNullOrEmpty(district) || road == null)
        {
            return -1;
        }

        int c = FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city!);
        if (c < 0) return -1;

        int d = FindName(PostalData.DistrictNames,
            PostalData.CityDistrictOffsets[c], PostalData.CityDistrictOffsets[c + 1], district!);
        if (d < 0) return -1;

        return FindRoad(PostalData.DistrictGroupOffsets[d], PostalData.DistrictGroupOffsets[d + 1], road);
    }

    /// <summary>回傳縣市、行政區索引；false = 找不到。</summary>
    internal static bool TryFindDistrictIndexed(
        string? city,
        string? district,
        out int cityIdx,
        out int districtIdx)
    {
        cityIdx = -1;
        districtIdx = -1;

        if (string.IsNullOrEmpty(city) || string.IsNullOrEmpty(district))
        {
            return false;
        }

        cityIdx = FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city!);
        if (cityIdx < 0) return false;

        districtIdx = FindName(PostalData.DistrictNames,
            PostalData.CityDistrictOffsets[cityIdx], PostalData.CityDistrictOffsets[cityIdx + 1], district!);
        return districtIdx >= 0;
    }

    /// <summary>回傳縣市、行政區、群組索引；false = 找不到。</summary>
    internal static bool TryFindIndexed(
        string? city,
        string? district,
        string? road,
        out int cityIdx,
        out int districtIdx,
        out int groupIdx)
    {
        groupIdx = -1;

        if (road == null || !TryFindDistrictIndexed(city, district, out cityIdx, out districtIdx))
        {
            cityIdx = -1;
            districtIdx = -1;
            return false;
        }

        groupIdx = FindRoad(PostalData.DistrictGroupOffsets[districtIdx], PostalData.DistrictGroupOffsets[districtIdx + 1], road);
        return groupIdx >= 0;
    }

    /// <summary>
    /// 在指定縣市底下，找出從 text[index] 起與已知區名最長匹配的長度（字元數，0 = 無匹配）。
    /// 斷詞時以資料庫的區清單為準切出行政區，避免「前鎮區」「新市區」這類內部含
    /// 市/鎮/鄉 的區名被 regex 在內部單位字處誤切。零配置比對。
    /// </summary>
    internal static int MatchLongestDistrict(string? city, string text, int index)
    {
        if (string.IsNullOrEmpty(city) || string.IsNullOrEmpty(text) || index >= text.Length)
        {
            return 0;
        }

        int c = FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city!);
        if (c < 0) return 0;

        var names = PostalData.DistrictNames;
        int lo = PostalData.CityDistrictOffsets[c];
        int hi = PostalData.CityDistrictOffsets[c + 1];
        int avail = text.Length - index;
        int best = 0;

        for (int d = lo; d < hi; d++)
        {
            int len = names[d].Length;
            if (len > best && len <= avail &&
                RegionMatchesTaiEquivalent(text, index, names[d], len))
            {
                best = len;
            }
        }
        return best;
    }

    /// <summary>
    /// 以詞幹比對行政區：區名去掉最後一字為詞幹（至少 2 字），輸入中詞幹後緊接 市/鎮/鄉/區 即命中，
    /// 用來接受改制前的舊寫法（如 板橋市 → 板橋區）。取最長詞幹，零配置。
    /// </summary>
    /// <remarks>詞幹後接「市場」不算命中，保住省略行政區的市場地名（如 苓雅市場）</remarks>
    /// <param name="district">命中的行政區在 <c>PostalData.DistrictNames</c> 的索引，未命中為 -1。</param>
    /// <returns>消耗的輸入字元數（詞幹＋1），未命中為 0。</returns>
    internal static int MatchDistrictByStem(string? city, string text, int index, out int district)
    {
        district = -1;
        if (string.IsNullOrEmpty(city) || string.IsNullOrEmpty(text) || index >= text.Length)
        {
            return 0;
        }

        var c = FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city!);
        if (c < 0)
        {
            return 0;
        }

        var names = PostalData.DistrictNames;
        var lo = PostalData.CityDistrictOffsets[c];
        var hi = PostalData.CityDistrictOffsets[c + 1];
        var avail = text.Length - index;
        var bestStem = 0;

        for (var d = lo; d < hi; d++)
        {
            var stem = names[d].Length - 1;
            if ((stem > bestStem) &&
                (stem >= 2) &&
                (stem < avail) &&
                (text[index + stem] is '市' or '鎮' or '鄉' or '區') &&
                !IsMarketAt(text, index + stem) &&
                RegionMatchesTaiEquivalent(text, index, names[d], stem))
            {
                bestStem = stem;
                district = d;
            }
        }

        return (bestStem == 0) ? 0 : (bestStem + 1);
    }

    // text[unitIndex] 起是「市場」
    private static bool IsMarketAt(string text, int unitIndex)
    {
        return (text[unitIndex] == '市') && ((unitIndex + 1) < text.Length) && (text[unitIndex + 1] == '場');
    }

    /// <summary>
    /// 在指定縣市行政區底下，找出從 text[index] 起與已知路名最長匹配的長度
    /// （消耗的輸入字元數，0 = 無匹配）。路名以資料庫 RoadBlob 為準，
    /// 避免 regex 在「鐵路街」「忠孝東路一段」這類內部含路/街/道/段
    /// 的名稱中途切斷。比對時接受 Normalize 後的阿拉伯數字序號。
    /// </summary>
    /// <param name="bestGroup">最長匹配路名的群組索引，未命中為 -1</param>
    internal static int MatchLongestRoad(string? city, string? district, string text, int index, out int bestGroup)
    {
        bestGroup = -1;
        if (string.IsNullOrEmpty(city) || string.IsNullOrEmpty(district) ||
            string.IsNullOrEmpty(text) || index >= text.Length)
        {
            return 0;
        }

        var c = FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city!);
        if (c < 0)
        {
            return 0;
        }

        var d = FindName(PostalData.DistrictNames,
            PostalData.CityDistrictOffsets[c], PostalData.CityDistrictOffsets[c + 1], district!);
        if (d < 0)
        {
            return 0;
        }

        var lo = PostalData.DistrictGroupOffsets[d];
        var hi = PostalData.DistrictGroupOffsets[d + 1];
        var best = 0;

        for (var g = lo; g < hi; g++)
        {
            if (TryMatchBlobRoadPrefix(text, index, g, out var consumed) && (consumed > best))
            {
                best = consumed;
                bestGroup = g;
            }
        }

        return best;
    }

    /// <summary>
    /// 在指定縣市行政區的路名錯字別名表中，找出從 text[index] 起最長匹配的別名，
    /// 回傳消耗的輸入字元數（0 = 無匹配），<paramref name="group"/> 為其正名的群組索引。零配置。
    /// </summary>
    internal static int MatchLongestRoadAlias(string? city, string? district, string text, int index, out int group)
    {
        group = -1;
        if (string.IsNullOrEmpty(city) || string.IsNullOrEmpty(district) ||
            string.IsNullOrEmpty(text) || index >= text.Length)
        {
            return 0;
        }

        var c = FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city!);
        if (c < 0)
        {
            return 0;
        }

        var d = FindName(PostalData.DistrictNames,
            PostalData.CityDistrictOffsets[c], PostalData.CityDistrictOffsets[c + 1], district!);
        if (d < 0)
        {
            return 0;
        }

        var best = 0;
        for (var i = PostalData.DistrictRoadAliasOffsets[d]; i < PostalData.DistrictRoadAliasOffsets[d + 1]; i++)
        {
            if (TryMatchBlobPrefix(text, index, PostalData.RoadAliasBlob,
                    PostalData.RoadAliasOffsets[i], PostalData.RoadAliasOffsets[i + 1], out var consumed) &&
                (consumed > best))
            {
                best = consumed;
                group = PostalData.RoadAliasTargets[i];
            }
        }

        return best;
    }

    /// <summary>
    /// 在指定縣市行政區的村里與村里別名中，找出從 text[index] 起最長匹配者，
    /// 回傳消耗的輸入字元數（0 = 無匹配），<paramref name="village"/> 為全域村里索引。零配置。
    /// </summary>
    /// <remarks>正名的最後一字在村／里／裡之間等價，別名須整串相符；同長時正名優先。</remarks>
    internal static int MatchLongestVillage(string? city, string? district, string text, int index, out int village)
    {
        village = -1;
        if (string.IsNullOrEmpty(city) || string.IsNullOrEmpty(district) ||
            string.IsNullOrEmpty(text) || (index >= text.Length))
        {
            return 0;
        }

        var c = FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city!);
        if (c < 0)
        {
            return 0;
        }

        var d = FindName(PostalData.DistrictNames,
            PostalData.CityDistrictOffsets[c], PostalData.CityDistrictOffsets[c + 1], district!);
        if (d < 0)
        {
            return 0;
        }

        var best = 0;
        for (var i = PostalData.DistrictVillageOffsets[d]; i < PostalData.DistrictVillageOffsets[d + 1]; i++)
        {
            // 最後一字（村／里）不交給 blob 比對，改以村／里／裡等價另外判斷
            if (TryMatchBlobPrefix(text, index, PostalData.VillageBlob,
                    PostalData.VillageOffsets[i], PostalData.VillageOffsets[i + 1] - 1, out var stem) &&
                ((stem + 1) > best) &&
                ((index + stem) < text.Length) &&
                (text[index + stem] is '村' or '里' or '裡'))
            {
                best = stem + 1;
                village = i;
            }
        }

        // 別名要比正名更長才採用，同長時正名優先
        for (var i = PostalData.DistrictVillageAliasOffsets[d]; i < PostalData.DistrictVillageAliasOffsets[d + 1]; i++)
        {
            if (TryMatchBlobPrefix(text, index, PostalData.VillageAliasBlob,
                    PostalData.VillageAliasOffsets[i], PostalData.VillageAliasOffsets[i + 1], out var consumed) &&
                (consumed > best))
            {
                best = consumed;
                village = PostalData.VillageAliasTargets[i];
            }
        }

        return best;
    }

    /// <summary>取得第 village 個村里的正名（配置字串）。</summary>
    internal static string GetVillage(int village)
    {
        var start = PostalData.VillageOffsets[village];
        return PostalData.VillageBlob.Substring(start, PostalData.VillageOffsets[village + 1] - start);
    }

    /// <summary>取得第 village 個村里的官方英文名稱（含「Vil.」，配置字串）。</summary>
    internal static string GetEnglishVillage(int village)
    {
        var start = PostalData.EnglishVillageOffsets[village];
        return PostalData.EnglishVillageBlob.Substring(start, PostalData.EnglishVillageOffsets[village + 1] - start);
    }

    /// <summary>
    /// 在指定縣市行政區底下，找出 <paramref name="road"/>（已是資料庫原生路名鍵）
    /// 最長的「真前綴」，條件是：該前綴本身也是同區的獨立 group，且以路型字
    /// （路/街/道/段/巷/弄/衖/線）結尾。用於把「規則裡包著別的規則」的複合鍵
    /// （如 中正路一段篤行三村＝中正路一段＋篤行三村）拆出前綴路段與尾段附加資訊。
    /// 判準完全來自資料庫是否存在該前綴規則，非啟發式猜測。回傳前綴字元長度，0＝無。
    /// </summary>
    internal static int LongestNestedRoadPrefix(string? city, string? district, string road)
    {
        if (string.IsNullOrEmpty(city) || string.IsNullOrEmpty(district) || string.IsNullOrEmpty(road))
        {
            return 0;
        }

        int c = FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city!);
        if (c < 0) return 0;

        int d = FindName(PostalData.DistrictNames,
            PostalData.CityDistrictOffsets[c], PostalData.CityDistrictOffsets[c + 1], district!);
        if (d < 0) return 0;

        int lo = PostalData.DistrictGroupOffsets[d];
        int hi = PostalData.DistrictGroupOffsets[d + 1];
        int best = 0;

        for (int g = lo; g < hi; g++)
        {
            int glen = PostalData.RoadOffsets[g + 1] - PostalData.RoadOffsets[g];
            if (glen < 2 || glen >= road.Length || glen <= best) continue;
            if (!IsRoadMarker(road[glen - 1])) continue;
            if (IsBlobRoadPrefixOf(road, glen, g)) best = glen;
        }

        return best;
    }

    private static bool IsRoadMarker(char ch)
        => ch is '路' or '街' or '道' or '段' or '巷' or '弄' or '衖' or '線';

    private static bool IsBlobRoadPrefixOf(string road, int len, int group)
    {
        var blob = PostalData.RoadBlob;
        int start = PostalData.RoadOffsets[group];
        for (int i = 0; i < len; i++)
        {
            if (road[i] != blob[start + i]) return false;
        }
        return true;
    }

    internal static bool CityExists(string city)
        => FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city) >= 0;

    internal static bool DistrictExists(string city, string district)
    {
        int c = FindName(PostalData.CityNames, 0, PostalData.CityNames.Length, city);
        return c >= 0 && FindName(PostalData.DistrictNames,
            PostalData.CityDistrictOffsets[c], PostalData.CityDistrictOffsets[c + 1], district) >= 0;
    }

    /// <summary>
    /// 依序列舉所有群組（縣市、行政區、路名、群組索引）。
    /// 路名字串於列舉時才物化。
    /// </summary>
    internal static IEnumerable<(string City, string District, string Road, int GroupIndex)> EnumerateGroups()
    {
        var cityDistrictOffsets  = PostalData.CityDistrictOffsets;
        var districtGroupOffsets = PostalData.DistrictGroupOffsets;

        for (int c = 0; c < PostalData.CityNames.Length; c++)
        {
            var city = PostalData.CityNames[c];
            for (int d = cityDistrictOffsets[c]; d < cityDistrictOffsets[c + 1]; d++)
            {
                var district = PostalData.DistrictNames[d];
                for (int g = districtGroupOffsets[d]; g < districtGroupOffsets[d + 1]; g++)
                {
                    yield return (city, district, GetRoad(g), g);
                }
            }
        }
    }

    /// <summary>
    /// 查詢結構化投遞規則
    /// </summary>
    internal static List<PostalRule> QueryPostalRules(string city, string area, string road)
    {
        if (!TryFind(city, area, road, out var ruleSet))
        {
            return new List<PostalRule>();
        }

        var result = new List<PostalRule>(ruleSet.Count);
        for (int i = 0; i < ruleSet.Count; i++)
        {
            result.Add(ToPostalRule(ruleSet, i));
        }

        return result;
    }

    /// <summary>
    /// 把規則組的第 <paramref name="index"/> 條轉成結構化投遞規則
    /// </summary>
    internal static PostalRule ToPostalRule(PostalRuleSet ruleSet, int index)
    {
        return new PostalRule
        {
            ZipCode    = PostalData.ZipCodePool[ruleSet.ZipCodeIndex(index)],
            LaneStart  = ruleSet.HasLane(index)  ? ruleSet.LaneStart(index)  : (int?)null,
            LaneEnd    = ruleSet.HasLane(index)  ? ruleSet.LaneEnd(index)    : (int?)null,
            AlleyStart = ruleSet.HasAlley(index) ? ruleSet.AlleyStart(index) : (int?)null,
            AlleyEnd   = ruleSet.HasAlley(index) ? ruleSet.AlleyEnd(index)   : (int?)null,
            NumberStart    = ruleSet.NumberStart(index) > 0            ? ruleSet.NumberStart(index) : (int?)null,
            NumberEnd      = ruleSet.NumberEnd(index) < int.MaxValue   ? ruleSet.NumberEnd(index)   : (int?)null,
            NumberStartSub = ruleSet.SubStart(index) > 0               ? ruleSet.SubStart(index)    : (int?)null,
            NumberEndSub   = ruleSet.SubEnd(index) < int.MaxValue      ? ruleSet.SubEnd(index)      : (int?)null,
            NumberParity = PostalRule.ToNumberParity(ruleSet.EvenOdd(index)),
            Scope      = ruleSet.ScopeIndex(index)  > 0 ? PostalData.Scopes[ruleSet.ScopeIndex(index)]        : null,
            Department = ruleSet.DeptIndex(index)   > 0 ? PostalData.Departments[ruleSet.DeptIndex(index)]    : null,
            Office     = ruleSet.OfficeIndex(index) > 0 ? PostalData.Offices[ruleSet.OfficeIndex(index)]      : null,
        };
    }

    // ── 二分搜尋（ordinal 序，與 Builder 的排序一致）──────────────────

    private static int FindName(string[] names, int lo, int hi, string key)
    {
        hi--;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            int cmp = string.CompareOrdinal(key, names[mid]);
            if (cmp == 0) return mid;
            if (cmp < 0) hi = mid - 1; else lo = mid + 1;
        }
        return -1;
    }

    private static int FindRoad(int lo, int hi, string road)
    {
        hi--;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            int cmp = CompareToBlobRoad(road, mid);
            if (cmp == 0) return mid;
            if (cmp < 0) hi = mid - 1; else lo = mid + 1;
        }
        return -1;
    }

    /// <summary>ordinal 比對 road 與 RoadBlob 中第 group 組的路名，零配置。</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CompareToBlobRoad(string road, int group)
    {
        var blob  = PostalData.RoadBlob;
        int start = PostalData.RoadOffsets[group];
        int len   = PostalData.RoadOffsets[group + 1] - start;

        int n = road.Length < len ? road.Length : len;
        for (int i = 0; i < n; i++)
        {
            int diff = road[i] - blob[start + i];
            if (diff != 0) return diff;
        }
        return road.Length - len;
    }

    /// <summary>比對 RoadBlob 中第 group 組是否為 text[index] 的前綴，零配置。</summary>
    private static bool TryMatchBlobRoadPrefix(string text, int index, int group, out int consumed)
    {
        return TryMatchBlobPrefix(
            text, index, PostalData.RoadBlob, PostalData.RoadOffsets[group], PostalData.RoadOffsets[group + 1], out consumed);
    }

    /// <summary>比對 blob[start, end) 是否為 text[index] 的前綴（臺／台、全形／半形數字與阿拉伯數字序號等價），零配置。</summary>
    private static bool TryMatchBlobPrefix(string text, int index, string blob, int start, int end, out int consumed)
    {
        var textIndex = index;

        for (var blobIndex = start; blobIndex < end;)
        {
            if (textIndex >= text.Length)
            {
                consumed = 0;
                return false;
            }

            var expected = blob[blobIndex];
            var actual = text[textIndex];

            // 少數路名鍵用全形數字（如 三０三街），輸入已正規化成半形
            var isSameDigit = (expected is >= '０' and <= '９') && (actual == ((expected - '０') + '0'));
            if ((expected == actual) || ((expected == '臺') && (actual == '台')) || isSameDigit)
            {
                textIndex++;
                blobIndex++;
                continue;
            }

            if (TryMatchArabicOrdinal(text, textIndex, blob, blobIndex, end, out var digitLength, out var chineseLength))
            {
                textIndex += digitLength;
                blobIndex += chineseLength;
                continue;
            }

            consumed = 0;
            return false;
        }

        consumed = textIndex - index;
        return true;
    }

    // 「號、樓、層、室」也要算：正規化會把路名裡的「五號路」「十三層」「福德大樓二樓」轉成阿拉伯數字
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsRoadOrdinalUnit(char ch)
        => ch is '段' or '路' or '街' or '巷' or '弄' or '號' or '樓' or '層' or '室';

    private static bool TryMatchArabicOrdinal(
        string text,
        int index,
        string blob,
        int blobIndex,
        int blobEnd,
        out int length,
        out int chineseLength)
    {
        length = 0;
        chineseLength = 0;

        if (index >= text.Length || text[index] < '0' || text[index] > '9')
        {
            return false;
        }

        var ordinalEnd = blobIndex;
        while (ordinalEnd < blobEnd && IsChineseOrdinalChar(blob[ordinalEnd]))
        {
            ordinalEnd++;
        }

        if (ordinalEnd == blobIndex || ordinalEnd >= blobEnd || !IsRoadOrdinalUnit(blob[ordinalEnd]))
        {
            return false;
        }

        if (!TryParseChineseOrdinal(blob, blobIndex, ordinalEnd - blobIndex, out var expected))
        {
            return false;
        }

        var digitEnd = index;
        var actual = 0;
        while (digitEnd < text.Length && text[digitEnd] >= '0' && text[digitEnd] <= '9')
        {
            actual = actual * 10 + (text[digitEnd] - '0');
            digitEnd++;
        }

        if (actual != expected)
        {
            return false;
        }

        length = digitEnd - index;
        chineseLength = ordinalEnd - blobIndex;
        return true;
    }

    private static bool TryParseChineseOrdinal(string text, int index, int length, out int value)
    {
        value = 0;
        if (length <= 0)
        {
            return false;
        }

        if (length == 1)
        {
            // 單獨的「十」是 10（仁美十巷、台鋁十巷）
            value = (text[index] == '十') ? 10 : ChineseOrdinalToDigit(text[index]);
            return value >= 0;
        }

        var tenOffset = -1;
        for (int i = 0; i < length; i++)
        {
            if (text[index + i] == '十')
            {
                tenOffset = i;
                break;
            }
        }

        if (tenOffset < 0)
        {
            return false;
        }

        var tens = tenOffset == 0 ? 1 : ChineseOrdinalToDigit(text[index]);
        if (tens <= 0)
        {
            return false;
        }

        var ones = 0;
        if (tenOffset + 1 < length)
        {
            if (tenOffset + 2 != length)
            {
                return false;
            }

            ones = ChineseOrdinalToDigit(text[index + tenOffset + 1]);
            if (ones < 0)
            {
                return false;
            }
        }

        value = tens * 10 + ones;
        return true;
    }

    private static bool RegionMatchesTaiEquivalent(string text, int textIndex, string expected, int length)
    {
        for (int i = 0; i < length; i++)
        {
            var actual = text[textIndex + i];
            var want = expected[i];
            if (actual != want && !(actual is '台' or '臺' && want is '台' or '臺'))
            {
                return false;
            }
        }

        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsChineseOrdinalChar(char ch)
        => ch is '○' or '一' or '二' or '三' or '四' or '五' or '六' or '七' or '八' or '九' or '十';

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int ChineseOrdinalToDigit(char ch)
    {
        return ch switch
        {
            '○' => 0,
            '一' => 1,
            '二' => 2,
            '三' => 3,
            '四' => 4,
            '五' => 5,
            '六' => 6,
            '七' => 7,
            '八' => 8,
            '九' => 9,
            _ => -1
        };
    }
}
