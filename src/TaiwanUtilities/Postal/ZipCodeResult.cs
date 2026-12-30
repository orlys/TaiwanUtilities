// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

using TaiwanUtilities.Internals;

/// <summary>
/// <see cref="ZipCode.Find(string)"/> 的查詢結果，為各具體結果的基底型別
/// </summary>
/// <remarks>
/// 結果只有兩種：<see cref="ZipCodeFoundResult"/> 與 <see cref="ZipCodeNotFoundResult"/>，以模式比對分派：
/// <code>
/// if (ZipCode.Find(text) is ZipCodeFoundResult found)
/// {
///     Console.WriteLine(found.ZipCode);
/// }
/// </code>
/// </remarks>
public abstract partial class ZipCodeResult
{
    private protected ZipCodeResult(PostalAddress address)
    {
        Address = address;
        OriginalAddress = address.RawAddress;
        NormalizedAddress = address.NormalizedAddress;
    }

    /// <summary>
    /// 呼叫端傳入的原始地址字串
    /// </summary>
    public string OriginalAddress { get; }

    /// <summary>
    /// 正規化後的地址字串
    /// </summary>
    public string NormalizedAddress { get; }

    /// <summary>
    /// 解析出的地址組件
    /// </summary>
    public PostalAddress Address { get; }

    /// <summary>
    /// 建立「查到郵遞區號」的結果
    /// </summary>
    /// <param name="address">已解析的地址</param>
    /// <param name="zipCode">6 碼郵遞區號</param>
    /// <param name="matchedScope">比對到的投遞範圍文字</param>
    /// <param name="department">大宗戶或大樓名稱</param>
    /// <param name="office">投遞單位</param>
    /// <returns>帶有郵遞區號的 <see cref="ZipCodeFoundResult"/></returns>
    internal static ZipCodeFoundResult Found(
        PostalAddress address,
        string zipCode,
        string matchedScope,
        string? department = null,
        string? office = null)
    {
        Guard.ThrowIfNull(address);
        Guard.ThrowIfNullOrEmpty(zipCode);
        Guard.ThrowIfNull(matchedScope);

        return new(address, zipCode, matchedScope, department, office);
    }

    /// <summary>
    /// 建立「查不到」的結果
    /// </summary>
    /// <param name="address">已解析的地址</param>
    /// <returns>對應該地址的 <see cref="ZipCodeNotFoundResult"/></returns>
    internal static ZipCodeNotFoundResult NotFound(PostalAddress address)
    {
        Guard.ThrowIfNull(address);

        return new(address);
    }
}
