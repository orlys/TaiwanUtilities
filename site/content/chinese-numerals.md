---
title: C# 中文數字轉換與國字大寫金額（含支票寫法）
description: 用 C# 在中文數字與 decimal 之間互轉，繁體、簡體的大小寫和全形數字都認得。金額用 ChineseCurrency：一般寫法輸出「壹佰貳拾參元肆角伍分」，支票寫法捨去角、分，一律寫到元整，輸出「壹佰貳拾參元整」。
path: /chinese-numerals
order: 50
nav: 中文數字
types: ChineseNumeric, ChineseNumericFormats, ChineseCurrency, ChineseCurrencyFormats
---
# 中文數字與大寫金額

`ChineseNumeric` 在中文數字與 `decimal` 之間互轉，`ChineseCurrency` 把金額寫成國字大寫，`ToString("TWD")` 是支票用的「元整」寫法。

## 怎麼用 C# 轉換中文數字與大寫金額？ {#quick-start}

從 NuGet 安裝 TaiwanUtilities。`ChineseNumeric.Parse` 把「二千三百六十九」這類中文數字轉成數值，`ToString("TW")` 反過來輸出國字大寫；金額交給 `ChineseCurrency`，`twd` 寫到角、分，`TWD` 是支票寫法，一律寫到「元整」。兩個型別都能直接指派給 `decimal`。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 中文數字與大寫金額
using TaiwanUtilities;

ChineseNumeric value = ChineseNumeric.Parse("二千三百六十九");
decimal number = value;              // 2369
string upper = value.ToString("TW"); // "貳仟參佰陸拾玖"

ChineseCurrency price = 123.45m;
string amount = price.ToString("twd"); // "壹佰貳拾參元肆角伍分"
string check = price.ToString("TWD");  // "壹佰貳拾參元整"（支票寫法，角、分不計）
```

## 該用哪個型別與方法？ {#api-overview}

一般數字用 `ChineseNumeric`，金額用 `ChineseCurrency`。兩者都是包著 `decimal` 的結構，和 `decimal` 之間、彼此之間都可以隱含轉換。`ChineseNumeric` 的格式常數在 `ChineseNumericFormats`，`ChineseCurrency` 的在 `ChineseCurrencyFormats`，兩者的格式字串都分大小寫；解析失敗時，`Parse` 丟 `FormatException`，`TryParse` 回傳 `false`。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 中文數字轉成數值 | [`ChineseNumeric.Parse(string)`](/api/chinese-numeric#parse-string) | `ChineseNumeric` |
| 解析失敗時不丟例外 | [`ChineseNumeric.TryParse(string?, out ChineseNumeric)`](/api/chinese-numeric#try-parse-string-chinese-numeric) | `bool` |
| 數值寫成中文數字 | [`ChineseNumeric.ToString(string?)`](/api/chinese-numeric#to-string-string) 或 [`ChineseNumeric.ToString(decimal, string)`](/api/chinese-numeric#to-string-decimal-string) | `string` |
| 大寫金額轉成數值 | [`ChineseCurrency.Parse(string)`](/api/chinese-currency#parse-string) | `ChineseCurrency` |
| 解析金額失敗時不丟例外 | [`ChineseCurrency.TryParse(string?, out ChineseCurrency)`](/api/chinese-currency#try-parse-string-chinese-currency) | `bool` |
| 金額寫成國字大寫 | [`ChineseCurrency.ToString(string?)`](/api/chinese-currency#to-string-string) | `string` |
| 取出數值 | `decimal d = value;`（隱含轉換） | `decimal` |

## 認得哪些中文數字的寫法？ {#parse}

`ChineseNumeric.Parse` 認得繁體與簡體的大小寫（二、貳、贰）、全形與半形的阿拉伯數字，大小寫可以混用，也可以省略單位逐位寫。萬、億、兆等大單位、表示小數的「點」與表示負數的「負」都能解析。不認得的字或含「元」的金額會丟 `FormatException`，`TryParse` 則回傳 `false`。

```csharp 解析中文數字
decimal mixed = ChineseNumeric.Parse("貳千參陸九");   // 2369（大小寫混用、省略單位）
decimal digits = ChineseNumeric.Parse("一二三");      // 123（逐位寫）
decimal large = ChineseNumeric.Parse("一億二千萬");   // 120000000
decimal fraction = ChineseNumeric.Parse("三點一四");  // 3.14
decimal negative = ChineseNumeric.Parse("負五");      // -5
decimal fullWidth = ChineseNumeric.Parse("２３６９"); // 2369（全形數字）
bool ok = ChineseNumeric.TryParse("廿一", out _);     // false（不認得「廿」）
```

簡體大寫的「贰仟参佰陆拾玖」同樣解析成 2369。「廿」「卅」這類合文與簡體的「两」不認得。

## 有哪些輸出格式？ {#formats}

`ChineseNumeric.ToString` 接受六種格式：繁體大寫 `TW`、繁體小寫 `tw`、簡體大寫 `CN`、簡體小寫 `cn`、全形數字 `FW` 與半形數字 `HW`。格式分大小寫，寫成 `Tw` 這種不認得的純英文字母會丟 `FormatException`；`N2` 這類其他格式交給 `decimal` 處理。

| 格式 | `ChineseNumericFormats` 常數 | 2369 的結果 |
|---|---|---|
| `TW` | `TraditionalUppercase` | `貳仟參佰陸拾玖` |
| `tw` | `TraditionalLowercase` | `二千三百六十九` |
| `CN` | `SimplifiedUppercase` | `贰仟参佰陆拾玖` |
| `cn` | `SimplifiedLowercase` | `二千三百六十九` |
| `FW` | `FullWidth` | `２３６９` |
| `HW` | `HalfWidth` | `2369` |

```csharp 格式化中文數字
using System.Globalization;

string ten = ChineseNumeric.ToString(10m, "TW");          // "拾"
string zeroUpper = ChineseNumeric.ToString(1005m, "TW");  // "壹仟零伍"
string zeroLower = ChineseNumeric.ToString(1005m, "tw");  // "一千〇五"
string fraction = ChineseNumeric.ToString(123.45m, "tw"); // "一百二十三點四五"

var value = new ChineseNumeric(2369m);
string grouped = value.ToString("N2", CultureInfo.InvariantCulture); // "2,369.00"
```

小寫的零寫成「〇」，大寫寫成「零」。`ChineseNumeric` 的 10 寫成「拾」，開頭不加「壹」；金額要「壹拾」時用下一節的 `ChineseCurrency`。`N2` 這類格式沒有指定文化時，跟著執行環境的 `CultureInfo.CurrentCulture`。

## 大寫金額怎麼寫？`twd` 和 `TWD` 差在哪？ {#currency}

`ChineseCurrency` 用國字大寫寫出金額。`twd` 是一般寫法，也是 `ToString()` 的預設，會寫出角、分以下的單位；`TWD` 是支票寫法，角、分不計，一律寫到「元整」。兩種寫法的整數部分相同，以「拾」開頭時會補上「壹」，負數前面加「負」。

| 金額 | `twd`（一般寫法） | `TWD`（支票寫法） |
|---|---|---|
| 123.45 | `壹佰貳拾參元肆角伍分` | `壹佰貳拾參元整` |
| 123.4 | `壹佰貳拾參元肆角整` | `壹佰貳拾參元整` |
| 123.99 | `壹佰貳拾參元玖角玖分` | `壹佰貳拾參元整` |
| 15 | `壹拾伍元整` | `壹拾伍元整` |
| 100000 | `壹拾萬元整` | `壹拾萬元整` |
| 1005 | `壹仟零伍元整` | `壹仟零伍元整` |
| 100.05 | `壹佰元零伍分` | `壹佰元整` |
| 0.5 | `零元伍角整` | `零元整` |
| -100 | `負壹佰元整` | `負壹佰元整` |

`twd` 寫到最後一個不是零的單位為止，最小到「塵」（小數第 10 位）；中間空著的單位補一個「零」，100.05 寫成「壹佰元零伍分」；只寫到「角」或沒有小數時，結尾補「整」。`TWD` 直接捨去角、分，不四捨五入。格式常數是 `ChineseCurrencyFormats.Dollar`（`twd`）與 `ChineseCurrencyFormats.Check`（`TWD`）。

反方向用 `ChineseCurrency.Parse`，字串裡一定要有「元」或「圓」：

```csharp 解析大寫金額
decimal amount = ChineseCurrency.Parse("壹佰貳拾參元肆角伍分"); // 123.45
decimal round = ChineseCurrency.Parse("一百二十三圓");          // 123
bool ok = ChineseCurrency.TryParse("壹佰貳拾參", out _);        // false（沒有「元」或「圓」）
```

## 要注意 {#pitfalls}

中文數字與金額的問題，多半出在把兩個型別混用：用 `ChineseNumeric` 寫金額會少了「壹」與「元整」，把金額交給 `ChineseNumeric.Parse` 會丟例外。其次是支票寫法會捨去角分、格式字串分大小寫，以及金額前面的「新臺幣」。

- **用 `ChineseNumeric` 的 `TW` 格式寫金額**：`ChineseNumeric.ToString(100000m, "TW")` 得到 `拾萬`，少了開頭的「壹」，也沒有「元整」。金額改用 `ChineseCurrency`，`new ChineseCurrency(100000m).ToString("TWD")` 得到 `壹拾萬元整`。
- **把含「元」的字串交給 `ChineseNumeric.Parse`**：`ChineseNumeric.Parse("一百二十三元")` 丟 `FormatException`，含「元」「圓」「角」「整」的字串都一樣。金額改用 `ChineseCurrency.Parse`。
- **金額有角、分卻用 `TWD`**：123.99 元寫成 `壹佰貳拾參元整`，九角九分直接捨去，不會四捨五入，也不會丟例外。收據這類要寫出角分的地方用 `twd`；開支票前，先依自己的規則處理零頭。
- **格式字串的大小寫寫錯**：`twd` 與 `TWD` 是兩種寫法，寫成 `Twd` 會丟 `FormatException`。用 `ChineseCurrencyFormats.Dollar` 與 `ChineseCurrencyFormats.Check` 常數就不會寫錯。
- **金額前面帶「新臺幣」**：`ChineseCurrency.Parse("新臺幣壹佰元整")` 丟 `FormatException`，因為「新臺幣」不是數字。解析前先去掉「新臺幣」「NT$」這類前綴。

## 跟其他做法比較 {#comparison}

.NET 沒有內建中文數字的格式化與解析，所以常見的做法是自己寫轉換，或從網路上複製一段函式。數字本身不難換，難在「零」放在哪裡、萬與億的分段、金額的「壹拾」與「元整」，以及解析時大小寫混用、省略單位的寫法。

- **.NET 內建的文化設定**：`CultureInfo("zh-TW")` 決定千分位、小數點、貨幣符號與負數的寫法，數字仍是 0 到 9，沒有國字大寫的格式。
- **自己寫轉換**：2369 這種數字很快就能寫出來。容易出錯的是中間的零（1005 是「壹仟零伍」）、萬後面的千位、百位是零（10010 是「壹萬零壹拾」）、金額開頭的「壹拾」，以及反方向的解析。
- **TaiwanUtilities 的 `ChineseNumeric` 與 `ChineseCurrency`**：兩個方向都能轉，金額分一般與支票兩種寫法，解析認得繁簡大小寫與全形數字。「廿」「两」與「新臺幣」前綴不認得，金額的寫法只有本頁列出的兩種。

## 還有哪些相關功能？ {#related}

民國日期的中文格式也是用同一套中文數字寫出來的，例如「民國一百一十四年十月二十四日」，解析時也認得中文數字的日期。證號驗證與髒話過濾同樣是處理台灣在地文字的功能，各有專頁。

:::cards
- [民國日期](/roc-date) 民國日期的解析與格式化，能輸出中文數字的日期。 `RocDateTime`
- [台灣證號驗證](/identifiers) 身分證字號、統一編號等五種證號的驗證與測試號碼。 `TaiwanIdentifiers`
- [中文髒話過濾](/profanity) 偵測並遮蔽中文髒話，認得國語、閩南語用字與刻意規避的寫法。 `ChineseProfanity`
:::
