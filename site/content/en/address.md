---
title: Taiwan Address Parser in C#: City, Road, Lane and Number
description: Parse Taiwan address strings in C# into city, district, village, road, section, lane, alley, number and floor, normalizing 台/臺, full-width digits and old names.
path: /en/address
order: 20
nav: Addresses
---
# Taiwan Address Parsing

`PostalAddress.Parse` uses Chunghwa Post's data to split a Taiwan address string into fields such as city, district, road, section, lane, alley, number and floor, and unifies variant spellings such as 台 and 臺, full-width digits and old county names.

## How do I parse a Taiwan address in C#? {#quick-start}

After installing TaiwanUtilities, pass the address string to `PostalAddress.Parse` and read its parts from properties such as `City`, `District`, `Road`, `Number` and `Floor`, with no network connection. When the string contains no address units at all, `Parse` throws `FormatException`; for user input use `TryParse`, which just returns false on failure.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Parse an address
using TaiwanUtilities;

PostalAddress address = PostalAddress.Parse("台北市信義區市府路1號5樓之3");
// address.City: "臺北市"
// address.District: "信義區"
// address.Road: "市府路"
// address.Number: 1
// address.Floor: "5樓"
// address.SubFloor: 3
// address.NormalizedAddress: "臺北市信義區市府路1號5樓之3"
```

```csharp Input that may not be an address
string input = "Hello World";

bool ok = PostalAddress.TryParse(input, out PostalAddress? parsed); // false, parsed is null
PostalAddress failed = PostalAddress.Parse(input);                  // throws FormatException
```

A string needs at least one address unit (city or county, township or district, road or street, lane or alley, number, floor and so on) to count as an address.

## Which type and method should I use? {#api-overview}

The main type is `PostalAddress`: `Parse` and `TryParse` parse, the properties hold each field, `ValidateComponents` checks city, district, road and house number level by level, and `ToEnglish` writes an English address. To generate test data use `PostalAddressGenerator`; to look up zip codes, get the reason validation failed, or build autocomplete, use the static methods on [`ZipCode`](/en/zipcode).

| Task | Call | Returns |
|---|---|---|
| Parse an address, throwing if it isn't one | [`PostalAddress.Parse(string)`](/api/postal-address#parse-string) (Chinese) | `PostalAddress` |
| Parse user input, returning false on failure | [`PostalAddress.TryParse(string?, out PostalAddress?)`](/api/postal-address#try-parse-string-postal-address) (Chinese) | `bool` |
| Check city, district, road and house number level by level | [`PostalAddress.ValidateComponents()`](/api/postal-address#validate-components) (Chinese) | `PostalAddressValidation` |
| Validate an address and get the failure reason and zip code | [`ZipCode.ValidateAddress(string)`](/api/zip-code#validate-address-string) (Chinese) | `PostalValidationResult` |
| List candidate road sections for a half-typed address | [`ZipCode.GetSuggestions(string, int)`](/api/zip-code#get-suggestions-string-int) (Chinese) | `IReadOnlyList<PostalAddressSuggestion>` |
| Convert to an English address in Chunghwa Post format | [`PostalAddress.ToEnglish()`](/api/postal-address#to-english) (Chinese) | `string?` |
| Generate addresses for tests | [`PostalAddressGenerator.Generate(int)`](/api/postal-address-generator#generate-int-action-int-int) (Chinese) | `IReadOnlyList<GeneratedPostalAddress>` |

Autocomplete is covered in [autocomplete on the zip code page](/en/zipcode#suggestions), and English addresses in [Taiwan addresses in English](/en/address-english).

## What fields does PostalAddress have? {#properties}

`PostalAddress` properties map to the levels of an address: city or county, township or district, village, neighborhood, road or street, section, lane, alley, sub-alley, number, floor and room, plus `Locality` for a place name when there's no road. Lane, alley and floor keep their unit characters; the lane and alley numbers are also in `LaneNumber` and `AlleyNumber`, while floors have no number property. The original string is in `RawAddress` and the normalized address in `NormalizedAddress`.

```csharp Lanes, alleys and sub-numbers
PostalAddress address = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號地下1樓之3");
// address.Section: "三段"
// address.Lane: "217巷", address.LaneNumber: 217
// address.Alley: "3弄", address.AlleyNumber: 3
// address.Number: 1
// address.SubNumbers: [2]
// address.GetFullNumber(): "1之2號"
// address.IsBasement: true
// address.Floor: "地下1樓"
// address.SubFloor: 3
```

| Property | Type | Description |
|---|---|---|
| `City` | `string?` | City or county; county names from before the reorganization return the current name |
| `District` | `string?` | Township, city or district; old spellings return the current name |
| `Village` | `string?` | Village (村 or 里); aliases recorded in the post office data return the official name |
| `Neighborhood` | `string?` | Neighborhood (鄰), such as `3鄰` |
| `Road` | `string?` | Road or street; typos recorded in the post office data return the correct name |
| `Section` | `string?` | Section, with its unit character, such as `三段` |
| `Lane` | `string?` | Lane, with its unit character, such as `217巷`, and its sub-number when it has one, such as `439之17巷`; it can also be a named lane, such as `中一巷` |
| `LaneNumber` | `int?` | The lane number, derived from `Lane` (`439` for `439之17巷`); `null` when there's no lane or the lane has a name |
| `Alley` | `string?` | Alley, with its unit character, such as `3弄`, and its sub-number when it has one, such as `22之12弄` |
| `AlleyNumber` | `int?` | The alley number, derived from `Alley`; `null` when there's no alley or the alley has a name |
| `SubAlley` | `string?` | Sub-alley (衖), the level below an alley, such as `48衖` |
| `Number` | `int?` | House number |
| `SubNumbers` | `IReadOnlyList<int>?` | The house number's 之 sub-numbers, which can nest: `150之1之1之1號` is `[1, 1, 1]` |
| `IsTemporary` | `bool` | Temporary house number, such as `臨1號` |
| `IsBasement` | `bool` | Basement floor |
| `Floor` | `string?` | Floor, with its unit character, such as `5樓` or `地下1樓` |
| `SubFloor` | `int?` | The floor's 之 sub-number: `5樓之3` is `3` |
| `Room` | `string?` | Room, such as `502室` |
| `Locality` | `string?` | Place name when there's no road, such as an indigenous community or a military dependents' village |
| `RawAddress` | `string` | The original string before parsing |
| `NormalizedAddress` | `string` | The normalized address |

Every property except `LaneNumber` and `AlleyNumber` is writable, and you can fill in the fields yourself with `new PostalAddress { ... }`; but changing a field doesn't update `NormalizedAddress`, see [Common pitfalls](/en/address#pitfalls). Other commonly used methods are `GetFullNumber()` (the full house number, such as `1之2號`) and `ToAddressString()` (returns `NormalizedAddress` when there is one, otherwise builds the address from the fields; `ToString()` gives the same result). `System.Text.Json` writes a `PostalAddress` as a single address string and parses it again when reading it back.

## How are addresses normalized when parsing? {#normalization}

Parsing first unifies the writing: 台 becomes 臺, full-width digits become half-width, Chinese numerals in house numbers become Arabic digits, section numbers are written in Chinese, and punctuation and spaces are removed. Next, county names from before the reorganization and old township and city names are replaced with current ones, and Chunghwa Post's data is used to replace village aliases and road-name typos with official names. The original string stays in `RawAddress`.

```csharp Unify the writing
PostalAddress messy = PostalAddress.Parse("台北市，信義區，市府路１號");
// messy.NormalizedAddress: "臺北市信義區市府路1號"
// messy.RawAddress: "台北市，信義區，市府路１號"

int? number = PostalAddress.Parse("臺北市信義區市府路一號").Number;        // 1
string? section = PostalAddress.Parse("臺北市中正區忠孝東路1段1號").Section; // "一段"
string? floor = PostalAddress.Parse("臺北市大同區承德路三段83號B1F").Floor;  // "地下1樓" (basement floor 1)
```

Chinese numerals in house numbers, lanes, alleys and floors are converted as whole numbers: `一百二十二之一號` becomes `122之1號` and `廿二號` becomes `22號`. Floors written as `1F` or `B1F` after the house number become `1樓` and `地下1樓`, also when a building label comes between them (`1號B棟5F`). When a sub-number written after 號 is followed by a floor (`1號之1 2F`), it is first rewritten as `1之1號`, so the digits of the sub-number and the floor don't run together. A section written with a formal numeral (`參段`) becomes `三段`, 巿, a common mistype of 市, becomes 市, and the simplified 号, 楼 and 层 become 號, 樓 and 層. A 3- or 6-digit zip code and 臺灣 (Taiwan), 臺灣省 (Taiwan Province) or 中華民國 (Republic of China) at the start are removed when a city or county follows, so the `City` of `110 臺北市信義區市府路1號` is `臺北市`.

```csharp Old county names, typos and village aliases
PostalAddress legacy = PostalAddress.Parse("臺北縣板橋市文化路一段1號");
// legacy.City: "新北市"
// legacy.District: "板橋區"

PostalAddress typo = PostalAddress.Parse("臺中市霧峰區復與二段1號");
// typo.Road: "復興路"
// typo.Section: "二段"

PostalAddress village = PostalAddress.Parse("臺東縣臺東市豊里里上海街1號");
// village.Village: "豐里里"
```

- County names from before the reorganization (`臺北縣`, `桃園縣`, `臺中縣`, `臺南縣`, `高雄縣`, written with either 台 or 臺) and old township and city spellings (`板橋市`, `頭份鎮`) return current names; for example, the `District` of `苗栗縣頭份鎮` is `頭份市`.
- Road-name typos are only replaced using the corrections recorded in the post office data; a correctly written road name is never rewritten. Corrected road names still find their zip codes.
- Village aliases are likewise only replaced when the post office data records them; an unrecognized village keeps its original split, so `火星里` stays `火星里`.

## How do I check whether an address exists? {#validate}

`Parse` only looks at the text and doesn't check that the address exists, so even `火星市某區某路1號`, a made-up address in "Mars City", parses. There are two ways to confirm that an address exists: `ValidateComponents()` reports level by level whether the city, district and road exist and, when there's a house number, whether the number and the lane or alley are within the delivery ranges; `ZipCode.ValidateAddress` also gives the failure reason `FailureReason` and the zip code, and fails an address that has no house number.

```csharp Check whether an address exists
PostalAddress mars = PostalAddress.Parse("火星市某區某路1號");
// It parses: mars.City is "火星市"

PostalAddressValidation components = mars.ValidateComponents();
// components.IsValidCity: false
// components.IsValid: false

PostalValidationResult result = ZipCode.ValidateAddress("火星市某區某路1號");
// result.FailureReason: PostalValidationFailureReason.AddressNotFound

// No house number: ValidateComponents passes, ValidateAddress fails
bool noNumber = PostalAddress.Parse("臺北市信義區市府路").ValidateComponents().IsValid; // true
PostalValidationResult strict = ZipCode.ValidateAddress("臺北市信義區市府路");
// strict.FailureReason: PostalValidationFailureReason.NumberRuleMismatch
```

`PostalAddressValidation` reports each level separately with properties such as `IsValidCity`, `IsValidDistrict`, `IsValidRoad` and `IsValidNumber`; `IsValid` is the overall result and `Messages` holds the explanations. `PostalValidationResult` has `IsValid`, `ZipCode` (an empty string when validation fails), `NormalizedAddress`, `FailureReason` (`null` when it passes) and `Messages`. `FailureReason` is a `PostalValidationFailureReason` enum:

| Value | Meaning | Input that produces it |
|---|---|---|
| `InvalidFormat` | An empty string, or the address has no city or county | `市府路1號` |
| `AddressNotFound` | The city or county isn't in the data | `火星市某區某路1號` |
| `DistrictNotFound` | The city or county has no such district | `臺北市不存在區市府路1號` |
| `RoadNotFound` | The district has no such road, or the address has no district or road | `臺北市信義區不存在路1號` |
| `NumberOutOfRange` | The house number isn't in any delivery range on that road | `臺北市信義區富陽街200號` |
| `NumberRuleMismatch` | The address has no house number | `臺北市信義區富陽街` |

## How do I generate test addresses? {#generator}

`PostalAddressGenerator` generates random addresses from the delivery rules embedded in the package, with house numbers inside the ranges the rules allow and odd or even as the rules require, each with its zip code, without reading files or going online. A fixed seed reproduces the same sequence of addresses, which suits load tests, fake data for import pipelines, and testing your own address-handling code.

```csharp Generate test addresses
var generator = new PostalAddressGenerator(seed: 42);
IReadOnlyList<GeneratedPostalAddress> addresses = generator.Generate(100);

foreach (GeneratedPostalAddress generated in addresses)
{
    Console.WriteLine(generated); // Full address (zip code)
}

// Same seed and same package version: the same addresses in the same order
IReadOnlyList<GeneratedPostalAddress> again = new PostalAddressGenerator(seed: 42).Generate(100);

// Every address looks up its own zip code again
bool allValid = addresses.All(a => a.Validate()); // true
```

`GeneratedPostalAddress` has `FullAddress` (the full address), `ZipCode` (the 3+3 code), `Address` (the parsed `PostalAddress`), `Validate()` (looks the address up again with `ZipCode.Find` and returns true only if the zip code matches) and `GetValidation()` (the same as `Address.ValidateComponents()`). The constructor without a seed produces different addresses each time; the second parameter of `Generate` takes a progress callback, called once every 10,000 addresses. Full details are in [docs/POSTAL_ADDRESS_GENERATOR_API.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/POSTAL_ADDRESS_GENERATOR_API.md) (Chinese) on GitHub.

## Common pitfalls {#pitfalls}

The usual problems when parsing addresses are using `Parse` on untrusted input, treating "it parses" as "it exists", and using the normalized string as the user's original text. Generated addresses are only good as test data, too. Parse user input with `TryParse`, validate separately to confirm an address exists, and read `RawAddress` to show the original text.

- **Using `Parse` on user input**: it throws `FormatException` when the string has no address units and `ArgumentNullException` when you pass `null`. For user input use `TryParse`, which returns false with the `out` parameter set to `null`.
- **Treating a successful parse as proof the address exists**: `火星市某區某路1號` parses too. To confirm an address exists, use `ValidateComponents()` or `ZipCode.ValidateAddress`.
- **Using `NormalizedAddress` as the user's original text**: normalization changes characters — 台 becomes 臺, misspelled roads get their correct names, old county names become current ones — so it differs from what the user typed. To keep or show the original, use `RawAddress`.
- **Doing arithmetic with `Lane`, `Alley` or `Floor`**: these properties include unit characters (`217巷`, `地下1樓`), and lanes and alleys can have names (`中一巷`), so converting them straight to numbers fails. Use `LaneNumber` and `AlleyNumber` for lane and alley numbers, which are `null` for named ones; floors have no number property, so extract the number from `Floor` yourself when you need one, and check `IsBasement` for basement floors.
- **Changing a field and then calling `ToString()`**: after you parse `臺北市信義區市府路1號` and change `Number` to 5, `ToString()` still returns `臺北市信義區市府路1號`, saved at parse time, while `ToEnglish()` reads the current fields and returns `No. 5, Shifu Rd., Xinyi Dist., Taipei City`, so the two don't match. To change an address, build a new address string and `Parse` it again.
- **Treating generated addresses as real**: `PostalAddressGenerator` produces addresses that are valid under the delivery rules, with no guarantee that a building exists at that number. Use them only as test data; don't mail anything to them or present them as real customer data.
- **Hard-coding seeded addresses as expected values in tests**: a seed only guarantees the same results within the same package version, and every change to the zip code data publishes a new release, so the sequence can change after an upgrade. Test properties, such as `Validate()` being true, rather than comparing fixed address strings.

## How does it compare with other approaches? {#comparison}

Other common ways to parse Taiwan addresses in .NET are writing your own regular expressions or handing the job to a map service's geocoding API. Regular expressions are simple and need no package, but Taiwan addresses have many exceptions; a geocoding API can give coordinates, but needs a network connection and a key. Here is where each fits, and its limits.

- **Writing your own regular expressions**: no dependency, and enough for data in a fixed format, such as your own forms. But district names can contain 鎮 or 市: with a rule that splits wherever 鄉, 鎮, 市 or 區 appears, `高雄市前鎮區` is cut at 前鎮 and `臺南市新市區` at 新市, and old county names, misspelled roads, full-width digits and Chinese numerals all need handling too. `PostalAddress.Parse` matches against the district names in the post office data, so it splits both examples correctly.
- **A map service's geocoding API**: besides parsing, it gives coordinates. It needs a network connection and an API key and is usually billed by usage, and the fields it returns follow each service's own format, which doesn't necessarily map to Taiwan's lanes, alleys and sub-alleys (巷, 弄, 衖).
- **TaiwanUtilities `PostalAddress`**: offline, normalizes and validates against Chunghwa Post's data, and recognizes lanes, alleys, sub-alleys, 之 sub-numbers, 樓之 sub-floors and basement floors. It doesn't provide coordinates, and parsing only looks at the text, so checking that an address exists is a separate step.

## Where does the data come from? {#data-source}

The city, district, road and village names used for matching during parsing and validation, and the road-name typo and village alias corrections, all come from Chunghwa Post's 3+3 zip code data. It's the same data the zip code lookup uses, used under Chunghwa Post Co., Ltd.'s open license statement for 3+3 zip codes, and the package is updated whenever the data changes.

- Download location, license and version of the data: see [where the zip code data comes from](/en/zipcode#data-source).
- License terms: see the FAQ entry on [commercial use](/en/faq#commercial-use).

## Related features {#related}

A parsed `PostalAddress` can go straight to a zip code lookup or an English address: `ZipCode.Find` looks up the 6-digit 3+3 zip code, and `ToEnglish()` writes an English address in Chunghwa Post format using official road name translations. Questions such as what to do when an address can't be found and how often the data is updated are collected on the FAQ page.

:::cards
- [Taiwan 3+3 zip code lookup](/en/zipcode) Look up 6-digit 3+3 zip codes from an address, with candidates for half-typed addresses. `ZipCode`
- [Taiwan addresses in English](/en/address-english) Write an English address in Chunghwa Post format, with official road name translations. `PostalAddress.ToEnglish()`
- [FAQ](/en/faq#address-not-found) What to do when an address can't be found, how often the data is updated, and commercial use.
:::
