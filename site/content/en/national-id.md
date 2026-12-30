---
title: Taiwan National ID Validation in C#: Checksum Algorithm and ARC Numbers
description: Validate Taiwan (ROC) national ID numbers and foreign residents' UI numbers (resident certificate or ARC numbers) in C#, with the check digit worked through step by step. One validator accepts both; pass applyOldRules: true to also accept the old format issued before 2021, whose second character is A to D. The letter must be uppercase.
path: /en/national-id
order: 31
---
# Taiwan National ID and Resident Certificate Numbers

`TaiwanIdentifiers.NationalIdentificationCardNumber.Validate` checks the format and check digit of a Taiwan (Republic of China) national ID number or a foreign resident's UI number (統一證號, the number on a resident certificate), and returns `true` when both are correct.

## How do I validate a Taiwan national ID number in C#? {#quick-start}

Get the validator from `TaiwanIdentifiers.NationalIdentificationCardNumber` and call `Validate`. It returns `true` when the number has 10 characters, starts with an uppercase letter, has 1, 2, 8 or 9 as its second character and ends in a correct check digit; anything else returns `false` without throwing. The same method accepts the new-format UI numbers issued to foreign residents, usually called resident certificate or ARC numbers.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Validate a national ID number
using TaiwanUtilities;

NationalIdentificationCardNumber nationalId = TaiwanIdentifiers.NationalIdentificationCardNumber;

bool valid = nationalId.Validate("Y190290172");      // true
bool resident = nationalId.Validate("A800000014");   // true (new-format UI number)
bool wrongCheck = nationalId.Validate("Y190290173"); // false (wrong check digit)
bool lowercase = nationalId.Validate("y190290172");  // false (the letter must be uppercase)
```

## Which method should I use? {#api-overview}

National ID numbers and UI numbers share one validator, `NationalIdentificationCardNumber`. `Validate(string?)` accepts national ID numbers and new-format UI numbers; the overload `Validate(string?, bool)` also accepts old-format UI numbers issued before 2021 when `applyOldRules` is `true`. `Generate()` only produces national ID numbers, never UI numbers.

| Task | Call | Returns |
|---|---|---|
| Validate a national ID or new-format UI number | [`NationalIdentificationCardNumber.Validate(string?)`](/api/taiwan-identifier#validate-string) (Chinese) | `bool` |
| Also accept old-format UI numbers | [`NationalIdentificationCardNumber.Validate(string?, bool)`](/api/national-identification-card-number#validate-string-bool) (Chinese) | `bool` |
| Generate a national ID number for tests | [`NationalIdentificationCardNumber.Generate()`](/api/taiwan-identifier#generate) (Chinese) | `string` |
| Generate from a seeded `Random` | [`NationalIdentificationCardNumber.Generate(Random)`](/api/taiwan-identifier#generate-random) (Chinese) | `string` |

The methods shared by all five identifiers, and guidance on generating test numbers, are on the [identifier overview](/en/identifiers#api-overview).

## What is the format of a Taiwan ID number and a resident certificate number? {#format}

Both have 10 characters: a letter, a gender code, more digits and a check digit at the end. On a national ID the letter stands for a special municipality, county or city and the second character is 1 or 2; new-format UI numbers, issued since 2 January 2021, follow the same layout as citizens' numbers, with 8 (male) or 9 (female) as the second character.

| Number | Second character | `Validate(text)` | `Validate(text, applyOldRules: true)` |
|---|---|---|---|
| National ID number | `1` or `2` | Accepted | Accepted |
| New-format UI number (issued from 2 January 2021) | `8` or `9` | Accepted | Accepted |
| Old-format UI number (issued up to 1 January 2021) | `A` to `D` | Rejected | Accepted |

- The national ID encoding is set out in Article 3 of the Ministry of the Interior's regulation on national ID card and household certificate formats, [國民身分證及戶口名簿格式內容製發相片影像檔建置管理辦法](https://glrs.moi.gov.tw/LawContent.aspx?id=FL047559) (in Chinese).
- What each character of a new-format UI number means: the National Immigration Agency's [新式統號的具體格式](https://www.immigration.gov.tw/5385/12162/238449/240415) (in Chinese). How old and new UI numbers are defined and replaced: the agency's [外來人口統一證號申請及換發送件須知](https://www.immigration.gov.tw/5385/7445/238440/238446/247454/cp_news) (in Chinese).

## How is the Taiwan ID check digit calculated? {#checksum}

Replace the leading letter with its two-digit code, which turns the number into 11 digits. Multiply them by the weights 1, 9, 8, 7, 6, 5, 4, 3, 2, 1, 1 and add the products: the number is valid when the sum is divisible by 10, and the last digit is there to round the sum up to a multiple of 10. Here is `Y190290172` worked through:

:::checksum
1. `Y` becomes `31`, so the number turns into 11 digits: `3 1 1 9 0 2 9 0 1 7 2`.
2. Multiply by the weights `1 9 8 7 6 5 4 3 2 1 1` in order: `3 9 8 63 0 10 36 0 2 7 2`.
3. Add them up: `3 + 9 + 8 + 63 + 0 + 10 + 36 + 0 + 2 + 7 + 2 = 140`.
4. 140 is divisible by 10, so the check digit of `Y190290172` is correct.
:::

The letter codes don't quite follow alphabetical order:

| Letter | Code |
|---|---|
| `A` to `H` | 10 to 17 |
| `J` to `N` | 18 to 22 |
| `P` to `V` | 23 to 29 |
| `X`, `Y`, `W`, `Z`, `I`, `O` | 30, 31, 32, 33, 34, 35 respectively |

The second character of an old-format UI number is also a letter. The library uses the last digit of that letter's code — `A` is 0, `B` is 1, `C` is 2, `D` is 3 — and the rest of the calculation is the same. New-format UI numbers already have a digit in second place, so they are checked exactly like national ID numbers.

## How do I validate a resident certificate (ARC) number? {#resident-certificate}

UI numbers for foreign residents are issued by the National Immigration Agency, Ministry of the Interior, and `Validate` accepts the new format issued since 2 January 2021 by default. Old-format numbers issued before 2021 are two letters followed by eight digits and are only accepted with `applyOldRules: true`; the agency has announced that old numbers can be used until 31 December 2030.

```csharp New and old UI numbers
NationalIdentificationCardNumber nationalId = TaiwanIdentifiers.NationalIdentificationCardNumber;

bool newFormat = nationalId.Validate("A800000014");                          // true
bool oldFormat = nationalId.Validate("AA00000009");                          // false
bool oldAccepted = nationalId.Validate("AA00000009", applyOldRules: true);   // true
bool stillAccepted = nationalId.Validate("Y190290172", applyOldRules: true); // true
```

`applyOldRules: true` only adds one more accepted format: national ID numbers and new-format UI numbers still pass.

## Common pitfalls {#pitfalls}

Most problems with ID validation come from letter case, old-format UI numbers and test data. The letter must be uppercase, old-format UI numbers fail unless you pass `applyOldRules`, and `Generate()` only produces national ID numbers, so it never exercises the resident-number path. Leading and trailing whitespace is handled the same way as for the other identifiers.

- **Users typing a lowercase letter**: `Validate("y190290172")` returns `false` even though the number itself is correct. Convert it with `ToUpperInvariant()` before validating. Citizen digital certificate numbers and mobile barcodes are case-insensitive; only the national ID requires uppercase.
- **Leaving out `applyOldRules`**: foreign residents holding an old-format number such as `AA00000009` are told their number is wrong, yet old numbers stay valid until they are retired (see [validating resident certificate numbers](/en/national-id#resident-certificate) for the date). Forms that take foreign residents' numbers should pass `applyOldRules: true`. National ID numbers and new-format UI numbers still pass, so you can pass `true` everywhere.
- **Testing the resident flow with `Generate()`**: it only produces national ID numbers with 1 or 2 as the second character, so the UI-number branches never run. Prepare fixed values for resident numbers yourself, such as `A800000014` (new format) and `AA00000009` (old format).
- **Whitespace and line breaks**: whitespace pasted along with the number makes validation fail, so `Trim()` first; other input handling is covered in [what validation checks](/en/identifiers#what-is-checked).

## How does it compare with other approaches? {#comparison}

Other common ways to validate a Taiwan ID are a regular expression on its own, a hand-written checksum, a package that only handles national IDs, and the lookup page of the Ministry of the Interior's Department of Household Registration. The first three only look at the number itself; the government page can look up the issuance record of one ID card, but the card's details have to be typed in by hand, one card at a time.

- **A regular expression such as `^[A-Z][12][0-9]{8}$`**: it only checks the shape, so `Y190290173`, whose check digit is wrong, passes; and with the second character limited to 1 or 2, a new-format UI number such as `A800000014` fails.
- **Writing the checksum yourself**: the algorithm is short, but the letter table isn't alphabetical (`X`, `Y`, `W`, `Z`, `I`, `O` come last), which makes it easy to copy wrong, and new and old UI numbers need separate handling.
- **Packages that only handle national IDs**: NuGet has some. Before adopting one, check whether it accepts the new-format UI numbers issued since 2021 and whether it can accept old-format ones.
- **The Department of Household Registration's [ID card issuance lookup](https://www.ris.gov.tw/apply-idCard/app/idcard/IDCardReissue/main)** (in Chinese): an official page that looks up the issuance, reissue and replacement record of one ID card. You enter the ID number, the issue date, and either the place of issue or the type of issuance, plus a CAPTCHA; records start on 21 December 2005, and after two wrong entries in one day you can't query again that day. It suits checking a card by hand, not batch calls from code.
- **TaiwanUtilities `NationalIdentificationCardNumber`**: works offline, handles bulk validation, and accepts national ID numbers as well as new and old UI numbers. It only checks format and check digit; it can't tell who a number belongs to or whether the card is still valid.

## Related features {#related}

The other four identifiers are also on `TaiwanIdentifiers` and work the same way: the Unified Business Number has a divisible-by-5 rule from 2023, while citizen digital certificate numbers, mobile barcodes and donation codes are checked for format only. The comparison table for all five, and the rules for generating test numbers, are on the identifier overview page.

:::cards
- [Taiwan identifier validation](/en/identifiers) What each of the five identifiers is for, its property name and validation rule, and how to generate test numbers. `TaiwanIdentifiers`
- [Unified Business Number validation](/en/business-number) The divisible-by-5 rule from 2023 and how the check digit is calculated. `UnifiedBusinessNumber`
- [Mobile barcodes and donation codes](/en/einvoice) E-invoice carrier and donation code formats, and where to confirm that a code exists. `ElectronicInvoiceMobileBarCode` `ElectronicInvoiceDonateCode`
:::
