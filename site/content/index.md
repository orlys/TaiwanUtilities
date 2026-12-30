---
title: TaiwanUtilities：台灣 .NET 工具庫（郵遞區號、證號、民國日期）
description: 台灣在地資料的 .NET 程式庫：中華郵政 3+3 郵遞區號查詢、地址解析與官方英文地址、身分證字號／統一編號／自然人憑證／電子發票載具與捐贈碼的驗證與產生、民國日期與國定假日、中文數字與大寫金額、中文髒話過濾。資料內嵌於套件，執行期不讀檔、不連線。
path: /
order: 0
---
# 台灣 .NET 工具庫 TaiwanUtilities

處理台灣在地資料的 .NET 程式庫：地址與郵遞區號、中文數字與金額、民國日期與國定假日、證號的驗證與產生、中文髒話過濾。資料都編在套件裡，[執行期不讀檔也不連線](/faq#offline)，裝好就能直接呼叫。

:::stats
- **約 8 萬** 最新郵局投遞規則
- **5 種** 證號驗證
- **全部** 現行 .NET 版本
:::

## 怎麼安裝與開始使用？ {#install}

用 .NET CLI 從 NuGet 安裝 TaiwanUtilities 套件。所有型別都在 `TaiwanUtilities` 命名空間，加上 `using TaiwanUtilities;` 就能直接呼叫，不需要初始化或設定。套件支援現行仍受支援的 .NET LTS 版本、.NET Standard 2.0 與 .NET Framework 4.7.2，各版本的差異見[常見問題](/faq#dotnet-versions)。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 最短範例
using TaiwanUtilities;

if (ZipCode.Find("台北市信義區市府路1號") is ZipCodeFoundResult found)
{
    Console.WriteLine(found.ZipCode); // 110204
}

bool valid = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675"); // true

RocDateTime date = new DateTime(2025, 10, 24);
Console.WriteLine(date.ToString("D")); // 114年10月24日
```

## 讓 AI 助手幫你評估 {#ask-ai}

不確定專案裡哪些程式碼能換成 TaiwanUtilities？把下面這段提示詞貼給你的 AI 程式助手，它會讀 [llms.txt](/llms.txt) 了解套件，再逐項列出可以替換的位置。

```prompt 提示詞
看看 TaiwanUtilities（https://github.com/orlys/TaiwanUtilities）這個 .NET 套件可以幫我們處理哪些部分。先讀 https://orlys.github.io/TaiwanUtilities/llms.txt 了解它的功能和 API，再找出我們專案裡自己處理郵遞區號、地址、民國日期與假日、身分證字號或統一編號等證號、中文數字與金額、髒話過濾的程式碼，列出每個可以換成這個套件的位置、對應的 API，以及換掉後行為會不會不同。
```

## 有哪些功能？ {#features}

TaiwanUtilities 涵蓋六個功能領域：郵遞區號、地址、證號、民國日期、中文數字與髒話過濾，每個領域都有主要的入口型別。下面每張卡片連到該功能的說明頁，頁內有可以直接執行的範例、型別與方法對照表、常見誤用，以及跟其他做法的比較。

:::cards
- [郵遞區號](/zipcode) 用地址查 3+3 郵遞區號、驗證地址，打到一半的地址也能列出候選。 `ZipCode`
- [地址](/address) 把地址拆成縣市、路、巷、號、樓，也能[轉成中華郵政格式的英文地址](/address-english)。 `PostalAddress`
- [證號](/identifiers) 驗證身分證字號、統一編號、自然人憑證、手機條碼與捐贈碼，也能產生測試用的號碼。 `TaiwanIdentifiers`
- [民國日期](/roc-date) 民國日期的解析與格式化，可以和 DateTime 互轉，也能[查國定假日與補班日](/holidays)。 `RocDateTime` `RocHolidayDataSet`
- [中文數字](/chinese-numerals) 中文數字、大寫金額與 decimal 互轉，支票寫法到元整。 `ChineseNumeric` `ChineseCurrency`
- [髒話過濾](/profanity) 偵測並遮蔽中文髒話，認得國語、閩南語用字與刻意規避的寫法。 `ChineseProfanity`
:::
