---
title: Chinese Numerals and Uppercase Money Amounts in C# (Cheque Format)
description: Convert between Chinese numerals and decimal in C#, recognising Traditional and Simplified characters in lowercase and uppercase forms as well as full-width digits. For money, ChineseCurrency writes 壹佰貳拾參元肆角伍分 in the standard style, while the cheque style drops jiao and fen and always ends at whole yuan: 壹佰貳拾參元整.
path: /en/chinese-numerals
order: 50
nav: Chinese numerals
---
# Chinese Numerals and Uppercase Amounts

`ChineseNumeric` converts between Chinese numerals and `decimal`, `ChineseCurrency` writes money amounts in uppercase (financial) Chinese numerals, and `ToString("TWD")` gives the whole-yuan style (元整) used on cheques.

## How do I convert Chinese numerals and uppercase amounts in C#? {#quick-start}

Install TaiwanUtilities from NuGet. `ChineseNumeric.Parse` turns Chinese numerals such as 二千三百六十九 into a number and `ToString("TW")` writes them back in uppercase Traditional characters; for money use `ChineseCurrency`, where `twd` writes down to jiao and fen and `TWD` is the cheque style that always ends at 元整. Both types can be assigned straight to a `decimal`.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Chinese numerals and uppercase amounts
using TaiwanUtilities;

ChineseNumeric value = ChineseNumeric.Parse("二千三百六十九");
decimal number = value;              // 2369
string upper = value.ToString("TW"); // "貳仟參佰陸拾玖"

ChineseCurrency price = 123.45m;
string amount = price.ToString("twd"); // "壹佰貳拾參元肆角伍分"
string check = price.ToString("TWD");  // "壹佰貳拾參元整" (cheque style; jiao and fen are dropped)
```

## Which type and method should I use? {#api-overview}

Use `ChineseNumeric` for plain numbers and `ChineseCurrency` for money. Both are structs wrapping a `decimal`, and they convert implicitly to and from `decimal` and to and from each other. Format constants are in `ChineseNumericFormats` and `ChineseCurrencyFormats`, format strings are case-sensitive for both, and when parsing fails `Parse` throws `FormatException` while `TryParse` returns `false`.

| Task | Call | Returns |
|---|---|---|
| Chinese numerals to a number | [`ChineseNumeric.Parse(string)`](/api/chinese-numeric#parse-string) (Chinese) | `ChineseNumeric` |
| Parse without throwing on failure | [`ChineseNumeric.TryParse(string?, out ChineseNumeric)`](/api/chinese-numeric#try-parse-string-chinese-numeric) (Chinese) | `bool` |
| A number to Chinese numerals | [`ChineseNumeric.ToString(string?)`](/api/chinese-numeric#to-string-string) (Chinese) or [`ChineseNumeric.ToString(decimal, string)`](/api/chinese-numeric#to-string-decimal-string) (Chinese) | `string` |
| An uppercase amount to a number | [`ChineseCurrency.Parse(string)`](/api/chinese-currency#parse-string) (Chinese) | `ChineseCurrency` |
| Parse an amount without throwing on failure | [`ChineseCurrency.TryParse(string?, out ChineseCurrency)`](/api/chinese-currency#try-parse-string-chinese-currency) (Chinese) | `bool` |
| An amount to uppercase Chinese numerals | [`ChineseCurrency.ToString(string?)`](/api/chinese-currency#to-string-string) (Chinese) | `string` |
| Get the number out | `decimal d = value;` (implicit conversion) | `decimal` |

## Which Chinese numeral forms are recognised? {#parse}

`ChineseNumeric.Parse` recognises Traditional and Simplified characters in lowercase and uppercase forms (二, 貳, 贰) as well as full-width and half-width Arabic digits; forms can be mixed, and units can be left out with the number written digit by digit. Large units such as 萬, 億 and 兆, 點 for the decimal point and 負 for negative numbers are all parsed. Unrecognised characters and amounts containing 元 throw `FormatException`, and `TryParse` returns `false` for them.

```csharp Parse Chinese numerals
decimal mixed = ChineseNumeric.Parse("貳千參陸九");   // 2369 (mixed forms, units left out)
decimal digits = ChineseNumeric.Parse("一二三");      // 123 (digit by digit)
decimal large = ChineseNumeric.Parse("一億二千萬");   // 120000000
decimal fraction = ChineseNumeric.Parse("三點一四");  // 3.14
decimal negative = ChineseNumeric.Parse("負五");      // -5
decimal fullWidth = ChineseNumeric.Parse("２３６９"); // 2369 (full-width digits)
bool ok = ChineseNumeric.TryParse("廿一", out _);     // false (廿 is not recognised)
```

Simplified uppercase 贰仟参佰陆拾玖 also parses to 2369. Contracted forms such as 廿 and 卅, and the Simplified 两, are not recognised.

## Which output formats are available? {#formats}

`ChineseNumeric.ToString` accepts six formats: Traditional uppercase `TW`, Traditional lowercase `tw`, Simplified uppercase `CN`, Simplified lowercase `cn`, full-width digits `FW` and half-width digits `HW`. Formats are case-sensitive, so an unrecognised all-letter format such as `Tw` throws `FormatException`, while other formats such as `N2` are handed to `decimal`.

| Format | `ChineseNumericFormats` constant | 2369 becomes |
|---|---|---|
| `TW` | `TraditionalUppercase` | `貳仟參佰陸拾玖` |
| `tw` | `TraditionalLowercase` | `二千三百六十九` |
| `CN` | `SimplifiedUppercase` | `贰仟参佰陆拾玖` |
| `cn` | `SimplifiedLowercase` | `二千三百六十九` |
| `FW` | `FullWidth` | `２３６９` |
| `HW` | `HalfWidth` | `2369` |

```csharp Format Chinese numerals
using System.Globalization;

string ten = ChineseNumeric.ToString(10m, "TW");          // "拾"
string zeroUpper = ChineseNumeric.ToString(1005m, "TW");  // "壹仟零伍"
string zeroLower = ChineseNumeric.ToString(1005m, "tw");  // "一千〇五"
string fraction = ChineseNumeric.ToString(123.45m, "tw"); // "一百二十三點四五"

var value = new ChineseNumeric(2369m);
string grouped = value.ToString("N2", CultureInfo.InvariantCulture); // "2,369.00"
```

Zero is written 〇 in lowercase and 零 in uppercase. `ChineseNumeric` writes 10 as 拾 without a leading 壹; for amounts that need 壹拾, use `ChineseCurrency` from the next section. Formats such as `N2` follow `CultureInfo.CurrentCulture` when no culture is given.

## How are uppercase amounts written, and what's the difference between `twd` and `TWD`? {#currency}

`ChineseCurrency` writes amounts in uppercase Chinese numerals. `twd` is the standard style and the default for `ToString()`, writing out units below the yuan such as jiao and fen; `TWD` is the cheque style, which ignores jiao and fen and always ends at 元整 (whole yuan). The integer part is the same in both: 壹 is added in front of a leading 拾, and 負 in front of negative amounts.

| Amount | `twd` (standard) | `TWD` (cheque) |
|---|---|---|
| 123.45 | `壹佰貳拾參元肆角伍分` | `壹佰貳拾參元整` |
| 123.4 | `壹佰貳拾參元肆角整` | `壹佰貳拾參元整` |
| 123.99 | `壹佰貳拾參元玖角玖分` | `壹佰貳拾參元整` |
| 15 | `壹拾伍元整` | `壹拾伍元整` |
| 100000 | `壹拾萬元整` | `壹拾萬元整` |
| 1005 | `壹仟零伍元整` | `壹仟零伍元整` |
| 0.5 | `零元伍角整` | `零元整` |
| -100 | `負壹佰元整` | `負壹佰元整` |

`twd` writes down to the last non-zero unit, as small as 塵 (the 10th decimal place), and ends with 整 when it stops at 角 or the amount has no decimals. `TWD` simply drops jiao and fen, without rounding. The format constants are `ChineseCurrencyFormats.Dollar` (`twd`) and `ChineseCurrencyFormats.Check` (`TWD`).

In the other direction, use `ChineseCurrency.Parse`; the string must contain 元 or 圓:

```csharp Parse uppercase amounts
decimal amount = ChineseCurrency.Parse("壹佰貳拾參元肆角伍分"); // 123.45
decimal round = ChineseCurrency.Parse("一百二十三圓");          // 123
bool ok = ChineseCurrency.TryParse("壹佰貳拾參", out _);        // false (no 元 or 圓)
```

## Common pitfalls {#pitfalls}

Most problems come from mixing up the two types: writing an amount with `ChineseNumeric` loses the 壹 and the 元整, and passing an amount to `ChineseNumeric.Parse` throws. Next come the cheque style dropping jiao and fen, case-sensitive format strings, and the 新臺幣 (New Taiwan dollar) prefix in front of amounts.

- **Writing amounts with `ChineseNumeric`'s `TW` format**: `ChineseNumeric.ToString(100000m, "TW")` gives `拾萬`, with no leading 壹 and no 元整. Use `ChineseCurrency` for amounts: `new ChineseCurrency(100000m).ToString("TWD")` gives `壹拾萬元整`.
- **Passing a string containing 元 to `ChineseNumeric.Parse`**: `ChineseNumeric.Parse("一百二十三元")` throws `FormatException`, and so does any string containing 元, 圓, 角 or 整. Use `ChineseCurrency.Parse` for amounts.
- **Using `TWD` for amounts with jiao and fen**: 123.99 is written `壹佰貳拾參元整`; the 0.99 (九角九分) is simply dropped, with no rounding and no exception. Use `twd` where jiao and fen must appear, such as on receipts, and before writing a cheque, deal with the remainder according to your own rules.
- **Getting the case of a format string wrong**: `twd` and `TWD` are two different styles, and `Twd` throws `FormatException`. The `ChineseCurrencyFormats.Dollar` and `ChineseCurrencyFormats.Check` constants rule out typos.
- **Amounts prefixed with 新臺幣**: `ChineseCurrency.Parse("新臺幣壹佰元整")` throws `FormatException` because 新臺幣 isn't a number. Strip prefixes such as 新臺幣 or NT$ before parsing.

## How does it compare with other approaches? {#comparison}

.NET has no built-in formatting or parsing for Chinese numerals, so the usual options are writing the conversion yourself or copying a function from the internet. Converting the digits isn't hard; the hard parts are where 零 goes, grouping by 萬 and 億, the 壹拾 and 元整 in amounts, and parsing input that mixes forms or leaves out units.

- **.NET's built-in culture settings**: `CultureInfo("zh-TW")` controls the thousands separator, decimal point, currency symbol and negative number format, but the digits stay 0 to 9 and there is no uppercase Chinese numeral format.
- **Writing the conversion yourself**: a number like 2369 is quick to get right. The error-prone parts are zeros in the middle (1005 is 壹仟零伍), zeros in the thousands and hundreds after 萬 (10010 is 壹萬零壹拾), the leading 壹拾 in amounts, and parsing in the other direction.
- **TaiwanUtilities `ChineseNumeric` and `ChineseCurrency`**: convert in both directions, write amounts in either the standard or the cheque style, and parse Traditional and Simplified characters in both forms as well as full-width digits. 廿, 两 and the 新臺幣 prefix aren't recognised, and amounts can only be written in the two styles on this page.

## Related features {#related}

The Chinese formats of ROC dates, such as 民國一百一十四年十月二十四日, are written with the same Chinese numerals, and the date parser understands dates written in Chinese numerals too. Identifier validation and profanity filtering are other features for Taiwanese text, each with its own page.

:::cards
- [ROC dates](/en/roc-date) Parse and format ROC dates, including output in Chinese numerals. `RocDateTime`
- [Taiwan identifier validation](/en/identifiers) Validation and test numbers for five identifiers, including national ID numbers and Unified Business Numbers. `TaiwanIdentifiers`
- [Chinese profanity filter](/en/profanity) Detect and mask Chinese profanity, including Mandarin and Taiwanese Hokkien words and deliberate evasions. `ChineseProfanity`
:::
