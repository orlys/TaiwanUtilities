---
title: C# 3+3 郵遞區號查詢：離線、免申請
description: 用 C# 從地址查中華郵政 3+3 郵遞區號。資料內嵌在 TaiwanUtilities 套件裡，執行期不連網，也不需要申請中華郵政的介接服務；同一份資料還能驗證地址、說明查不到的原因，並替打到一半的地址列出候選路段。
path: /zipcode
order: 10
nav: 郵遞區號
---
# 3+3 郵遞區號查詢

`ZipCode.Find` 從地址查 6 碼的 3+3 郵遞區號，查到回傳 `ZipCodeFoundResult`，查不到回傳 `ZipCodeNotFoundResult`，不會丟例外。
