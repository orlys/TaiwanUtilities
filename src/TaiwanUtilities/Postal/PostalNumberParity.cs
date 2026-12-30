// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

/// <summary>
/// 投遞規則對門牌號碼的單雙號限制
/// </summary>
internal enum PostalNumberParity
{
    /// <summary>
    /// 只收單號
    /// </summary>
    Odd,

    /// <summary>
    /// 只收雙號
    /// </summary>
    Even,
}
