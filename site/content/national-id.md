---
title: C# 身分證字號與居留證號驗證
description: 用 C# 驗證中華民國身分證字號與外來人口統一證號（居留證號），同一個驗證器兩種都接受；傳 applyOldRules: true 時，也接受 2021 年以前核發、第二碼為 A 至 D 的舊式統一證號。英文字母須為大寫，檢查碼不對就回傳 false。
path: /national-id
order: 31
---
# 身分證字號與居留證號

`TaiwanIdentifiers.NationalIdentificationCardNumber.Validate` 同時接受國民身分證字號與新式統一證號，格式與檢查碼都正確時回傳 `true`。
