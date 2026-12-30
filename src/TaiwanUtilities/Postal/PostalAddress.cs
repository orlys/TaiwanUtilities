// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

using System;
using System.Collections.Generic;
using System.Linq;

using TaiwanUtilities.Internals;

/// <summary>
/// 代表結構化的台灣郵政地址
/// </summary>
public partial class PostalAddress
{
    /// <summary>
    /// 縣市（如：臺北市）
    /// </summary>
    /// <remarks>解析舊縣名時回傳現行名稱（如 臺北縣 → 新北市）</remarks>
    public string? City { get; set; }

    /// <summary>
    /// 行政區（如：信義區）
    /// </summary>
    /// <remarks>解析舊鄉鎮市名時回傳現行區名（如 板橋市 → 板橋區）</remarks>
    public string? District { get; set; }

    /// <summary>
    /// 村里
    /// </summary>
    /// <remarks>郵局村里資料有收錄時回傳正名（如 新埤裡 → 新埤村）</remarks>
    public string? Village { get; set; }

    /// <summary>
    /// 鄰
    /// </summary>
    public string? Neighborhood { get; set; }

    /// <summary>
    /// 路街（如：市府路）
    /// </summary>
    /// <remarks>路名錯字有收錄時回傳正名（如 嘉與街 → 嘉興街）</remarks>
    public string? Road { get; set; }

    /// <summary>
    /// 命中資料庫的完整原生路名鍵（未拆解前）。當路名為「規則裡包著別的規則」的
    /// 複合鍵（如 中正路一段篤行三村）時，<see cref="Road"/>/<see cref="Section"/>/
    /// <see cref="Locality"/> 為顯示用的拆解結果，而查詢仍以此完整鍵為準。
    /// 未匹配到資料庫路名時為 null。
    /// </summary>
    internal string? RoadKey
    {
        get
        {
            // 解析之後只要縣市、行政區、路名、段或地名任何一欄被改過，這個鍵就不再對應目前的地址
            var isCurrent = _roadKeySource == (City, District, Road, Section, Locality);
            return isCurrent ? _roadKey : null;
        }

        set
        {
            _roadKey = value;
        }
    }

    private string? _roadKey;
    private (string? City, string? District, string? Road, string? Section, string? Locality) _roadKeySource;

    // 解析完成時呼叫：記下路名鍵對應的欄位值，供之後判斷它是否仍然有效
    internal void SealRoadKey()
    {
        _roadKeySource = (City, District, Road, Section, Locality);
    }

    /// <summary>
    /// 段
    /// </summary>
    public string? Section { get; set; }

    /// <summary>
    /// 巷，含單位字（如 <c>96巷</c>），也可能是具名巷（如 <c>中一巷</c>）
    /// </summary>
    /// <seealso cref="LaneNumber"/>
    public string? Lane { get; set; }

    /// <summary>
    /// 巷的號碼
    /// </summary>
    /// <remarks>
    /// 由 <see cref="Lane"/> 開頭的數字得出；沒有巷或是具名巷時為 <see langword="null"/>
    /// </remarks>
    public int? LaneNumber
    {
        get
        {
            return ParseLeadingNumber(Lane);
        }
    }

    /// <summary>
    /// 弄，含單位字（如 <c>17弄</c>），也可能是具名弄
    /// </summary>
    /// <seealso cref="AlleyNumber"/>
    public string? Alley { get; set; }

    /// <summary>
    /// 弄的號碼
    /// </summary>
    /// <remarks>
    /// 由 <see cref="Alley"/> 開頭的數字得出；沒有弄或是具名弄時為 <see langword="null"/>
    /// </remarks>
    public int? AlleyNumber
    {
        get
        {
            return ParseLeadingNumber(Alley);
        }
    }

    // 「96巷」→ 96；沒有開頭數字（空值或具名巷弄）時為 null
    private static int? ParseLeadingNumber(string? field)
    {
        var number = PostalRulesEngine.ParseNumericPrefix(field);
        return number > 0 ? number : null;
    }

    /// <summary>
    /// 衖（弄的下級，如：48衖）
    /// </summary>
    public string? SubAlley { get; set; }

    /// <summary>
    /// 門牌號碼
    /// </summary>
    public int? Number { get; set; }

    /// <summary>
    /// 附號（支援多層如：150之1之1之1 → [1, 1, 1]）
    /// </summary>
    public IReadOnlyList<int>? SubNumbers { get; set; }

    /// <summary>
    /// 是否為臨時門牌（如：臨11號）
    /// </summary>
    public bool IsTemporary { get; set; }

    /// <summary>
    /// 是否為地下樓層（如：地下一層）
    /// </summary>
    public bool IsBasement { get; set; }

    /// <summary>
    /// 樓
    /// </summary>
    public string? Floor { get; set; }

    /// <summary>
    /// 樓層附號（如：5樓之3 中的 3）
    /// </summary>
    public int? SubFloor { get; set; }

    /// <summary>
    /// 室（如：101室）
    /// </summary>
    public string? Room { get; set; }

    /// <summary>
    /// 原始地址
    /// </summary>
    public string RawAddress { get; set; } = string.Empty;

    /// <summary>
    /// 正規化地址
    /// </summary>
    public string NormalizedAddress { get; set; } = string.Empty;

    /// <summary>
    /// 地區名稱（部落、眷村、聚落等）
    /// </summary>
    public string? Locality { get; set; }

    /// <summary>
    /// 取得完整門牌號碼（含所有附號）
    /// </summary>
    /// <returns>完整門牌號碼字串，如「1之2號」或「150之1之1之1號」</returns>
    /// <example>
    /// <code>
    /// var comp = PostalAddress.Parse("臺北市信義區市府路1之2號");
    /// Console.WriteLine(comp.GetFullNumber()); // "1之2號"
    ///
    /// var comp2 = PostalAddress.Parse("台中市中區平等街150之1之1之1號");
    /// Console.WriteLine(comp2.GetFullNumber()); // "150之1之1之1號"
    /// </code>
    /// </example>
    public string GetFullNumber()
    {
        if (!Number.HasValue)
        {
            return string.Empty;
        }

        if (SubNumbers != null && SubNumbers.Count > 0)
        {
            var subNoStr = string.Join("之", SubNumbers);
            return $"{Number}之{subNoStr}號";
        }

        return $"{Number}號";
    }

    /// <summary>
    /// 取得基本地址（縣市+區+路/村里/歷史地名）
    /// </summary>
    /// <returns>基本地址字串</returns>
    /// <example>
    /// <code>
    /// var comp = PostalAddress.Parse("臺北市信義區市府路1號");
    /// Console.WriteLine(comp.GetBaseAddress()); // "臺北市信義區市府路"
    ///
    /// var comp2 = PostalAddress.Parse("高雄市阿蓮區再興23號");
    /// Console.WriteLine(comp2.GetBaseAddress()); // "高雄市阿蓮區再興"
    /// </code>
    /// </example>
    public string GetBaseAddress()
    {
        var parts = new List<string?>
        {
            City,
            District,
            Village ?? Road ?? Locality
        };
        return string.Concat(parts.Where(p => !string.IsNullOrEmpty(p)));
    }

    /// <summary>
    /// 驗證組件有效性
    /// </summary>
    /// <returns>驗證結果</returns>
    /// <example>
    /// <code>
    /// var comp = PostalAddress.Parse("臺北市信義區市府路1號");
    /// var validation = comp.ValidateComponents();
    /// Console.WriteLine(validation.IsValidCity);      // true
    /// Console.WriteLine(validation.IsValidDistrict);  // true
    /// </code>
    /// </example>
    public PostalAddressValidation ValidateComponents()
    {
        var address = this;
        var validation = new PostalAddressValidation();

        // 如果沒有縣市或行政區，無法驗證
        if (string.IsNullOrEmpty(address.City) && string.IsNullOrEmpty(address.District))
        {
            validation.MessageList.Add("地址缺少縣市或行政區資訊");
            return validation;
        }

        try
        {
            // 驗證縣市
            if (!string.IsNullOrEmpty(address.City))
            {
                validation.IsValidCity = PostalRulesEngine.CityExists(address.City!);
                if (!validation.IsValidCity)
                {
                    validation.MessageList.Add($"縣市「{address.City}」不存在");
                }
            }

            // 驗證縣市+行政區
            if (!string.IsNullOrEmpty(address.City) && !string.IsNullOrEmpty(address.District))
            {
                validation.IsValidDistrict = PostalRulesEngine.DistrictExists(address.City!, address.District!);
                if (!validation.IsValidDistrict)
                {
                    validation.MessageList.Add($"行政區「{address.District}」在「{address.City}」中不存在");
                }
            }

            // 驗證路街
            if (!string.IsNullOrEmpty(address.City) && !string.IsNullOrEmpty(address.District) && !string.IsNullOrEmpty(address.Road))
            {
                validation.IsValidRoad = PostalRulesEngine.RoadExists(
                    address.City!, address.District!, address.Road!, address.Section);
                if (!validation.IsValidRoad)
                {
                    validation.MessageList.Add($"路街「{address.Road}」在「{address.City}{address.District}」中不存在");
                }
                else if (address.Number.HasValue)
                {
                    // 如果有門牌號碼，使用結構化驗證檢查範圍
                    var structuredValidation = ValidateWithStructuredFields(address);
                    if (structuredValidation != null)
                    {
                        // 合併結構化驗證結果
                        validation.IsValidNumber = structuredValidation.IsValidNumber;
                        validation.IsValidLane = structuredValidation.IsValidLane;
                        validation.IsValidAlley = structuredValidation.IsValidAlley;
                        validation.MatchedRule = structuredValidation.MatchedRule;

                        if (!structuredValidation.IsValidNumber ||
                            !structuredValidation.IsValidLane ||
                            !structuredValidation.IsValidAlley)
                        {
                            validation.MessageList.AddRange(structuredValidation.Messages);
                        }
                        else
                        {
                            validation.MessageList.Add($"門牌號碼驗證通過（郵遞區號：{structuredValidation.MatchedRule?.ZipCode}）");
                        }
                    }
                }
            }

            // ✨ 驗證地區名稱（部落、眷村、聚落等）
            if (!string.IsNullOrEmpty(address.Locality))
            {
                var locationResult = ZipCode.Find(address.City! + address.District! + address.Locality!);
                validation.IsValidLocality = locationResult is ZipCodeFoundResult;

                if (validation.IsValidLocality)
                {
                    validation.MessageList.Add($"「{address.Locality}」在資料庫中存在（可能是眷村、老聚落等歷史地名）");
                }
                else
                {
                    validation.MessageList.Add($"「{address.Locality}」在資料庫中不存在");
                }
            }
        }
        catch (Exception ex)
        {
            validation.MessageList.Add($"驗證時發生錯誤：{ex.Message}");
        }

        return validation;
    }

    /// <summary>
    /// 使用結構化欄位驗證地址（私有方法）
    /// </summary>
    private static PostalAddressValidation? ValidateWithStructuredFields(PostalAddress address)
    {
        if (string.IsNullOrEmpty(address.City) ||
            string.IsNullOrEmpty(address.District) ||
            string.IsNullOrEmpty(address.Road))
        {
            return null;
        }

        var validation = new PostalAddressValidation
        {
            IsValidCity = true,
            IsValidDistrict = true,
            IsValidRoad = true
        };

        try
        {
            // 與 ZipCode.Find 相同的路名鍵：優先用資料庫的完整原生鍵，否則是「路名＋段」
            var road = address.Road!;
            if (address.Section is { Length: > 0 } section)
            {
                road = road + PostalRulesEngine.ToChineseSection(section);
            }

            var rules = PostalLookup.QueryPostalRules(address.City!, address.District!, address.RoadKey ?? road);
            if (rules.Count is 0)
            {
                rules = PostalLookup.QueryPostalRules(address.City!, address.District!, road);
            }

            if (rules == null || rules.Count == 0)
            {
                // 沒有結構化規則，無法進行精確驗證
                return null;
            }

            // Lane／Alley 帶單位字（96巷），不能直接 int.Parse
            var laneNumber = address.LaneNumber;
            var alleyNumber = address.AlleyNumber;

            // 解析附號（取第一個附號）
            int? subNumber = null;
            if (address.SubNumbers != null && address.SubNumbers.Count > 0)
            {
                subNumber = address.SubNumbers[0];
            }

            // 嘗試匹配所有規則
            foreach (var rule in rules)
            {
                bool matched = true;

                // 巷號的判準與 ZipCode.Find 使用的 PostalRuleSet 相同：
                // 規則有巷就必須在範圍內，規則沒有巷就只收沒有巷的地址
                if (rule.LaneStart.HasValue)
                {
                    if (!laneNumber.HasValue || !rule.IsLaneInRange(laneNumber.Value))
                    {
                        // 規則要求巷號，但地址沒有或不在範圍內
                        matched = false;
                        continue;
                    }
                }
                else if (laneNumber.HasValue)
                {
                    // 地址有巷，但這條規則只涵蓋不在巷內的門牌
                    matched = false;
                    continue;
                }

                // 驗證弄號範圍
                if (alleyNumber.HasValue)
                {
                    if (!rule.IsAlleyInRange(alleyNumber.Value))
                    {
                        matched = false;
                        continue;
                    }
                }
                else if (rule.AlleyStart.HasValue)
                {
                    // 規則要求弄號，但地址沒有
                    matched = false;
                    continue;
                }

                // 驗證門牌號碼範圍
                if (address.Number.HasValue)
                {
                    if (!rule.IsNumberInRange(address.Number.Value, subNumber))
                    {
                        matched = false;
                        continue;
                    }
                }

                // 通過所有驗證
                if (matched)
                {
                    validation.IsValidLane = true;
                    validation.IsValidAlley = true;
                    validation.IsValidNumber = true;
                    validation.MatchedRule = rule;
                    return validation;
                }
            }

            // 沒有規則匹配
            validation.IsValidLane = laneNumber.HasValue ? false : true;
            validation.IsValidAlley = alleyNumber.HasValue ? false : true;
            validation.IsValidNumber = false;

            if (laneNumber.HasValue && !validation.IsValidLane)
            {
                validation.MessageList.Add($"巷號「{laneNumber}」不在投遞範圍內");
            }

            if (alleyNumber.HasValue && !validation.IsValidAlley)
            {
                validation.MessageList.Add($"弄號「{alleyNumber}」不在投遞範圍內");
            }

            if (!validation.IsValidNumber && address.Number.HasValue)
            {
                var numberStr = subNumber.HasValue
                    ? $"{address.Number}之{subNumber}"
                    : address.Number.ToString();
                validation.MessageList.Add($"門牌號碼「{numberStr}號」不在投遞範圍內");
            }

            return validation;
        }
        catch
        {
            // 結構化驗證失敗，返回 null（後退到傳統驗證）
            return null;
        }
    }

}

/// <summary>
/// 地址組件驗證結果
/// </summary>
public record PostalAddressValidation
{
    /// <summary>
    /// 縣市是否有效
    /// </summary>
    public bool IsValidCity { get; internal set; }

    /// <summary>
    /// 行政區是否有效
    /// </summary>
    public bool IsValidDistrict { get; internal set; }

    /// <summary>
    /// 路街是否有效
    /// </summary>
    public bool IsValidRoad { get; internal set; }

    /// <summary>
    /// 地區名稱是否在資料庫中存在
    /// </summary>
    public bool IsValidLocality { get; internal set; }

    /// <summary>
    /// 巷號是否有效（使用結構化驗證）
    /// </summary>
    public bool IsValidLane { get; internal set; } = true;

    /// <summary>
    /// 弄號是否有效（使用結構化驗證）
    /// </summary>
    public bool IsValidAlley { get; internal set; } = true;

    /// <summary>
    /// 門牌號碼是否有效（使用結構化驗證）
    /// </summary>
    public bool IsValidNumber { get; internal set; } = true;

    /// <summary>
    /// 匹配的投遞規則（如果有）
    /// </summary>
    internal PostalRule? MatchedRule { get; set; }

    /// <summary>
    /// 驗證訊息
    /// </summary>
    public IReadOnlyList<string> Messages
    {
        get
        {
            return MessageList;
        }
    }

    // 驗證過程中累積訊息用；對外只暴露唯讀的 Messages
    internal List<string> MessageList { get; } = [];

    /// <summary>
    /// 是否全部有效
    /// </summary>
    public bool IsValid => IsValidCity && IsValidDistrict && (IsValidRoad || IsValidLocality) &&
                          IsValidLane && IsValidAlley && IsValidNumber;
}