---
title: C# 地址中翻英：中華郵政格式的英文地址
description: 用 C# 把台灣中文地址轉成中華郵政格式的英文地址，路名用官方英譯，例如「臺北市中正區忠孝東路一段1號5樓」會轉成「5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City」。
path: /address-english
order: 21
---
# 地址中翻英

`PostalAddress.ToEnglish()` 輸出中華郵政格式的英文地址；缺少縣市或行政區，或路名與村里都查不到官方英譯時回傳 `null`。
