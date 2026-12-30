---
title: C# 民國年轉西元：民國日期解析與格式化
description: 用 C# 處理民國紀年：RocDateTime 和 DateTime、DateTimeOffset 之間可以隱含轉換，能解析「民國114年10月24日」這類字串，也能輸出「114/10/24」或中文數字的民國日期，民國前的日期同樣支援。
path: /roc-date
order: 40
nav: 民國日期
---
# 民國日期

`RocDateTime` 是民國紀年的日期時間，可以直接從 `DateTime` 指派，例如 2025 年 10 月 24 日用 `ToString("D")` 輸出「114年10月24日」。
