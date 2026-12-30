---
title: Taiwan ID Validation in C#: Five Identifiers, One API
description: Validate Taiwan national ID and resident certificate numbers, business numbers, citizen digital certificate numbers, mobile barcodes and donation codes in C#.
path: /en/identifiers
order: 30
nav: Identifiers
---
# Taiwan Identifier Validation

`TaiwanIdentifiers` provides validators for five Taiwan identifiers: each one checks a number's format and check digit with `Validate`, and produces numbers for tests with `Generate`.

## How do I validate Taiwan identifiers in C#? {#quick-start}

Install TaiwanUtilities from NuGet, take the identifier you need from `TaiwanIdentifiers`, and call `Validate`. It returns `true` when the number follows the rules, and `false` when it doesn't or is `null` or blank, without throwing. All five identifiers work the same way and differ only in the property name; every type is in the `TaiwanUtilities` namespace and needs no initialization.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Validate five identifiers
using TaiwanUtilities;

// National ID number
bool nationalId = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y190290172"); // true

// Unified Business Number
bool businessNumber = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675"); // true

// Citizen digital certificate number
bool certificate = TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AB12345678901234"); // true

// E-invoice mobile barcode
bool barcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/2134567"); // true

// E-invoice donation code
bool donateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("2134567"); // true
```

## Which five identifiers can it validate? {#overview}

`TaiwanIdentifiers` has five static properties, one per identifier. National ID numbers and Unified Business Numbers have a check digit, which `Validate` recalculates; citizen digital certificate numbers, mobile barcodes and donation codes have none, so only the length and the characters in each position are checked. The table lists each one's purpose, property name and validation rule; the details are on each identifier's own page.

| Identifier | Purpose | `TaiwanIdentifiers` property | Validation rule | Details |
|---|---|---|---|---|
| National ID number, resident certificate number | Identification numbers for citizens and foreign residents | `NationalIdentificationCardNumber` | 10 characters, starting with an uppercase letter, check digit verified | [National ID and resident certificate numbers](/en/national-id) |
| Unified Business Number | Numbers for businesses and withholding entities | `UnifiedBusinessNumber` | 8 digits, check digit verified, divisible by 5 from 2023 | [Unified Business Number validation](/en/business-number) |
| Citizen digital certificate number | The citizen digital certificate, which is also an e-invoice common carrier | `CitizenDigitalCertificateNumber` | 2 letters and 14 digits, no check digit | [This page](/en/identifiers#citizen-digital-certificate) |
| E-invoice mobile barcode | The common carrier consumers use to store cloud invoices | `ElectronicInvoiceMobileBarCode` | `/` followed by 7 digits, letters, or `.` `-` `+`, no check digit | [Mobile barcodes and donation codes](/en/einvoice) |
| E-invoice donation code | Donating an invoice to a recipient agency or organization | `ElectronicInvoiceDonateCode` | 3 to 7 digits, no check digit | [Mobile barcodes and donation codes](/en/einvoice) |

## Which method should I use? {#api-overview}

The types for all five identifiers inherit from the abstract class `TaiwanIdentifier` and share two method groups, `Validate` and `Generate`. National ID numbers and Unified Business Numbers also have a `Validate` overload with an extra `applyOldRules` parameter, which accepts old-format UI numbers or switches business numbers to the old rule. Every validator comes from `TaiwanIdentifiers`, and code outside the assembly can't create or inherit from them.

| Task | Call | Returns |
|---|---|---|
| Validate a number | [`TaiwanIdentifier.Validate(string?)`](/api/taiwan-identifier#validate-string) (Chinese) | `bool` |
| Validate a national ID, also accepting old-format UI numbers | [`NationalIdentificationCardNumber.Validate(string?, bool)`](/api/national-identification-card-number#validate-string-bool) (Chinese) | `bool` |
| Validate a business number with the old rule (divisible by 10) | [`UnifiedBusinessNumber.Validate(string?, bool)`](/api/unified-business-number#validate-string-bool) (Chinese) | `bool` |
| Generate a number for tests | [`TaiwanIdentifier.Generate()`](/api/taiwan-identifier#generate) (Chinese) | `string` |
| Generate reproducibly from a seeded `Random` | [`TaiwanIdentifier.Generate(Random)`](/api/taiwan-identifier#generate-random) (Chinese) | `string` |

To handle several identifiers with the same code, store the validators as `TaiwanIdentifier`, for example to pick a validator by form field:

```csharp Pick a validator by field
Dictionary<string, TaiwanIdentifier> validators = new()
{
    ["nationalId"] = TaiwanIdentifiers.NationalIdentificationCardNumber,
    ["businessNumber"] = TaiwanIdentifiers.UnifiedBusinessNumber,
};

bool valid = validators["businessNumber"].Validate("12345675"); // true
```

`Validate` called through `TaiwanIdentifier` uses each identifier's default rules: national IDs don't accept old-format UI numbers, and business numbers use the new rule. To pass `applyOldRules`, the variable must be typed as `NationalIdentificationCardNumber` or `UnifiedBusinessNumber`.

## What does validation check? {#what-is-checked}

`Validate` looks only at the number itself: its length, the characters each position allows, and the check digit for national ID numbers and Unified Business Numbers. It doesn't check whether the number was ever issued, who it belongs to or whether it's still valid, and it never goes online, so `true` only means the number follows the rules. To confirm a number exists, you have to query a government service; see [how it compares with other approaches](/en/identifiers#comparison).

Input isn't trimmed or converted to half-width first, and letter case depends on the identifier:

- Leading and trailing spaces and line breaks aren't removed: `" Y190290172"` and a number with a trailing `\n` both return `false`.
- Full-width digits don't count as digits: `Y19029017２` returns `false`.
- `null`, an empty string and a whitespace-only string return `false` without throwing.
- National ID letters must be uppercase, so `y190290172` returns `false`; citizen digital certificate numbers and mobile barcodes are case-insensitive, so `ab12345678901234` and `/ab12345` both return `true`.

## How do I validate a citizen digital certificate number? {#citizen-digital-certificate}

A citizen digital certificate number is 2 letters followed by 14 digits, 16 characters in all, with no check digit, so `TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate` only checks the length and the characters. Letters are case-insensitive; a digit where a letter belongs, a letter where a digit belongs, or a length other than 16 returns `false`.

```csharp Validate a citizen digital certificate number
CitizenDigitalCertificateNumber certificate = TaiwanIdentifiers.CitizenDigitalCertificateNumber;

bool valid = certificate.Validate("AB12345678901234");      // true
bool lowercase = certificate.Validate("ab12345678901234");  // true
bool tooShort = certificate.Validate("AB1234567890123");    // false (only 13 digits)
bool digitFirst = certificate.Validate("A112345678901234"); // false (the 2nd character must be a letter)
```

It only checks how the number is written; it doesn't read the IC card or check that the certificate is valid.

## How do I generate numbers for tests? {#generate}

Every identifier has `Generate()`, which produces a random number that always passes `Validate` for the same identifier, for use as fake data in unit tests. The numbers are random and may happen to match a real one, so use them only in tests, never as the number of any person or company.

```csharp Generate numbers for tests
string fakeId = TaiwanIdentifiers.NationalIdentificationCardNumber.Generate();
bool valid = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(fakeId); // true

// Pass a Random with a fixed seed to get the same number on every run
string first = TaiwanIdentifiers.UnifiedBusinessNumber.Generate(new Random(42));
string again = TaiwanIdentifiers.UnifiedBusinessNumber.Generate(new Random(42));
// first and again are the same
```

What each identifier's generated numbers look like — for example, the national ID validator only produces national ID numbers, and the business number validator produces numbers that pass both the new and the old rule — is on each identifier's page.

## Common pitfalls {#pitfalls}

The most common mistakes are passing user input straight to `Validate` and treating a pass as proof that the number exists. Trim the input first; a pass only means the format and check digit are correct; numbers from `Generate()` are test data only; and the old rules can't be used through `TaiwanIdentifier`.

- **Not trimming leading and trailing whitespace**: numbers copied from elsewhere can carry spaces or line breaks, and `Validate(" Y190290172")` returns `false`, so users think their number is wrong. `Trim()` before validating; convert full-width digits to half-width with `Normalize(NormalizationForm.FormKC)`, after which `"Y19029017２"` passes.
- **Treating a pass as proof the number exists**: a fake number with the right format and check digit returns `true` too, such as one from `Generate()`. When you need to confirm that a number exists or belongs to a particular person or company, query a government service instead; see [how it compares with other approaches](/en/identifiers#comparison).
- **Using `Generate()` numbers as real data**: a generated number may happen to belong to a real person or company, so writing it into production data or onto a public screen could mean using someone else's number. Use them only in tests.
- **Validating old-format numbers through `TaiwanIdentifier`**: the base type only has `Validate(string?)` with the default rules, so the old-format UI number `AA00000009` returns `false`. When you need the old rules, call `TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(text, applyOldRules: true)`.

## How does it compare with other approaches? {#comparison}

Besides this package, you can validate Taiwan identifiers with a regular expression alone, a hand-written checksum, a package that handles a single identifier, or a government service. The first three, like this package, look only at the number itself; only government services can tell you whether a number really exists, and they mean one-at-a-time lookups, downloading data, or applying for access.

- **A regular expression alone**: the quickest to write, but it only checks the format, so national IDs and business numbers with a wrong check digit pass. Examples are in the comparison sections for [national IDs](/en/national-id#comparison) and [business numbers](/en/business-number#comparison).
- **Writing the checksum yourself**: one dependency fewer. But the national ID letter table isn't in a regular order, and the business number's move to divisible-by-5 and the seventh-digit-7 case need handling too; code written before the rule change uses the old divisible-by-10 rule.
- **Packages that handle a single identifier**: NuGet has packages that validate only national IDs or only business numbers, a reasonable choice when you need just one. Before adopting one, check whether its business number check has moved to divisible-by-5 and whether its national ID check accepts new-format UI numbers.
- **Government services**: they can confirm a number's status, each with its own conditions. National ID card issuance records are looked up one at a time on a web page of the Ministry of the Interior's Department of Household Registration; business numbers can be matched against the Ministry of Finance's tax registration data; mobile barcodes and donation codes need calls to the Ministry of Finance E-Invoice Platform API, which you have to apply for first. Details are in the comparison sections for [national IDs](/en/national-id#comparison), [business numbers](/en/business-number#comparison), and [mobile barcodes and donation codes](/en/einvoice#comparison).
- **TaiwanUtilities `TaiwanIdentifiers`**: one usage pattern for all five identifiers, offline; business numbers use the new rule and handle the seventh-digit-7 case, national IDs also accept resident certificate numbers, and it can generate test numbers. It looks only at the number itself and doesn't confirm that a number exists.

## Related features {#related}

The four identifiers other than the citizen digital certificate number are covered on three pages, with mobile barcodes and donation codes sharing one. The national ID page works through the check digit step by step and covers new- and old-format UI numbers; the business number page covers the 2023 rule and the seventh-digit-7 calculation; the mobile barcode and donation code page covers the format rules and where to confirm that a code exists.

:::cards
- [Taiwan national ID and resident certificate numbers](/en/national-id) The check digit step by step, and how to validate new and old UI numbers. `NationalIdentificationCardNumber`
- [Unified Business Number validation](/en/business-number) The divisible-by-5 rule from 2023 and how the check digit is calculated. `UnifiedBusinessNumber`
- [Mobile barcodes and donation codes](/en/einvoice) E-invoice carrier and donation code formats, and where to confirm that a code exists. `ElectronicInvoiceMobileBarCode` `ElectronicInvoiceDonateCode`
:::
