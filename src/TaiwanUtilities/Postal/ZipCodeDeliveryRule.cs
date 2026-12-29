// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys
//
// TaiwanUtilities - Taiwan Postal Code Query Library
// Postal code data from Chunghwa Post (3+3 郵遞區號公開授權聲明; see NOTICE.md)

namespace TaiwanUtilities;

/// <summary>
/// 郵遞區號與投遞規則的組合
/// </summary>
/// <param name="ZipCode">郵遞區號</param>
/// <param name="Rule">投遞規則</param>
internal sealed record ZipCodeDeliveryRule(
    string ZipCode,
    PostalDeliveryRule Rule
);