> TaiwanUtilities 是台灣在地資料的 .NET 工具庫，涵蓋郵遞區號、證號驗證、民國日期與辦公日曆、中文數字與髒話偵測。
> TaiwanUtilities is a .NET library for Taiwan-specific data: postal codes, ID validation, ROC dates and holidays, Chinese numerals and profanity detection.
> {{applies}}

```shell 安裝指令
dotnet add package TaiwanUtilities
```

| 需求 | 命名空間 | 呼叫 | 回傳 |
|---|---|---|---|
| 驗證身分證字號 | `TaiwanUtilities` | `TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(string)` | `bool` |
| 查郵遞區號 | `TaiwanUtilities` | `ZipCode.Find(string)` | `ZipCodeResult` |
| 地址轉英文 | `TaiwanUtilities` | `PostalAddress.ToEnglish()` | `string?` |
