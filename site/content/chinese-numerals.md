---
title: C# 中文數字轉換與國字大寫金額
description: 用 C# 在中文數字與 decimal 之間互轉，繁體、簡體的大小寫和全形數字都認得。金額用 ChineseCurrency：一般寫法輸出「壹佰貳拾參元肆角伍分」，支票寫法照中央銀行的規範，角、分不計，輸出「壹佰貳拾參元整」。
path: /chinese-numerals
order: 50
nav: 中文數字
---
# 中文數字與大寫金額

`ChineseNumeric.Parse` 把中文數字轉成數值，`ChineseCurrency` 用 `ToString("TWD")` 輸出支票用的國字大寫金額。
