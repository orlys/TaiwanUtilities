---
title: TaiwanUtilities: Taiwan Zip Codes, IDs, ROC Dates for .NET
description: A .NET library for Taiwan data: 3+3 zip codes, address parsing and English addresses, ID validation, ROC dates and holidays, Chinese numerals, profanity filter.
path: /en/
order: 0
---
# Taiwan Utilities for .NET

TaiwanUtilities is a .NET library for Taiwan-specific data: addresses and zip codes, Chinese numerals and money amounts, ROC (Minguo) dates and public holidays, identifier validation and generation, and a Chinese profanity filter. All the data is compiled into the package, so it [reads no files and makes no network calls at run time](/en/faq#offline); install it and start calling it.

:::stats
- **~80,000** current post office delivery rules
- **5** identifier types validated
- **All** current .NET versions
:::

## How do I install it and get started? {#install}

Install the TaiwanUtilities package from NuGet with the .NET CLI. Every type is in the `TaiwanUtilities` namespace, so add `using TaiwanUtilities;` and call it directly, with no initialization or configuration. The package supports every .NET LTS release still in support, plus .NET Standard 2.0 and .NET Framework 4.7.2; the differences between them are in the [FAQ](/en/faq#dotnet-versions).

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Minimal example
using TaiwanUtilities;

if (ZipCode.Find("台北市信義區市府路1號") is ZipCodeFoundResult found)
{
    Console.WriteLine(found.ZipCode); // 110204
}

bool valid = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675"); // true

RocDateTime date = new DateTime(2025, 10, 24);
Console.WriteLine(date.ToString("D")); // 114年10月24日
```

## Ask your AI assistant {#ask-ai}

Not sure which parts of your project TaiwanUtilities could replace? Paste the prompt below into your AI coding assistant. It reads [llms.txt](/llms.txt) to learn the package, then lists each place that could switch.

```prompt Prompt
Check which parts of our project the TaiwanUtilities .NET package (https://github.com/orlys/TaiwanUtilities) could handle. First read https://orlys.github.io/TaiwanUtilities/llms.txt to learn what it does and its API. Then find code in our project that handles Taiwan zip codes, addresses, ROC (Minguo) dates and holidays, ID numbers such as national IDs and business numbers, Chinese numerals and amounts, or profanity filtering, and list each place that could switch to the package, the matching API, and whether behavior would change.
```

## What can it do? {#features}

TaiwanUtilities covers six areas: zip codes, addresses, identifiers, ROC dates, Chinese numerals and profanity filtering, each with a main entry type. Each card below links to that feature's page, with runnable examples, a table of types and methods, common pitfalls, and a comparison with other approaches.

:::cards
- [Zip codes](/en/zipcode) Look up 3+3 zip codes from an address, validate addresses, and list candidates for a half-typed address. `ZipCode`
- [Addresses](/en/address) Split an address into city, road, lane, number and floor, and [convert it to an English address in Chunghwa Post format](/en/address-english). `PostalAddress`
- [Identifiers](/en/identifiers) Validate national ID numbers, Unified Business Numbers, citizen digital certificate numbers, mobile barcodes and donation codes, and generate numbers for tests. `TaiwanIdentifiers`
- [ROC dates](/en/roc-date) Parse and format ROC dates, convert them to and from DateTime, and [look up public holidays and make-up workdays](/en/holidays). `RocDateTime` `RocHolidayDataSet`
- [Chinese numerals](/en/chinese-numerals) Convert between Chinese numerals, uppercase money amounts and decimal; the check style ends at whole yuan (元整). `ChineseNumeric` `ChineseCurrency`
- [Profanity filter](/en/profanity) Detect and mask Chinese profanity, recognizing Mandarin and Taiwanese Hokkien terms and deliberate evasions. `ChineseProfanity`
:::
