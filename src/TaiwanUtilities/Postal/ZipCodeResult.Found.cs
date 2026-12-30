// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

using System;

/// <summary>
/// 表示地址比對到投遞規則、查到郵遞區號的結果
/// </summary>
public sealed class ZipCodeFoundResult : ZipCodeResult
{
    internal ZipCodeFoundResult(
        PostalAddress address,
        string zipCode,
        string matchedScope,
        string? department,
        string? office)
        : base(address)
    {
        ZipCode = zipCode;
        ZipCode3 = zipCode.Substring(0, 3);
        MatchedScope = matchedScope;
        Department = department;
        Office = office;
    }

    /// <summary>
    /// 3+3 共 6 碼的郵遞區號
    /// </summary>
    public string ZipCode { get; }

    /// <summary>
    /// 郵遞區號的前 3 碼
    /// </summary>
    /// <remarks>
    /// 前 3 碼是負責投遞的郵局區號，多半和行政區的區號相同；由鄰區郵局投遞的路段不同，
    /// 例如新北市新莊區的區號是 242，<c>新北市新莊區五工路1號</c> 卻是 <c>248016</c>
    /// </remarks>
    public string ZipCode3 { get; }

    /// <summary>
    /// 比對到的投遞範圍文字
    /// </summary>
    public string MatchedScope { get; }

    /// <summary>
    /// 大宗戶或大樓名稱，如「澄清醫院」「騰雲大樓」；只有專屬郵遞區號的機構或建築才有，其他地址為 <see langword="null"/>
    /// </summary>
    public string? Department { get; }

    /// <summary>
    /// 投遞單位，即負責投遞的郵局投遞股與路線，如「臺北郵局中正投遞股-大宗8車」；資料沒有記載時為 <see langword="null"/>
    /// </summary>
    public string? Office { get; }

    /// <summary>
    /// 把 <see cref="MatchedScope"/> 解析成投遞規則
    /// </summary>
    /// <remarks>
    /// 查詢本身用不到規則物件，所以不在建立結果時解析；每次呼叫都會重新解析
    /// </remarks>
    /// <returns>投遞規則；範圍文字不是可解析的格式時為 <see langword="null"/></returns>
    internal PostalDeliveryRule? ParseMatchedRule()
    {
        if (MatchedScope.Length is 0)
        {
            return null;
        }

        try
        {
            return PostalDeliveryRule.Parse(MatchedScope);
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            // 範圍文字不是可解析的格式；查詢結果本身仍然有效
            return null;
        }
    }
}
