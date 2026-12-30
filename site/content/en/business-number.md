---
title: Taiwan Unified Business Number Validation in C# (Divisible by 5 from 2023)
description: Validate Taiwan's 8-digit Unified Business Number (UBN, 統一編號) in C#. From 2023 the Ministry of Finance relaxed the checksum rule from divisible by 10 to divisible by 5; TaiwanUtilities uses the new rule by default and older numbers still pass. Includes a step-by-step checksum walkthrough and the special case when the seventh digit is 7.
path: /en/business-number
order: 32
---
# Taiwan Unified Business Number Validation

`TaiwanIdentifiers.UnifiedBusinessNumber.Validate` checks the format and check digit of an 8-digit Unified Business Number (統一編號), using by default the divisible-by-5 rule the Ministry of Finance introduced from 2023.

## How do I validate a Unified Business Number in C#? {#quick-start}

Get the validator from `TaiwanIdentifiers.UnifiedBusinessNumber` and call `Validate`. It returns `true` when the input is eight digits with a valid check digit and `false` otherwise, without throwing. The default is the divisible-by-5 rule in force from 2023, and numbers issued under the old rule pass as well.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Validate a business number
using TaiwanUtilities;

UnifiedBusinessNumber businessNumber = TaiwanIdentifiers.UnifiedBusinessNumber;

bool valid = businessNumber.Validate("12345675");   // true
bool newRule = businessNumber.Validate("00000011"); // true (passes the new rule only)
bool tooShort = businessNumber.Validate("1234567"); // false (only 7 digits)
```

## Which method should I use? {#api-overview}

There is one validator, `UnifiedBusinessNumber`. `Validate(string?)` applies the new rule; `Validate(string?, bool)` with `applyOldRules` set to `true` switches to the old divisible-by-10 rule and rejects numbers that only satisfy the new one. Numbers from `Generate()` have a sum divisible by 10, so they pass under both rules.

| Task | Call | Returns |
|---|---|---|
| Validate with the new rule (divisible by 5) | [`UnifiedBusinessNumber.Validate(string?)`](/api/taiwan-identifier#validate-string) (Chinese) | `bool` |
| Validate with the old rule (divisible by 10) | [`UnifiedBusinessNumber.Validate(string?, bool)`](/api/unified-business-number#validate-string-bool) (Chinese) | `bool` |
| Generate a business number for tests | [`UnifiedBusinessNumber.Generate()`](/api/taiwan-identifier#generate) (Chinese) | `string` |
| Generate from a seeded `Random` | [`UnifiedBusinessNumber.Generate(Random)`](/api/taiwan-identifier#generate-random) (Chinese) | `string` |

The methods shared by all five identifiers, and guidance on generating test numbers, are on the [identifier overview](/en/identifiers#api-overview).

## What is the 2023 Unified Business Number rule? {#rule-2023}

In December 2021 the Fiscal Information Agency, Ministry of Finance, announced that unused business numbers were expected to run out in 2024, so to add numbers while staying compatible with existing ones, the check changed from "divisible by 10" to "divisible by 5". The notice asked public and private organisations to update their validation code by 31 March 2023, with new numbers released gradually from April 2023 depending on how many old numbers remained.

The notice, with worked examples in its attachment: the Fiscal Information Agency's [營利事業統一編號檢查碼邏輯修正說明](https://www.fia.gov.tw/singlehtml/3?cntId=c4d9cff38c8642ef8872774ee9987283) (in Chinese), which explains the revised check-digit logic.

The new rule relaxes the old one. A sum divisible by 10 is always divisible by 5, so existing numbers remain valid under the new rule, while new numbers whose sum is only divisible by 5 are rejected under the old rule.

```csharp New and old rules
UnifiedBusinessNumber businessNumber = TaiwanIdentifiers.UnifiedBusinessNumber;

bool newRule = businessNumber.Validate("00000011");                      // true
bool oldRule = businessNumber.Validate("00000011", applyOldRules: true); // false
bool both = businessNumber.Validate("12345675", applyOldRules: true);    // true
```

Ordinary validation doesn't need `applyOldRules`. It is for finding the numbers that systems still on the old rule would reject — for example, screening data before passing it to a downstream system that hasn't been updated yet.

## How is the Unified Business Number checksum calculated? {#checksum}

Multiply the eight digits by the weights 1, 2, 1, 2, 1, 2, 4, 1, add the two digits of each product together, and sum the results: the number is valid if the total is divisible by 5, or by 10 under the old rule. When the seventh digit is 7, its product 28 has a digit sum of 10, and the number is also valid if the total plus 1 is divisible. Here is `12345675` worked through:

:::checksum
1. Multiply the digits `1 2 3 4 5 6 7 5` by the weights `1 2 1 2 1 2 4 1` in order: `1 4 3 8 5 12 28 5`.
2. Add the tens and units digits of each product: `12` becomes `3`, `28` becomes `10`, and the rest stay the same, giving `1 4 3 8 5 3 10 5`.
3. Sum them: `1 + 4 + 3 + 8 + 5 + 3 + 10 + 5 = 39`, which is not divisible by 5.
4. The seventh digit is 7, so check `39 + 1 = 40`: it is divisible by 5 and by 10, so `12345675` is valid under both rules.
:::

The Ministry of Finance describes this differently: once the digits of 28 add up to 10, add those digits again and take either 1 or 0, giving totals of 30 and 29, and the number is valid if either one is divisible. The library computes 39 using 10 and checks 39 + 1 only when 39 fails. 40 and 30 leave the same remainder when divided by 5 or 10, as do 39 and 29, so both descriptions give the same result.

`00000011` is a number that only satisfies the new rule: the 1s in positions 7 and 8 are multiplied by 4 and 1, so the total is 5, which is divisible by 5 but not by 10.

## Common pitfalls {#pitfalls}

The most common problem is validation code written before the rule change, which stops newly issued numbers from being entered. Others are treating `applyOldRules: true` as the stricter option and storing the number as an integer, which drops leading zeros. Leading and trailing whitespace is handled the same way as for the other identifiers.

- **Keeping an old divisible-by-10 check**: numbers issued under the new rule that only satisfy it, such as `00000011`, are rejected, so companies with new numbers can't enter them. Use `Validate(text)` with just the number and leave out `applyOldRules`.
- **Treating `applyOldRules: true` as the stricter check**: it isn't stricter; it is the old rule that has been replaced, and it rejects new numbers. Pass `true` only when you need to mimic an old system.
- **Storing the number as `int` or `long`**: leading zeros disappear, `00000011` becomes `11`, and `Validate("11")` returns `false`. Always store business numbers as strings.
- **Whitespace and line breaks**: whitespace pasted along with the number makes validation fail, so `Trim()` first; other input handling is covered in [what validation checks](/en/identifiers#what-is-checked).

## How does it compare with other approaches? {#comparison}

You can also validate a business number with a regular expression on its own, a hand-written checksum or a package that only handles business numbers, or by matching it against the Ministry of Finance's tax registration data. The first three only look at the number itself; the ministry's data and API can confirm that a number belongs to an operating business, but you have to download the whole dataset or apply for an account.

- **A regular expression such as `^\d{8}$`**: any eight digits pass, such as `12345678`, whose check digit is wrong; and .NET's `\d` also matches full-width digits, so `１２３４５６７５` passes too.
- **Writing the checksum yourself**: there is plenty of sample code online, but versions written before the rule change use divisible-by-10 and reject new numbers. The seventh-digit-7 case needs handling too: `12345675` sums to 39, and looking only at that number would wrongly reject it.
- **Packages that only handle business numbers**: NuGet has some. Before adopting one, check that it has moved to divisible-by-5 and handles the seventh-digit-7 case.
- **The Fiscal Information Agency's [nationwide business tax registration dataset](https://data.gov.tw/dataset/9400)** (全國營業(稅籍)登記資料集, in Chinese): official data on the government open data platform, updated daily, with fields such as the business number, business name and business address, so you can confirm that a number belongs to an operating business. It only covers businesses that are currently operating, and the files are large; you download and match them yourself.
- **The business API of the Ministry of Finance E-Invoice Platform**: its [API specification](https://www.einvoice.nat.gov.tw/static/ptl/ein_upload/download/17.pdf) (in Chinese) includes a query for whether a business number belongs to a registered business. You first need to apply to the Fiscal Information Agency for an app ID (AppID) and key, and have a fixed IP address enabled.
- **TaiwanUtilities `UnifiedBusinessNumber`**: works offline, handles bulk validation, uses the new rule by default, handles the seventh-digit-7 case, and can switch back to the old rule when needed. It only looks at the number itself; it doesn't confirm that the company exists or is still operating.

## Related features {#related}

The four other identifiers are also on `TaiwanIdentifiers` and are used the same way: national ID and resident certificate numbers have a check digit, while citizen digital certificate numbers, mobile barcodes and donation codes are checked for format only. Mobile barcodes and donation codes, which are often handled alongside business numbers when issuing e-invoices, have their own page.

:::cards
- [Taiwan identifier validation](/en/identifiers) What each of the five identifiers is for, its property name and validation rule, and how to generate test numbers. `TaiwanIdentifiers`
- [Taiwan national ID and resident certificate numbers](/en/national-id) The check digit step by step, and how to validate new and old UI numbers. `NationalIdentificationCardNumber`
- [Mobile barcodes and donation codes](/en/einvoice) E-invoice carrier and donation code formats, and where to confirm that a code exists. `ElectronicInvoiceMobileBarCode` `ElectronicInvoiceDonateCode`
:::
