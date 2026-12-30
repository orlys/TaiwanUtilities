---
title: C# 台灣地址解析：拆解縣市、路段、巷弄與門牌
description: 用 C# 把台灣地址字串拆成縣市、行政區、村里、路、段、巷、弄、號、樓。解析時把「台」改成「臺」、全形數字轉半形，舊縣市名與郵局資料收錄的路名錯字也會換成現行名稱，原始輸入保留在 RawAddress。
path: /address
order: 20
nav: 地址
---
# 台灣地址解析

`PostalAddress.Parse` 把地址字串拆成 `City`、`District`、`Road`、`Number`、`Floor` 等屬性，遇到不是地址的字串會丟出 `FormatException`。
