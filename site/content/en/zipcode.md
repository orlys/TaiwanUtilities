---
title: Taiwan 3+3 Zip Code Lookup in C#: Offline, No Sign-Up
description: Look up Taiwan 3+3 postal codes (zip codes) from an address in C#, offline and with no Chunghwa Post service application; also validates and suggests addresses.
path: /en/zipcode
order: 10
nav: Zip codes
---
# Taiwan 3+3 Zip Code Lookup

`ZipCode.Find` lets .NET code look up Chunghwa Post's 6-digit 3+3 zip code from an address. The data is compiled into the package, so it [never goes online at run time](/en/faq#offline), and you don't have to apply to Chunghwa Post for its web service.

## How do I look up a 3+3 zip code in C#? {#quick-start}

Install TaiwanUtilities from NuGet and pass the address string to `ZipCode.Find`. On a match it returns `ZipCodeFoundResult`, whose `ZipCode` property is the 6-digit 3+3 zip code and `ZipCode3` the first 3 digits; otherwise it returns `ZipCodeNotFoundResult`. Neither case throws or returns null, so tell them apart with pattern matching.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Look up a zip code
using TaiwanUtilities;

ZipCodeResult result = ZipCode.Find("台北市信義區市府路1號");

if (result is ZipCodeFoundResult found)
{
    Console.WriteLine(found.ZipCode);           // 110204
    Console.WriteLine(found.ZipCode3);          // 110
    Console.WriteLine(found.NormalizedAddress); // 臺北市信義區市府路1號
}
```

台 or 臺, full-width digits, commas and spaces don't change the result; `NormalizedAddress` is the address after [normalization](/en/address#normalization).

## Which type and method should I use? {#api-overview}

The entry point is the static class `ZipCode`: `Find` looks up the zip code, `ValidateAddress` explains why a lookup fails, `GetSuggestions` lists candidate road sections for a half-typed address, and `DataVersion` reports the version of the embedded data. These members sit on read-only static data, so you can call them from several threads at once.

| Task | Call | Returns |
|---|---|---|
| Look up a 3+3 zip code from an address | [`ZipCode.Find(string)`](/api/zip-code#find-string) (Chinese) | `ZipCodeResult` |
| Check an address and explain why it fails | [`ZipCode.ValidateAddress(string)`](/api/zip-code#validate-address-string) (Chinese) | `PostalValidationResult` |
| List candidate road sections for a half-typed address | [`ZipCode.GetSuggestions(string, int)`](/api/zip-code#get-suggestions-string-int) (Chinese) | `IReadOnlyList<PostalAddressSuggestion>` |
| Check the version of the embedded data | [`ZipCode.DataVersion`](/api/zip-code#data-version) (Chinese) | `PostalDatabaseVersionInfo` |
| Split an address into city, road, number and floor | [`PostalAddress.Parse(string)`](/api/postal-address#parse-string) (Chinese) | `PostalAddress` |

`ZipCodeResult` has exactly two subtypes, `ZipCodeFoundResult` and `ZipCodeNotFoundResult`, and code outside the assembly can't add a third. Both have `OriginalAddress` (the string you passed in), `NormalizedAddress` (the normalized address) and `Address` (the parsed [`PostalAddress`](/en/address)). `ZipCodeNotFoundResult` has no other properties; `ZipCodeFoundResult` adds:

| Property | Type | Description |
|---|---|---|
| `ZipCode` | `string` | The 6-digit 3+3 zip code |
| `ZipCode3` | `string` | The first 3 digits: the prefix of the post office that delivers there, usually the district's own |
| `MatchedScope` | `string` | The delivery range that matched |
| `Department` | `string?` | The bulk recipient or building name, such as `台北市政府` (Taipei City Government) for 市府路1號; `null` for ordinary addresses |
| `Office` | `string?` | The post office and delivery section that deliver to the address |

## How is a 3+3 zip code assigned? {#how-it-works}

A 3+3 zip code has 6 digits: the first 3 roughly match the district, and Chunghwa Post splits the last 3 by road section, lane and alley, odd and even house numbers and number ranges, and for a few buildings by floor. So different numbers on the same street, and even different floors of the same building, can have different zip codes. `Find` matches the address's road, lane and alley, house number and floor against Chunghwa Post's delivery rules to find the one that applies.

```csharp Odd and even numbers and floors on one street
string? ZipOf(string address)
{
    return ZipCode.Find(address) is ZipCodeFoundResult found ? found.ZipCode : null;
}

string? odd = ZipOf("臺北市信義區富陽街1號");    // "110004" (odd number)
string? even = ZipOf("臺北市信義區富陽街2號");   // "110003" (even number)
string? none = ZipOf("臺北市信義區富陽街200號"); // null (Xinyi District only goes up to No. 94; later numbers belong to Da'an District)

string? firstFloor = ZipOf("臺北市大同區承德路三段83號1樓"); // "103247" (the 1st floor of No. 83 has its own code)
string? fifthFloor = ZipOf("臺北市大同區承德路三段83號5樓"); // "103045" (other floors follow the house number)
string? noFloor = ZipOf("臺北市大同區承德路三段83號");      // "103045" (no floor written, so it follows the house number)
```

Addresses are [normalized](/en/address#normalization) before the lookup, so county names from before the reorganization and road-name typos recorded in the post office data still match: `台北縣板橋市文化路一段1號`, written with the former Taipei County name, and `新北市板橋區文化路一段1號` get the same zip code. When a road crosses two districts, each district only covers its own stretch of numbers, so `富陽街200號` is only found when written with `大安區` (Da'an District).

Delivery rules sometimes overlap, for example when a building's range and the odd numbers of a whole road section both cover the same door. `Find` then prefers a rule whose written start or end is that door: `學成路351號` takes 「單 351號以下」 (odd numbers up to 351) rather than the building's 「單 305號至 361號」 (odd numbers 305 to 361). When no rule names the door, it takes the narrowest rule. When one door has two bulk recipients with different zip codes, the lower code wins. For a few doors the official answer can't be worked out from the public delivery rules, such as a door with several bulk recipients or a road the post office splits by door number. Those doors are listed separately with the answers from Chunghwa Post's official lookup and checked first; where the official lookup has no 3+3 code, `Find` finds none either. All 250 addresses checked against the official lookup return the official answer; doors that weren't checked can still differ.

## How do I validate an address and find out why it fails? {#validate}

`ZipCode.ValidateAddress` uses the same data as `Find`, but when the lookup fails it tells you why: which level — city, district, road or house number — is wrong, with a message in Chinese you can show to users directly. Check addresses with it before a form is submitted, and you can tell users what to fix.

```csharp Validate an address
PostalValidationResult ok = ZipCode.ValidateAddress("台北市信義區市府路1號");
// ok.IsValid: true
// ok.ZipCode: "110204"

PostalValidationResult bad = ZipCode.ValidateAddress("臺北市信義區富陽街200號");
// bad.IsValid: false
// bad.FailureReason: PostalValidationFailureReason.NumberOutOfRange
// bad.Messages[0]: "門牌號碼不在任何投遞規則範圍內" (the house number isn't in any delivery rule's range)
```

The properties of `PostalValidationResult`, the six values of `FailureReason`, and an input that produces each value are listed in [the validation section of Taiwan address parsing](/en/address#validate).

## How do I build address autocomplete? {#suggestions}

`ZipCode.GetSuggestions` takes a half-typed address, matches it starting from the city name, and returns matching road sections with their zip codes, up to `maxResults` entries (10 by default). 台 and 臺 count as the same character. Blank input, input that doesn't start with a city, or input with no matching road section returns an empty list.

```csharp Address autocomplete
IReadOnlyList<PostalAddressSuggestion> suggestions =
    ZipCode.GetSuggestions("台北市中正區中", maxResults: 5);

foreach (PostalAddressSuggestion suggestion in suggestions)
{
    Console.WriteLine($"{suggestion.AddressText} {suggestion.ZipCode}");
}
// First line: 臺北市中正區中山北路一段 100009
```

Each candidate is a `PostalAddressSuggestion`: `AddressText` is the candidate road section, `ZipCode` is the zip code of the first delivery rule for that section in the data, and `Address` is the parsed `PostalAddress`. A road section often has several zip codes, so once the user picks a section and adds the house number, look up the exact zip code with `Find`.

## Common pitfalls {#pitfalls}

Most problems with `ZipCode` come from assuming a lookup always succeeds, or shipping to an incomplete address. Autocomplete candidates stop at the road section and can't replace a lookup with the house number. Before sending mail, handle the not-found case with pattern matching and make sure the address includes the district and the house number.

- **Casting the result straight to `ZipCodeFoundResult`**: `(ZipCodeFoundResult)ZipCode.Find(text)` throws `InvalidCastException` when nothing is found. Use the `is ZipCodeFoundResult found` pattern and handle the not-found branch separately.
- **An address that stops at the road name**: it's found only when the whole road has a single zip code, such as `817001` for `高雄市旗津區東沙`. When the road's zip codes vary by house number, `ZipCode.Find("臺北市信義區市府路")` returns `ZipCodeNotFoundResult`. Require a house number before shipping, or check with `ValidateAddress` first, which returns `NumberRuleMismatch` when there's no house number.
- **An address without a district**: `臺北市忠孝東路一段1號` isn't found, and `ValidateAddress` reports `RoadNotFound` without saying the district is missing. Addresses need the township or district; a form can have users pick the city and district first.
- **Mailing with a candidate's `ZipCode`**: `GetSuggestions("台北市信義區富陽")` returns the candidate `臺北市信義區富陽街` with `110004`, but the zip code for even numbers on 富陽街 is `110003`. Wait until the user adds the house number, then look it up again with `Find`.
- **Starting autocomplete from the district or road**: `GetSuggestions("信義區市府")` returns an empty list, because matching starts from the city name. Have users pick the city first, or require input to start with the city.
- **Expecting a zip code written at the start to be used**: `Find` skips a 3- or 6-digit zip code and 臺灣, 臺灣省 or 中華民國 at the start of the address and looks up the address alone. When the written code disagrees with the one found, `ValidateAddress` still passes but adds a note to `Messages`. For example, `242新北市新莊區五工路1號` finds `248016`: 新莊區's prefix is 242, but the 248 post office delivers this part of the road. The old 5-digit 3+2 codes aren't supported, so an address that starts with 5 digits isn't found.
- **Waiting for `ValidateAddress` to suggest addresses**: the current version never fills `PostalValidationResult.Suggestions`; it's always an empty list. Call `GetSuggestions` for candidates.

## How does it compare with other approaches? {#comparison}

Besides this package, you can get 3+3 zip codes from Chunghwa Post's lookup page, from Chunghwa Post's web service, or from a lookup table you build from Chunghwa Post's data yourself. They differ in whether you need a network connection and an application, how many addresses you can look up at once, and who keeps the data up to date.

- **Chunghwa Post's [zip code lookup](https://www.post.gov.tw/post/internet/Postal/index.jsp?ID=208)** (Chinese): official results with nothing to install. You pick the city, district and road field by field on the web page, which suits looking up a few addresses by hand now and then, not calls from code.
- **Chunghwa Post's 3+3 zip code web service (3+3 郵遞區號查詢 Web Service)**: code can call Chunghwa Post's online service. You mail a written application and register one fixed IP address; each request looks up one address, and the service pauses during irregular maintenance. The application form recommends the Windows conversion software, the 3+3 zip code application (3+3郵遞區號應用系統), for bulk lookups. The form is in [Chunghwa Post's download area](https://www.post.gov.tw/post/internet/Download/all_list.jsp?ID=2201) (Chinese).
- **Downloading the data and maintaining your own lookup table**: you control the data format and when it's updated. But you have to write the matching rules for odd and even numbers, number ranges, and lanes and alleys yourself, and change them whenever Chunghwa Post changes its data.
- **TaiwanUtilities `ZipCode`**: offline, no application, bulk lookups from .NET code, and an explanation when a lookup fails. The data ships with the package, so you need to [upgrade the package](/en/faq#data-freshness) to get new data; results are matched against Chunghwa Post's delivery rules (with recorded official answers for a few doors), not live responses from Chunghwa Post's online service.

## Where does the data come from? {#data-source}

The zip code data comes from the installer of the 3+3 zip code application (3+3郵遞區號應用系統) in the download area of Chunghwa Post's website, used under Chunghwa Post Co., Ltd.'s open license statement for 3+3 zip codes. CI checks it on the 2nd of every month and compiles it into a new release only when the data changes. `ZipCode.DataVersion` tells you which version is embedded; this site doesn't state a data date.

```csharp Check the data version
PostalDatabaseVersionInfo version = ZipCode.DataVersion;
string date = version.Version;   // Date the data was generated, format yyyy-MM-dd
int rules = version.RecordCount; // Number of delivery rules
```

- The installer and the full license statement are in [Chunghwa Post's download area](https://www.post.gov.tw/post/internet/Download/all_list.jsp?ID=2201) (Chinese).
- For the few doors whose official answer the delivery rules can't give, the answers come from the standard address conversion (標準郵遞地址轉換) on Chunghwa Post's [national standard postal address platform](https://nsda.post.gov.tw/Frontend/StandardAddressTransition) (Chinese), listed in [tools/postal/Postal.Builder/OfficialAnswers.tsv](https://github.com/orlys/TaiwanUtilities/blob/main/tools/postal/Postal.Builder/OfficialAnswers.tsv) on GitHub with the query date in its header.
- License terms: see the FAQ entry on [commercial use](/en/faq#commercial-use).
- Update frequency: see the FAQ entry on [whether the embedded data goes out of date](/en/faq#data-freshness).

## Related features {#related}

Address parsing and English addresses, which the zip code lookup builds on, each have their own page: `PostalAddress.Parse` splits an address into city, road, lane, number and floor, and `ToEnglish()` writes an English address in Chunghwa Post format. What to do when an address can't be found, how often the data is updated and whether you can use it commercially are collected on the FAQ page.

:::cards
- [Taiwan address parsing](/en/address) Split an address into city, road, lane, number and floor, and check that the city, district and road exist. `PostalAddress`
- [Taiwan addresses in English](/en/address-english) Write an English address in Chunghwa Post format, with official road name translations. `PostalAddress.ToEnglish()`
- [FAQ](/en/faq#address-not-found) What to do when an address can't be found, how often the data is updated, and commercial use.
:::
