// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post under OGDL-Taiwan-1.0

namespace TaiwanUtilities;

using System;
using System.Collections.Generic;

/// <summary>
/// 郵遞區號查詢結果類型
/// </summary>
public enum ZipCodeResultType
{
    /// <summary>
    /// 未找到
    /// </summary>
    NotFound,

    /// <summary>
    /// 部分匹配（漸進式查詢）
    /// </summary>
    PartialMatch,

    /// <summary>
    /// 完整匹配（有明確規則）
    /// </summary>
    ExactMatch,
}

/// <summary>
/// 郵遞區號查詢的完整結果
/// </summary>
public record ZipCodeResult
{
    /// <summary>
    /// 結果類型
    /// </summary>
    public ZipCodeResultType ResultType { get; internal set; }

    /// <summary>
    /// 郵遞區號；完整比對時為 3+3 共 6 碼，部分比對時為 3 碼，查無結果時為空字串
    /// </summary>
    public string ZipCode { get; internal set; } = string.Empty;

    /// <summary>
    /// 3 碼郵遞區號
    /// </summary>
    public string ZipCode3
    {
        get
        {
            if (string.IsNullOrEmpty(ZipCode))
            {
                return string.Empty;
            }

            return ZipCode.Length >= 3 ? ZipCode[..3] : ZipCode;
        }
    }

    /// <summary>
    /// 3+3 共 6 碼的完整郵遞區號
    /// </summary>
    /// <remarks>
    /// 只比對到行政區（3 碼）或查無結果時為 <see langword="null"/>
    /// </remarks>
    public string? ZipCode6
    {
        get
        {
            const int FULL_ZIP_CODE_LENGTH = 6;
            return ZipCode.Length is FULL_ZIP_CODE_LENGTH ? ZipCode : null;
        }
    }

    /// <summary>
    /// 原始地址
    /// </summary>
    public string OriginalAddress { get; internal set; } = string.Empty;

    /// <summary>
    /// 正規化地址
    /// </summary>
    public string NormalizedAddress { get; internal set; } = string.Empty;

    /// <summary>
    /// 解析的郵政地址
    /// </summary>
    public PostalAddress? Address { get; internal set; }

    /// <summary>
    /// 把 <see cref="MatchedScope"/> 解析成投遞規則
    /// </summary>
    /// <remarks>
    /// 查詢本身用不到規則物件，所以不在建立結果時解析；每次呼叫都會重新解析
    /// </remarks>
    /// <returns>投遞規則；沒有比對範圍或解析失敗時為 <see langword="null"/></returns>
    internal PostalDeliveryRule? ParseMatchedRule()
    {
        if ((ResultType is not ZipCodeResultType.ExactMatch) || (MatchedScope is not { Length: > 0 } scope))
        {
            return null;
        }

        try
        {
            return PostalDeliveryRule.Parse(scope);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            // 規則文字不是可解析的格式；查詢結果本身仍然有效
            return null;
        }
    }

    /// <summary>
    /// 匹配的地址範圍
    /// </summary>
    public string? MatchedScope { get; internal set; }

    /// <summary>
    /// 部門/大樓名稱（如：匯大大廈、國土管理署）
    /// </summary>
    public string? Department { get; internal set; }

    /// <summary>
    /// 投遞郵局名稱（如：臺北郵局郵件投遞科中山投遞股-91區）
    /// </summary>
    public string? Office { get; internal set; }

    /// <summary>
    /// 是否找到郵遞區號
    /// </summary>
    public bool IsValid => !string.IsNullOrEmpty(ZipCode);

    /// <summary>
    /// 是否為完整匹配
    /// </summary>
    public bool IsExactMatch => ResultType == ZipCodeResultType.ExactMatch;

    /// <summary>
    /// 額外訊息
    /// </summary>
    public IReadOnlyList<string> Messages { get; internal set; } = [];

    /// <summary>
    /// 建議的地址候選
    /// </summary>
    public IReadOnlyList<string> Suggestions { get; internal set; } = [];

    /// <summary>
    /// 建立「未找到」結果
    /// </summary>
    /// <param name="address">已解析的地址</param>
    internal static ZipCodeResult NotFound(PostalAddress address)
    {
        return new ZipCodeResult
        {
            ResultType = ZipCodeResultType.NotFound,
            OriginalAddress = address.RawAddress,
            NormalizedAddress = address.NormalizedAddress,
            Address = address,
            Messages = ["找不到此地址的郵遞區號"],
        };
    }

    /// <summary>
    /// 建立「部分匹配」結果
    /// </summary>
    /// <param name="address">已解析的地址</param>
    /// <param name="zipCode">部分匹配的郵遞區號</param>
    /// <param name="scope">匹配的地址範圍</param>
    internal static ZipCodeResult PartialMatch(PostalAddress address, string zipCode, string scope)
    {
        return new ZipCodeResult
        {
            ResultType = ZipCodeResultType.PartialMatch,
            ZipCode = zipCode,
            OriginalAddress = address.RawAddress,
            NormalizedAddress = address.NormalizedAddress,
            Address = address,
            MatchedScope = scope,
            Messages = [$"找到部分匹配：{scope}"],
        };
    }

    /// <summary>
    /// 建立「完整匹配」結果
    /// </summary>
    /// <param name="address">已解析的地址</param>
    /// <param name="zipCode">郵遞區號</param>
    /// <param name="scope">匹配的規則文字</param>
    internal static ZipCodeResult ExactMatch(PostalAddress address, string zipCode, string scope)
    {
        return new ZipCodeResult
        {
            ResultType = ZipCodeResultType.ExactMatch,
            ZipCode = zipCode,
            OriginalAddress = address.RawAddress,
            NormalizedAddress = address.NormalizedAddress,
            Address = address,
            MatchedScope = scope,
            Messages = [$"完整匹配：{zipCode}"],
        };
    }
}