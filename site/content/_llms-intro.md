> TaiwanUtilities 是處理台灣在地資料的 .NET 程式庫：3+3 郵遞區號、地址解析與英文地址、證號驗證、民國日期與國定假日、中文數字與大寫金額、中文髒話過濾；資料內嵌在套件裡，查詢時不讀檔也不連線。
> TaiwanUtilities is a .NET library for Taiwan-specific data: 3+3 postal codes, address parsing and English addresses, ID validation, ROC dates and public holidays, Chinese numerals and currency, and Chinese profanity filtering; all data is embedded, so lookups never read files or use the network.
> {{applies}}

```shell 安裝指令
dotnet add package TaiwanUtilities
```

| 需求 | 命名空間 | 呼叫 | 回傳 |
|---|---|---|---|
| 從地址查 3+3 郵遞區號 | `TaiwanUtilities` | `ZipCode.Find(string)` | `ZipCodeResult` |
| 驗證地址並取得失敗原因 | `TaiwanUtilities` | `ZipCode.ValidateAddress(string)` | `PostalValidationResult` |
| 把地址拆成縣市、路、號、樓 | `TaiwanUtilities` | `PostalAddress.Parse(string)` | `PostalAddress` |
| 地址轉成中華郵政格式的英文地址 | `TaiwanUtilities` | `PostalAddress.ToEnglish()` | `string?` |
| 驗證身分證字號或居留證號 | `TaiwanUtilities` | `TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(string)` | `bool` |
| 驗證統一編號 | `TaiwanUtilities` | `TaiwanIdentifiers.UnifiedBusinessNumber.Validate(string)` | `bool` |
| 解析民國日期字串 | `TaiwanUtilities` | `RocDateTime.Parse(string)` | `RocDateTime` |
| 判斷某一天是否放假 | `TaiwanUtilities` | `RocDateTime.Holiday.IsHoliday` | `bool` |
| 中文數字轉成數值 | `TaiwanUtilities` | `ChineseNumeric.Parse(string)` | `ChineseNumeric` |
| 金額轉成國字大寫（格式 `TWD` 是支票寫法） | `TaiwanUtilities` | `ChineseCurrency.ToString(string)` | `string` |
| 偵測中文髒話 | `TaiwanUtilities` | `ChineseProfanity.Contains(string)` | `bool` |
| 遮蔽中文髒話 | `TaiwanUtilities` | `ChineseProfanity.Replace(string)` | `string?` |
