---
title: C# 國定假日與辦公日曆表：查放假與補班
description: 用 C# 查台灣的國定假日、補假與補行上班日。資料來自行政院人事行政總處的辦公日曆表，從民國 87 年起內嵌在套件裡，CI 每天同步政府公告；不想等新版時，可以在執行期呼叫 RocHolidayDataSet.UpdateAsync() 自行更新。
path: /holidays
order: 41
---
# 國定假日與補班日

`RocDateTime.Holiday` 回傳 `RocHoliday`：`IsHoliday` 表示當天是否放假，`Description` 寫出原因，例如「補假」或「補行上班」。
