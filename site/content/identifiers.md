---
title: C# 台灣證號驗證：身分證、統編、自然人憑證
description: 用 C# 驗證台灣五種證號：身分證字號與居留證號、營利事業統一編號、自然人憑證號碼、電子發票手機條碼與捐贈碼，五種都從 TaiwanIdentifiers 取得，也能產生測試用的號碼。驗證只看格式與檢查碼，不查號碼是否真的存在。
path: /identifiers
order: 30
nav: 證號
---
# 台灣證號驗證

五種證號都從 `TaiwanIdentifiers` 取得，每一種都能用 `Validate` 驗證號碼，也能用 `Generate` 產生測試用的號碼。
