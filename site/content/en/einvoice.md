---
title: Validate Taiwan E-Invoice Mobile Barcodes and Donation Codes in C#
description: Validate Taiwan e-invoice mobile barcodes (a slash plus 7 characters) and donation codes (3 to 7 digits) in C#. Neither has a check digit, so TaiwanUtilities checks the format only; whether a barcode or donation code actually exists has to be queried through the Ministry of Finance E-Invoice Platform API, which requires an account.
path: /en/einvoice
order: 33
---
# E-Invoice Mobile Barcodes and Donation Codes

`TaiwanIdentifiers.ElectronicInvoiceMobileBarCode` and `TaiwanIdentifiers.ElectronicInvoiceDonateCode` check the format of Taiwan e-invoice mobile barcodes (手機條碼) and donation codes (捐贈碼), so badly formed codes are stopped before checkout or before an invoice is issued.

## How do I validate a mobile barcode or donation code in C#? {#quick-start}

Take `ElectronicInvoiceMobileBarCode` or `ElectronicInvoiceDonateCode` from `TaiwanIdentifiers` and call `Validate`: it returns `true` for a well-formed code and `false` otherwise, without throwing. Neither code has a check digit, so only the format can be checked. Whether a code really exists has to be queried through the Ministry of Finance E-Invoice Platform API, which requires an account.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Validate a mobile barcode and a donation code
using TaiwanUtilities;

bool barcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/2134567"); // true
bool donateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("2134567");  // true
```

## Which type and method should I use? {#api-overview}

Mobile barcodes and donation codes each have a validator on `TaiwanIdentifiers`, with just two method groups, `Validate` and `Generate`, and no options such as `applyOldRules`. `Generate()` builds a random code that fits the format and may happen to match a real barcode or donation code, so use it for test data only; see the [identifier overview](/en/identifiers#generate) for guidance.

| Task | Call | Returns |
|---|---|---|
| Validate a mobile barcode | [`ElectronicInvoiceMobileBarCode.Validate(string?)`](/api/taiwan-identifier#validate-string) (Chinese) | `bool` |
| Validate a donation code | [`ElectronicInvoiceDonateCode.Validate(string?)`](/api/taiwan-identifier#validate-string) (Chinese) | `bool` |
| Generate a mobile barcode for tests | [`ElectronicInvoiceMobileBarCode.Generate()`](/api/taiwan-identifier#generate) (Chinese) | `string` |
| Generate a donation code for tests | [`ElectronicInvoiceDonateCode.Generate()`](/api/taiwan-identifier#generate) (Chinese) | `string` |

## What is the mobile barcode format? {#mobile-barcode}

The mobile barcode is the e-invoice common carrier (共通性載具): consumers apply for one on the Ministry of Finance E-Invoice Platform and use it to store cloud invoices. The library checks for a leading `/` followed by 7 characters, each a digit, a letter, `.`, `-` or `+`, for 8 characters in total; letters are case-insensitive.

```csharp Mobile barcode format
ElectronicInvoiceMobileBarCode barcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode;

bool valid = barcode.Validate("/AB.-+12");     // true
bool lowercase = barcode.Validate("/ab12345"); // true (case-insensitive)
bool noSlash = barcode.Validate("2134567");    // false (missing the leading /)
bool tooLong = barcode.Validate("/ABCD1234");  // false (8 characters after the slash)
bool symbol = barcode.Validate("/ABCD$12");    // false ($ is not allowed)
```

The rules for applying for and using a mobile barcode are in the Fiscal Information Agency's [手機條碼申請、使用及相關注意事項](https://www.einvoice.nat.gov.tw/static/ptl/ein_upload/download/2142.pdf) (in Chinese).

## What is the donation code format? {#donate-code}

A donation code identifies a recipient agency or organisation; a consumer who shows it at checkout donates the cloud invoice to that recipient. The library accepts 3 to 7 digits with no letters or other symbols, and the Ministry of Finance's e-invoice data exchange specification also defines the donation code on an invoice as 3 to 7 characters.

```csharp Donation code format
ElectronicInvoiceDonateCode donateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode;

bool shortest = donateCode.Validate("123");     // true (3 digits)
bool longest = donateCode.Validate("2134567");  // true (7 digits)
bool tooShort = donateCode.Validate("00");      // false (only 2 digits)
bool tooLong = donateCode.Validate("12345678"); // false (8 digits)
bool letters = donateCode.Validate("ab3456");   // false (letters are not allowed)
```

The specification is the Fiscal Information Agency's [電子發票資料交換標準訊息建置指引](https://www.einvoice.nat.gov.tw/static/ptl/ein_upload/download/5340.pdf) (in Chinese): its donation recipient field (發票捐贈對象) takes either the recipient's Unified Business Number or the full donation code.

## Common pitfalls {#pitfalls}

Both validators check the format only, and the most common mistake is treating a pass as proof that the code exists. Also watch how you tell the two codes apart when one input box accepts both, and normalise the case of mobile barcodes before saving them. Leading and trailing whitespace is handled the same way as for the other identifiers.

- **Treating a pass as proof that the barcode exists**: a well-formed barcode that nobody has applied for returns `true`, and so does a mistyped one that still fits the format. When you need to confirm existence, call the platform's mobile barcode and donation code verification APIs; see [how it compares with other approaches](/en/einvoice#comparison).
- **One input box for both codes, but only one validator**: `ElectronicInvoiceDonateCode.Validate("/2134567")` returns `false`, and so does `ElectronicInvoiceMobileBarCode.Validate("2134567")`. Check for a leading `/` first: if it's there, validate a mobile barcode; if not, validate a donation code.
- **Not normalising case before saving**: both `/ab12345` and `/AB12345` pass, so the same barcode can end up stored two ways. Once it passes validation, convert it with `ToUpperInvariant()` before saving.
- **Whitespace and line breaks**: whitespace pasted along with the code makes validation fail, so `Trim()` first; other input handling is covered in [what validation checks](/en/identifiers#what-is-checked).

## How does it compare with other approaches? {#comparison}

Mobile barcodes and donation codes have no check digit, so offline you can only check the format, and a hand-written regular expression does the same job as this library. Only the Ministry of Finance E-Invoice Platform can confirm that a code exists: the API it offers businesses reports whether a barcode or donation code exists, but you have to apply for an account first.

- **The business API of the Ministry of Finance E-Invoice Platform**: the mobile barcode verification and donation code verification calls in its [API specification](https://www.einvoice.nat.gov.tw/static/ptl/ein_upload/download/17.pdf) (in Chinese) report whether the code you pass exists on the platform (`isExist` is `Y` or `N`), one code per request. You first need to apply to the Fiscal Information Agency for an app ID (AppID) and key, and have a fixed IP address enabled.
- **A hand-written regular expression**: it can do the same format check as this library. But .NET's `$` allows one extra newline at the end of the string, so `Regex.IsMatch("/2134567\n", "^/[0-9A-Z.+-]{7}$")` returns `true`; end the pattern with `\z` instead. You also have to decide whether to accept lowercase letters.
- **TaiwanUtilities `TaiwanIdentifiers`**: the same usage as the other three identifiers, runs offline, is case-insensitive and can generate test data. It checks the format only and never queries the Ministry of Finance.

## Related features {#related}

E-invoices often involve the Unified Business Number as well: businesses buying goods can ask for their number on the invoice, and it has a check digit that became divisible-by-5 from 2023. The citizen digital certificate is also an e-invoice common carrier; its number rules, and the comparison table for all five identifiers, are on the identifier overview page.

:::cards
- [Unified Business Number validation](/en/business-number) The divisible-by-5 rule from 2023 and how the check digit is calculated. `UnifiedBusinessNumber`
- [Taiwan identifier validation](/en/identifiers) The comparison table for all five identifiers, and the citizen digital certificate number format. `TaiwanIdentifiers`
- [Taiwan national ID and resident certificate numbers](/en/national-id) The check digit step by step, and how to validate new and old UI numbers. `NationalIdentificationCardNumber`
:::
