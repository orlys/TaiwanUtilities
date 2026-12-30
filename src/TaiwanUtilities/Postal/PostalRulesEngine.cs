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
/// 郵遞規則引擎（靜態資料，已編譯進 binary）
/// </summary>
/// <remarks>
/// <para>
/// 此引擎使用編譯時生成的靜態資料（PostalData.g.cs），不需要 SQLite。
/// 規則以 Struct-of-Arrays (SoA) 格式儲存，支援 SIMD 比對。
/// </para>
/// </remarks>
internal static class PostalRulesEngine
{
    /// <summary>
    /// 查詢郵遞區號
    /// </summary>
    /// <param name="addr">結構化地址</param>
    /// <returns>郵遞區號查詢結果，若無匹配規則則返回 null</returns>
    internal static ZipCodeFoundResult? Find(PostalAddress addr)
    {
        if (string.IsNullOrEmpty(addr.City) ||
            string.IsNullOrEmpty(addr.District) ||
            !addr.Number.HasValue)
        {
            return null;
        }

        var road = addr.Road ?? string.Empty;
        if (addr.Section is { Length: > 0 } addressSection)
        {
            road = road + ToChineseSection(addressSection);
        }

        // 零配置查詢：三層二分搜尋（不串接鍵、不算 hash、不配置字串）
        // 複合路名鍵（如 中正路一段篤行三村）以完整原生鍵查詢，Road/Section/Locality
        // 僅為拆解後的顯示欄位；未拆解時 RoadKey == road，行為不變。
        PostalRuleSet ruleSet = default;
        bool found = false;
        if (!string.IsNullOrEmpty(addr.RoadKey))
            found = PostalLookup.TryFind(addr.City, addr.District, addr.RoadKey, out ruleSet);
        if (!found)
            found = PostalLookup.TryFind(addr.City, addr.District, road, out ruleSet);
        if (!found && !string.IsNullOrEmpty(road))
        {
            // Road may contain Arabic digits where DBF stores Chinese ordinals (e.g., "四維3路" → "四維三路")
            var chineseRoad = ArabicToChineseInRoad(road);
            if (!ReferenceEquals(chineseRoad, road))
                found = PostalLookup.TryFind(addr.City, addr.District, chineseRoad, out ruleSet);
        }

        // Fallback: when Road is unparsed, try Locality or Village+Locality
        // e.g., "花蓮縣秀林鄉富世村富世291號" → Locality="富世"
        // e.g., "彰化縣永靖鄉一村巷1號" → Village="一村" + Locality="巷" → "一村巷"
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

        if (!found) return null;

        int lane      = addr.LaneNumber ?? 0;
        int alley     = addr.AlleyNumber ?? 0;
        int subNumber = (addr.SubNumbers != null && addr.SubNumbers.Count > 0)
                        ? addr.SubNumbers[0] : 0;

        if (!ruleSet.TryMatch(addr.Number.Value, subNumber, lane, PostalAddress.GetSubNumber(addr.Lane), alley, PostalAddress.GetSubNumber(addr.Alley), addr.GetFloorNumber(), out int matched))
        {
            return null;
        }

        var zipIdx    = ruleSet.ZipCodeIndex(matched);
        var deptIdx   = ruleSet.DeptIndex(matched);
        var officeIdx = ruleSet.OfficeIndex(matched);
        var scopeIdx  = ruleSet.ScopeIndex(matched);

        var zipCode = PostalData.ZipCodePool[zipIdx];
        var scope   = scopeIdx > 0 ? PostalData.Scopes[scopeIdx] : null;
        var ruleDescription = BuildRuleDescription(addr, scope);

        return ZipCodeResult.Found(
            addr,
            zipCode,
            ruleDescription,
            department: deptIdx > 0 ? PostalData.Departments[deptIdx] : null,
            office: officeIdx > 0 ? PostalData.Offices[officeIdx] : null);
    }

    internal static bool CityExists(string city)
        => PostalLookup.CityExists(city);

    internal static bool DistrictExists(string city, string district)
        => PostalLookup.DistrictExists(city, district);

    /// <summary>
    /// 檢查路街是否在資料庫中存在（不需門牌）
    /// </summary>
    internal static bool RoadExists(string city, string district, string road, string? section)
    {
        var r = road;
        if (section is { Length: > 0 } sectionText)
        {
            r = r + ToChineseSection(sectionText);
        }

        if (PostalLookup.FindGroup(city, district, r) >= 0) return true;

        var chineseR = ArabicToChineseInRoad(r);
        return !ReferenceEquals(chineseR, r) &&
               PostalLookup.FindGroup(city, district, chineseR) >= 0;
    }

    /// <summary>
    /// 從地址欄位字串中解析數字前綴（如 "243巷" → 243, "53弄" → 53）
    /// </summary>
    internal static int ParseNumericPrefix(string? field)
    {
        if (string.IsNullOrEmpty(field))
        {
            return 0;
        }

        int end = 0;
        while (end < field!.Length && field[end] >= '0' && field[end] <= '9')
        {
            end++;
        }

        if (end == 0)
        {
            return 0;
        }

#if NET8_0_OR_GREATER
        if (int.TryParse(field.AsSpan(0, end), out var value))
        {
            return value;
        }
#else
        if (int.TryParse(field[..end], out var value))
        {
            return value;
        }
#endif

        return 0;
    }

    internal static string ArabicToChineseInRoad(string road)
    {
        // Convert Arabic ordinal runs before 路/街/巷/弄 to DBF's Chinese ordinal form.
        // "四維3路" → "四維三路", "光明11路" → "光明十一路".
        System.Text.StringBuilder? sb = null;
        int copied = 0;
        for (int i = 0; i < road.Length; i++)
        {
            char unit = road[i];
            if ((unit == '路' || unit == '街' || unit == '巷' || unit == '弄') && i > 0 && char.IsDigit(road[i - 1]))
            {
                int digitStart = i - 1;
                while (digitStart > 0 && char.IsDigit(road[digitStart - 1]))
                {
                    digitStart--;
                }

                if (!int.TryParse(road.Substring(digitStart, i - digitStart), out var ordinal))
                {
                    continue;
                }

                sb ??= new System.Text.StringBuilder(road.Length);
                sb.Append(road, copied, digitStart - copied);
                sb.Append(ToChineseOrdinal(ordinal));
                copied = i;
            }
        }

        if (sb == null)
        {
            return road;
        }

        sb.Append(road, copied, road.Length - copied);
        return sb.ToString();
    }

    internal static string ToChineseSection(string section)
    {
        // "1段" → "一段", "11段" → "十一段" (DBF keys use Chinese ordinals)
        if (section.Length >= 2 && section[section.Length - 1] == '段'
            && int.TryParse(section.Substring(0, section.Length - 1), out var n))
        {
            return ToChineseOrdinal(n) + "段";
        }
        return section;
    }

    private static string ToChineseOrdinal(int value)
    {
        if (value >= 0 && value <= 9)
        {
            return "○一二三四五六七八九"[value].ToString();
        }

        if (value < 100)
        {
            var tens = value / 10;
            var ones = value % 10;
            var prefix = tens == 1 ? "十" : "○一二三四五六七八九"[tens] + "十";
            return ones == 0 ? prefix : prefix + "○一二三四五六七八九"[ones];
        }

        return value.ToString();
    }

    private static string BuildRuleDescription(PostalAddress addr, string? scope)
    {
        var parts = new List<string>
        {
            addr.City ?? string.Empty,
            addr.District ?? string.Empty,
            addr.Road ?? string.Empty
        };

        if (!string.IsNullOrEmpty(scope))
        {
            parts.Add(scope!);
        }

        return string.Concat(parts);
    }

    /// <summary>
    /// 取得引擎統計資訊（除錯用）
    /// </summary>
    internal static (int TotalKeys, int TotalRules, long MemoryBytes) GetStats()
    {
        int keys  = PostalLookup.GroupCount;
        int rules = PostalData.RecordCount;
        // SoA 每筆 ~26 bytes + 路名 blob + 偏移陣列
        long mem = rules * 26L + PostalData.RoadBlob.Length * 2L + (keys + 1) * 8L;
        return (keys, rules, mem);
    }
}

/// <summary>
/// 郵遞資料版本資訊
/// </summary>
public record PostalDatabaseVersionInfo
{
    /// <summary>版本號（yyyy-MM-dd 格式，即資料生成日期）</summary>
    public string Version { get; internal set; } = string.Empty;

    /// <summary>記錄數量</summary>
    public int RecordCount { get; internal set; }
}
