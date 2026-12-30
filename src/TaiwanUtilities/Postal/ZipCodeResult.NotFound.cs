// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

/// <summary>
/// 表示地址查不到郵遞區號的結果
/// </summary>
/// <remarks>
/// 原因可能是不是地址、縣市或路名不在資料中，或門牌不在任何投遞範圍內；
/// 需要知道原因時改用 <see cref="ZipCode.ValidateAddress(string)"/>
/// </remarks>
public sealed class ZipCodeNotFoundResult : ZipCodeResult
{
    internal ZipCodeNotFoundResult(PostalAddress address)
        : base(address)
    {
    }
}
