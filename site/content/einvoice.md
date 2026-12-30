---
title: C# 電子發票手機條碼與捐贈碼驗證
description: 用 C# 驗證電子發票的手機條碼（/ 加 7 碼）與捐贈碼（3 至 7 碼數字）。兩者都沒有檢查碼，TaiwanUtilities 只驗證格式；條碼或捐贈碼是否真的存在，要查財政部的電子發票服務。
path: /einvoice
order: 33
---
# 手機條碼與捐贈碼

`TaiwanIdentifiers.ElectronicInvoiceMobileBarCode` 驗證 `/` 開頭加 7 碼的手機條碼，`TaiwanIdentifiers.ElectronicInvoiceDonateCode` 驗證 3 至 7 碼數字的捐贈碼。
