---
title: Taiwan Address to English in C#: Chunghwa Post Format
description: Romanize Taiwan addresses in C# in Chunghwa Post's English format with official road names, e.g. 5F., No. 1, Sec. 1, Zhongxiao E. Rd. Offline; null if unknown.
path: /en/address-english
order: 21
---
# Taiwan Addresses in English

`PostalAddress.ToEnglish()` converts a Taiwan address written in Chinese into an English address in Chunghwa Post format, using Chunghwa Post's official translations for roads, villages, districts and cities, so you can produce English addresses for international mail or shipping labels in bulk, offline.

## How do I translate a Chinese address into English in C#? {#quick-start}

First parse the Chinese address with `PostalAddress.Parse` or `TryParse`, then call `ToEnglish()`. The result runs from the smallest unit to the largest: room, floor, number, sub-alley, alley, lane, section and road, district, city, with road names in Chunghwa Post's official translation. When there's no official translation it returns `null`; it doesn't throw, and it never romanizes names on its own.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Convert to an English address
using TaiwanUtilities;

PostalAddress address = PostalAddress.Parse("臺北市中正區忠孝東路一段1號5樓");
string? english = address.ToEnglish();
// "5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City"
```

## Which method should I use? {#api-overview}

There's just one method: call `ToEnglish()` on a parsed `PostalAddress`, which returns `string?`. When the input may not be an address, parse it with `TryParse` first; to add the zip code after the English address, call `ZipCode.Find` separately, passing the same Chinese address string.

| Task | Call | Returns |
|---|---|---|
| Parse a Chinese address, throwing if it isn't one | [`PostalAddress.Parse(string)`](/api/postal-address#parse-string) (Chinese) | `PostalAddress` |
| Parse user input, returning false on failure | [`PostalAddress.TryParse(string?, out PostalAddress?)`](/api/postal-address#try-parse-string-postal-address) (Chinese) | `bool` |
| Convert to an English address | [`PostalAddress.ToEnglish()`](/api/postal-address#to-english) (Chinese) | `string?` |
| Get the 6-digit zip code | [`ZipCode.Find(string)`](/api/zip-code#find-string) (Chinese) | `ZipCodeResult` |

Parsing is covered in [Taiwan address parsing](/en/address) and zip codes in [Taiwan 3+3 zip code lookup](/en/zipcode). The 2.x method `ZipCode.ToEnglishAddress` was removed in 3.0; how to migrate is in [what to change when upgrading from 2.x](/en/faq#upgrade-from-2x).

## What is the English address format? {#format}

`ToEnglish()` lists the parts of the address from smallest to largest, separated by a comma and a space: room, floor, number, sub-alley, alley, lane, section and road, district, city. Room, floor and number use abbreviations such as `Rm. 502`, `5F.` and `No. 1`, with 之 sub-numbers written after a hyphen; section, road, district and city use the official translations in Chunghwa Post's data, and the package never translates or romanizes them itself.

```csharp Lanes, alleys and sub-numbers
string? english = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號5樓之3").ToEnglish();
// "5F.-3, No. 1-2, Aly. 3, Ln. 217, Sec. 3, Zhongxiao E. Rd., Da'an Dist., Taipei City"
```

| Chinese | English output | Example |
|---|---|---|
| 室 (room) | `Rm.` | `502室` → `Rm. 502` |
| 樓 (floor) and 樓之 sub-floors | `F.`, with the sub-floor after a hyphen | `5樓之3` → `5F.-3` |
| 地下 (basement) floors | `B` before the floor | `地下1樓之3` → `B1F.-3` |
| 號 (number) and 之 sub-numbers | `No.`, with the sub-number after a hyphen | `1之2號` → `No. 1-2` |
| 衖 (sub-alley) | `Sub-Alley` | `48衖` → `Sub-Alley 48` |
| 弄 (alley) | `Aly.` | `3弄` → `Aly. 3` |
| 巷 (lane) | `Ln.` | `217巷` → `Ln. 217` |
| Section (段) and road | Official translation | `忠孝東路三段` → `Sec. 3, Zhongxiao E. Rd.` |
| District and city | Official translation | `大安區` → `Da'an Dist.` |
| Village (村, 里) | Official translation, output only when there's no road | `木柵里` → `Muzha Vil.` |
| 鄰 (neighborhood) | `Neighborhood`, output with the village and omitted when there's a road | `10鄰` → `Neighborhood 10` |
| Place name (no road) | Official translation when the post office data has one | `再興` → `Zaixing` |
| Temporary house number (臨) | The number only, with no mark for 臨 | `臨1號` → `No. 1` |

The English for room, sub-alley and neighborhood follows Chunghwa Post's [guide to writing addresses in English](https://www.post.gov.tw/post/internet/Postal/sz_a_e_ta1.jsp) (Chinese); that guide has no form for basement floors, so the package writes them as `B1F.`.

```csharp Rooms, sub-alleys and basement floors
string? room = PostalAddress.Parse("臺北市信義區市府路1號5樓502室").ToEnglish();
// "Rm. 502, 5F., No. 1, Shifu Rd., Xinyi Dist., Taipei City"

string? subAlley = PostalAddress.Parse("桃園市中壢區龍岡路三段243巷53弄48衖15號").ToEnglish();
// "No. 15, Sub-Alley 48, Aly. 53, Ln. 243, Sec. 3, Longgang Rd., Zhongli Dist., Taoyuan City"

string? basement = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號地下1樓之3").ToEnglish();
// "B1F.-3, No. 1-2, Aly. 3, Ln. 217, Sec. 3, Zhongxiao E. Rd., Da'an Dist., Taipei City"
```

`ToEnglish()` looks up official translations using the [normalized](/en/address#normalization) fields, so for old county names and road-name typos recorded in the post office data, the output is the English for the current name and the correct road.

```csharp Old county names and misspelled roads
string? legacy = PostalAddress.Parse("台北縣板橋市文化路一段1號").ToEnglish();
// "No. 1, Sec. 1, Wenhua Rd., Banqiao Dist., New Taipei City"

string? typo = PostalAddress.Parse("臺北市信義區嘉與街1號").ToEnglish();
// "No. 1, Jiaxing St., Xinyi Dist., Taipei City"
```

## How are addresses without a road translated? {#village}

When an address has no road, `ToEnglish()` first looks for a place name recorded in the post office data, such as `再興` in Alian District, Kaohsiung City, which becomes `Zaixing`. Only when there's none does it put the official village translation where the road would go, such as `Muzha Vil.` for `木柵里`, with the neighborhood placed before the village; the village must exactly match that district's data. When the address has a road, only the road is used, and neither the village nor the neighborhood is output.

```csharp Addresses without a road
string? village = PostalAddress.Parse("臺北市文山區木柵里10鄰5號").ToEnglish();
// "No. 5, Neighborhood 10, Muzha Vil., Wenshan Dist., Taipei City"

string? place = PostalAddress.Parse("高雄市阿蓮區再興23號").ToEnglish();
// "No. 23, Zaixing, Alian Dist., Kaohsiung City"
```

## When does it return null? {#null}

`ToEnglish()` returns `null` when it can't find an official translation, in three cases: the city or district is missing; the address has a road, but that district's data has no such road or the road has no official translation; or the address has no road, the place name isn't in the post office data, and the village doesn't match either. When an address has a road that can't be found, it doesn't fall back to the village translation.

```csharp Cases that return null
// No district
string? noDistrict = PostalAddress.Parse("臺北市忠孝東路一段1號").ToEnglish(); // null

// Road not found
string? unknownRoad = PostalAddress.Parse("臺北市信義區不存在路1號").ToEnglish(); // null

// There's a road but it can't be found, so it doesn't fall back to 木柵里's translation
string? roadFirst = PostalAddress.Parse("臺北市文山區木柵里不存在路5號").ToEnglish(); // null

// No road, no recorded place name, and the village doesn't match
string? unknownVillage = PostalAddress.Parse("臺北市文山區火星里5號").ToEnglish(); // null
```

When the string isn't an address at all, `Parse` throws `FormatException` before `ToEnglish()` is ever reached; for user input, use `TryParse`.

## How do I add the zip code? {#zip-code}

The result of `ToEnglish()` stops at the city, with no zip code or country name. Chunghwa Post's [guide to addressing international mail on horizontal envelopes](https://www.post.gov.tw/post/internet/Postal/index.jsp?ID=21003) (Chinese) puts the zip code after the city and the country name on a line of its own; look up the 6-digit zip code with `ZipCode.Find` and append it to the English address.

```csharp Add the zip code to the English address
string text = "臺北市中正區忠孝東路一段1號5樓";

if (PostalAddress.TryParse(text, out PostalAddress? address)
    && address.ToEnglish() is string english
    && ZipCode.Find(text) is ZipCodeFoundResult found)
{
    Console.WriteLine($"{english} {found.ZipCode}");
    // 5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City 100231
}
```

## Common pitfalls {#pitfalls}

The most common problems with English addresses are using a result that may be `null` and assuming every Chinese field gets translated. `ToEnglish()` doesn't mark temporary house numbers, omits the neighborhood when there's a road, includes no zip code, and doesn't check that the house number exists. Check for `null` before using the result, and fill in anything missing from Chunghwa Post's address translation page.

- **Using the result without checking for `null`**: `ToEnglish()` returns `null` when there's no official translation, so string concatenation silently drops the whole address, and calling a method on it throws `NullReferenceException`. Check for `null` first, then ask the user to confirm the district and road, or look the address up on Chunghwa Post's translation page.
- **Temporary house numbers, or a neighborhood alongside a road**: these parts don't appear in the result. For example, `市府路臨1號` only outputs `No. 1`, with no sign that it's a temporary number, and `留侯里3鄰文化路一段1號5樓之3` outputs `5F.-3, No. 1, Sec. 1, Wenhua Rd., Banqiao Dist., New Taipei City`, with the village and neighborhood both omitted. When you need to mark a temporary number, look up the full form on Chunghwa Post's Chinese address translation page.
- **Expecting a zip code or country name in the result**: the result stops at the city. Add the zip code with `ZipCode.Find` (see [how do I add the zip code](/en/address-english#zip-code)), and for international mail write the country name on a line of its own.
- **Assuming `ToEnglish()` validates the address**: it only looks up the road's translation and doesn't check that the house number is in a delivery range. For example, the number in `臺北市信義區富陽街200號` actually belongs to Da'an District, yet it still outputs `No. 200, Fuyang St., Xinyi Dist., Taipei City`. To confirm an address exists, use `ZipCode.ValidateAddress` first.

## How does it compare with other approaches? {#comparison}

Common ways to translate a Taiwan address into English are Chunghwa Post's Chinese address translation page, Chunghwa Post's translation web service, general translation tools, and a Chinese-English table you maintain yourself. They differ in whether the result follows Chunghwa Post's official translations, whether you can batch-process from code, and whether you need a network connection and an application.

- **Chunghwa Post's [Chinese address translation page](https://www.post.gov.tw/post/internet/Postal/index.jsp?ID=207)** (Chinese): official results, with fields for lane, alley, number, floor and room, and translations for neighborhoods and sub-alleys too. You choose field by field and type a CAPTCHA, one address at a time, which suits manual lookups; Chunghwa Post notes that the lookup focuses on getting mail delivered.
- **Chunghwa Post's Chinese address translation web service (中文地址英譯 Web Service)**: code can call the official service. You mail a written application and register one fixed IP address; each request translates one address, and the service pauses during irregular maintenance. The application form states that the results are a reference for writing English addresses on mail and shouldn't be used as the basis for writing addresses for other purposes. The form is in [Chunghwa Post's download area](https://www.post.gov.tw/post/internet/Download/all_list.jsp?ID=2201) (Chinese).
- **General translation tools (online translators, generative AI)**: they take any text, with no application. But they don't follow Chunghwa Post's road name translations: road names may be translated literally or romanized in another system, the order and abbreviations may not follow the post office's style, and the same address can come out differently each time.
- **Maintaining your own Chinese-English table**: Chunghwa Post's download area also has Chinese-English parallel texts for roads, streets and villages, so you can build your own lookup. The formats for sections, lanes, alleys and house numbers, and every data update, are then yours to handle.
- **TaiwanUtilities `ToEnglish()`**: offline and batch-capable, with official translations for roads, villages, districts and cities, and `null` instead of its own romanization when there's no translation. Rooms, sub-alleys and basement floors are all output, and the neighborhood only on village addresses without a road; temporary numbers aren't marked, and the result has no zip code or country name.

## Where does the data come from? {#data-source}

The English names of roads, villages, districts and cities come, like the zip codes, from the installer of the 3+3 zip code application (3+3郵遞區號應用系統) in the download area of Chunghwa Post's website, used under Chunghwa Post Co., Ltd.'s open license statement for 3+3 zip codes, and the package is updated whenever the data changes. The English for room, floor, number, sub-alley, alley and lane is assembled by the package in a fixed format, using the terms in Chunghwa Post's guide to writing addresses in English.

- Download location, license and version of the data: see [where the zip code data comes from](/en/zipcode#data-source).
- License terms: see the FAQ entry on [commercial use](/en/faq#commercial-use).

## Related features {#related}

English addresses build on address parsing, and zip codes have their own lookup: `PostalAddress.Parse` splits a Chinese address into city, road, lane, number and floor, and `ZipCode.Find` looks up the 6-digit 3+3 zip code. Questions such as what to do when an address can't be found, how often the data is updated and commercial use are collected on the FAQ page.

:::cards
- [Taiwan address parsing](/en/address) Split an address into city, road, lane, number and floor, and check that the city, district and road exist. `PostalAddress`
- [Taiwan 3+3 zip code lookup](/en/zipcode) Look up 6-digit 3+3 zip codes from an address, with candidates for half-typed addresses. `ZipCode`
- [FAQ](/en/faq#address-not-found) What to do when an address can't be found, how often the data is updated, and commercial use.
:::
