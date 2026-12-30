---
title: C# 統一編號驗證（2023 起可被 5 整除）
description: 用 C# 驗證 8 碼的營利事業統一編號。財政部自 2023 年起把檢查碼規則從「可被 10 整除」放寬為「可被 5 整除」，TaiwanUtilities 預設用新規則，舊規則核發的號碼同樣能通過；需要舊規則時傳 applyOldRules: true。
path: /business-number
order: 32
---
# 統一編號驗證

`TaiwanIdentifiers.UnifiedBusinessNumber.Validate` 預設用 2023 年起可被 5 整除的新規則，傳 `applyOldRules: true` 時改用可被 10 整除的舊規則。
