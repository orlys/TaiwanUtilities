// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

using System.Collections.Generic;

/// <summary>
/// 地址驗證結果
/// </summary>
public record PostalValidationResult
{
    /// <summary>
    /// 驗證是否通過
    /// </summary>
    public bool IsValid { get; internal set; }

    /// <summary>
    /// 找到的郵遞區號（如果驗證通過）
    /// </summary>
    public string ZipCode { get; internal set; } = string.Empty;

    /// <summary>
    /// 正規化後的地址
    /// </summary>
    public string NormalizedAddress { get; internal set; } = string.Empty;

    /// <summary>
    /// 驗證訊息
    /// </summary>
    /// <remarks>
    /// 驗證失敗時是一則失敗原因的說明。驗證通過時第一則是「驗證通過」；地址開頭寫的郵遞區號和查到的不一致時，後面再加一則說明，
    /// 例如 <c>242新北市新莊區五工路1號</c> 查到 <c>248016</c>，第二則是「地址開頭的郵遞區號 242 和查到的 248016 不一致」。
    /// </remarks>
    public IReadOnlyList<string> Messages { get; internal set; } = [];

    /// <summary>
    /// 驗證失敗的原因
    /// </summary>
    public PostalValidationFailureReason? FailureReason { get; internal set; }

    /// <summary>
    /// 建議的正確地址；目前一律是空清單，要列候選地址用 <see cref="ZipCode.GetSuggestions"/>
    /// </summary>
    public IReadOnlyList<string> Suggestions { get; internal set; } = [];
}

/// <summary>
/// 驗證失敗原因
/// </summary>
public enum PostalValidationFailureReason
{
    /// <summary>
    /// 地址格式無效
    /// </summary>
    InvalidFormat,

    /// <summary>
    /// 找不到地址
    /// </summary>
    AddressNotFound,

    /// <summary>
    /// 門牌號碼超出範圍
    /// </summary>
    NumberOutOfRange,

    /// <summary>
    /// 地址沒寫門牌號碼（找得到路，但沒有門牌）
    /// </summary>
    NumberRuleMismatch,

    /// <summary>
    /// 區域不存在
    /// </summary>
    DistrictNotFound,

    /// <summary>
    /// 路街不存在
    /// </summary>
    RoadNotFound,
}