---
title: TaiwanUtilities
description: 台灣常用資料的 .NET 工具庫。
path: /
order: 0
nav: 首頁
---
# TaiwanUtilities：台灣 .NET 工具庫（郵遞區號、證號、民國日期）

台灣常用資料的 .NET 工具庫，暫時的首頁內容，用來確認樣式。

## 安裝 {#install}

```shell 安裝
dotnet add package TaiwanUtilities
```

:::stats
- **約 8 萬** 郵局投遞規則
- **5 種** 證號驗證
- **4 個** .NET 目標框架
:::

## 功能 {#features}

:::cards
- [郵遞區號查詢](/#install) 地址查 3+3 郵遞區號，也能驗證地址，詳見[安裝](/#install)。 `ZipCode`
- [身分證與統一編號驗證](/#checksum) 五種證號的檢查碼驗證。 `TaiwanIdentifiers`
- [中文數字與大寫金額](/#about) 壹萬貳仟元整與 decimal 互轉。 `ChineseNumeric` `ChineseCurrency`
:::

## 身分證檢查碼怎麼算？ {#checksum}

:::checksum
1. 字母換成數字（例：Y → 31）
2. 各位數乘上權重（1 9 8 7 6 5 4 3 2 1 1）
3. 加總（例：Y190290172 的總和 140）
4. 能被 10 整除就有效（✓）
:::

```csharp 驗證身分證字號
using TaiwanUtilities;

var valid = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y190290172"); // true
```

## 關於 {#about}

這一段是暫時的內容，之後會改寫。資料都編在套件裡，執行期不讀檔也不連線，例如 `TaiwanIdentifiers.NationalIdentificationCardNumber.Validate`。

- **資料內嵌**：執行期不讀檔、不連線
- **目標框架**：`net10.0`、`net8.0`、`netstandard2.0`、`net472`

| 功能 | 型別 |
|---|---|
| 郵遞區號 | `ZipCode` |
| 證號 | `TaiwanIdentifiers.NationalIdentificationCardNumber` |
