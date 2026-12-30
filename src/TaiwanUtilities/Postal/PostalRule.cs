// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

using System;

/// <summary>
/// 結構化投遞規則
/// </summary>
internal sealed class PostalRule
{
    /// <summary>郵遞區號</summary>
    public string ZipCode { get; set; } = string.Empty;

    /// <summary>縣市</summary>
    public string City { get; set; } = string.Empty;

    /// <summary>行政區</summary>
    public string District { get; set; } = string.Empty;

    /// <summary>路街名</summary>
    public string Road { get; set; } = string.Empty;

    /// <summary>巷號範圍起始</summary>
    public int? LaneStart { get; set; }

    /// <summary>巷號範圍結束（NULL 表示單一巷號）</summary>
    public int? LaneEnd { get; set; }

    /// <summary>弄號範圍起始</summary>
    public int? AlleyStart { get; set; }

    /// <summary>弄號範圍結束（NULL 表示單一弄號）</summary>
    public int? AlleyEnd { get; set; }

    /// <summary>門牌主號範圍起始</summary>
    public int? NumberStart { get; set; }

    /// <summary>門牌附號範圍起始（0=無附號）</summary>
    public int? NumberStartSub { get; set; }

    /// <summary>門牌主號範圍結束（NULL 表示單一門牌）</summary>
    public int? NumberEnd { get; set; }

    /// <summary>門牌附號範圍結束（0=無附號）</summary>
    public int? NumberEndSub { get; set; }

    /// <summary>單雙號限制；不限單雙號時為 <see langword="null"/></summary>
    public PostalNumberParity? NumberParity { get; set; }

    /// <summary>範圍說明</summary>
    public string? Scope { get; set; }

    /// <summary>大宗戶或大樓名稱；只有專屬郵遞區號的機構或建築才有</summary>
    public string? Department { get; set; }

    /// <summary>投遞單位（郵局的投遞股與路線）</summary>
    public string? Office { get; set; }

    /// <summary>
    /// 檢查門牌號碼是否在規則範圍內
    /// </summary>
    public bool IsNumberInRange(int number, int? subNumber = null)
    {
        // 檢查主號範圍
        if (NumberStart.HasValue && number < NumberStart.Value)
        {
            return false;
        }

        if (NumberEnd.HasValue && number > NumberEnd.Value)
        {
            return false;
        }

        // 檢查附號範圍（如果地址有附號）
        if (subNumber.HasValue)
        {
            if (NumberStartSub.HasValue && subNumber.Value < NumberStartSub.Value)
            {
                return false;
            }

            if (NumberEndSub.HasValue && subNumber.Value > NumberEndSub.Value)
            {
                return false;
            }
        }

        var isEven = (number % 2) == 0;
        if ((NumberParity is PostalNumberParity.Odd) && isEven)
        {
            // 規則只收單號，但門牌是雙號
            return false;
        }

        if ((NumberParity is PostalNumberParity.Even) && !isEven)
        {
            // 規則只收雙號，但門牌是單號
            return false;
        }

        return true;
    }

    // 資料列的單雙號旗標：0 = 不限、1 = 單號、2 = 雙號
    internal static PostalNumberParity? ToNumberParity(int evenOdd)
    {
        return evenOdd switch
        {
            1 => PostalNumberParity.Odd,
            2 => PostalNumberParity.Even,
            _ => null,
        };
    }

    /// <summary>
    /// 檢查巷號是否在規則範圍內
    /// </summary>
    public bool IsLaneInRange(int lane)
    {
        if (LaneStart.HasValue && lane < LaneStart.Value)
        {
            return false;
        }

        if (LaneEnd.HasValue && lane > LaneEnd.Value)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// 檢查弄號是否在規則範圍內
    /// </summary>
    public bool IsAlleyInRange(int alley)
    {
        if (AlleyStart.HasValue && alley < AlleyStart.Value)
        {
            return false;
        }

        if (AlleyEnd.HasValue && alley > AlleyEnd.Value)
        {
            return false;
        }

        return true;
    }
}

/// <summary>
/// 結構化投遞規則資料（用於插入資料庫）
/// </summary>
internal class PostalRuleData
{
    public string ZipCode { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Road { get; set; } = string.Empty;
    public string? EnglishCity { get; set; }
    public string? EnglishArea { get; set; }
    public string? EnglishRoad { get; set; }

    public int? LaneStart { get; set; }
    public int? LaneEnd { get; set; }
    public int? AlleyStart { get; set; }
    public int? AlleyEnd { get; set; }

    public int? NumberStart { get; set; }
    public int? NumberStartSub { get; set; }
    public int? NumberEnd { get; set; }
    public int? NumberEndSub { get; set; }

    public int? EvenOdd { get; set; }
    public int? FloorStart { get; set; }
    public int? FloorEnd { get; set; }

    public string? Scope { get; set; }
    public string? Department { get; set; }
    public string? Office { get; set; }
    public string? Remark { get; set; }

    public string? RoadNo { get; set; }
    public string? Road1 { get; set; }
    public int? Lane11 { get; set; }
    public int? Lane22 { get; set; }
    public int? Alley11 { get; set; }
    public int? Alley22 { get; set; }

    /// <summary>複製一份（Builder 補規則列時用）</summary>
    internal PostalRuleData Copy() => (PostalRuleData)MemberwiseClone();
}
