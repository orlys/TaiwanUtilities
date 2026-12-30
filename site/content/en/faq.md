---
title: TaiwanUtilities FAQ: .NET Versions, Offline Use, Licensing
description: TaiwanUtilities FAQ: .NET versions, offline use, commercial use, data sources and updates, the single NuGet version, unfound addresses, upgrading from 2.x.
path: /en/faq
order: 90
nav: FAQ
---
# Frequently Asked Questions

Questions about TaiwanUtilities' .NET version support, offline use, licensing, data sources and updates, and upgrading from 2.x.

## Which .NET versions are supported? {#dotnet-versions}

TaiwanUtilities supports every .NET LTS release that Microsoft still supports, plus .NET Standard 2.0 and .NET Framework 4.7.2. Once a month the package is checked against Microsoft's support list: new LTS releases are added and releases that have reached end of support are removed automatically, without waiting for anyone to update it by hand.

The current target frameworks are listed on the [NuGet page](https://www.nuget.org/packages/TaiwanUtilities) (Chinese). The LTS assemblies have no third-party run-time dependencies; .NET Standard 2.0 and .NET Framework 4.7.2 bring in compatibility packages such as System.Text.Json, Microsoft.Bcl.TimeProvider, System.Collections.Immutable and Microsoft.Bcl.HashCode, and .NET Framework 4.7.2 also brings in Lib.Harmony and System.Net.Http.

Other versions get the closest assembly NuGet can find: non-LTS releases newer than the current LTS (such as .NET 11) use the latest LTS assembly, and releases past end of support (such as .NET 8, .NET 9 and .NET 6) use the .NET Standard 2.0 assembly.

- Generic parsing interfaces such as `IParsable<T>` exist only in the LTS assemblies; projects that get the .NET Standard 2.0 assembly (including .NET 8 and .NET 9, which are past end of support) should call `Parse` and `TryParse` directly.
- On .NET Framework 4.7.2 the package patches `JavaScriptSerializer`: it depends on Lib.Harmony and, when the assembly loads, patches `System.Web.Script.Serialization.JavaScriptSerializer` for the whole process so that it serializes `ChineseNumeric`, `RocDateTime` and `PostalAddress` as strings. Other types serialize as before, and no other framework gets this patch.

## Does it read files or go online at run time? {#offline}

No. Zip codes, English address names, public holidays and the profanity word list are compiled into the assembly, so lookups, validation, parsing and formatting never read files or touch the network and need no initialization; they work in offline environments too. The only exception is when you call one of `RocHolidayDataSet`'s update methods yourself and choose to load new holiday data.

- `RocHolidayDataSet.UpdateAsync()` goes online: it first downloads the holiday file from this project's GitHub Release, and if this year or next year is still missing, fetches it from the government open data platform. It throws `HttpRequestException` when it can't connect or a source returns an error; a failed source leaves the data untouched, and years downloaded from the other source are still updated.
- `RocHolidayDataSet.UpdateFromAsync(path)` reads the CSV file you name, and `UpdateFromStreamAsync(stream)` reads the stream you pass in.

Updated data lives only in memory and is shared by the whole process; `RocHolidayDataSet.Reload()` discards run-time changes and goes back to the data embedded in the package.

## Can I use it commercially? {#commercial-use}

Yes, but the code and the data are licensed separately. The code is under the MIT License, so you can use it commercially and modify it as long as you keep the copyright and license notice, with no obligation to publish your source; the office calendar from ROC year 106 (2017) onward is under the Open Government Data License, version 1.0 (OGDL-Taiwan-1.0), which allows commercial use with attribution; and the zip code data is used under Chunghwa Post's open license statement for 3+3 zip codes, which is free of charge and non-exclusive but comes with conditions.

The conditions in the zip code statement are that you must not violate Chunghwa Post's related software terms of use or the laws of any country, and must not infringe the lawful rights of Chunghwa Post or third parties. This project doesn't interpret anything the statement leaves unsaid; read the full statement yourself before commercial use.

- Full text of OGDL-Taiwan-1.0: [Open Government Data License](https://data.gov.tw/license) (Chinese)
- Full details and suggested attribution wording: [docs/LICENSING.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/LICENSING.md) (Chinese) on GitHub

## Where does the data come from? {#data-sources}

Zip code and address data come from the installer of the 3+3 zip code application (3+3郵遞區號應用系統) in the download area of Chunghwa Post's website. Public holidays from ROC year 106 (2017) onward come from the office calendar that the Directorate-General of Personnel Administration, Executive Yuan, publishes on the government open data platform; ROC years 87 to 105 (1998 to 2016) are historical data compiled by this project. Both are converted to code and compiled into the package, so nothing needs downloading at run time.

- Zip codes: only four tables in the installer are read — delivery rules, village names with their English names, village aliases, and road-name typo corrections — and the other tables are not. The source is [Chunghwa Post's download area](https://www.post.gov.tw/post/internet/Download/all_list.jsp?ID=2201) (Chinese).
- Chunghwa Post no longer provides 3+3 zip code data on the government open data platform, so this project doesn't use the zip code datasets there.
- Office calendar: [the office calendar dataset on the government open data platform](https://data.gov.tw/dataset/14718) (Chinese).

How often the embedded data is updated is covered in [does the embedded data go out of date](/en/faq#data-freshness).

## Why is there only one version on NuGet? {#single-version}

Because after each release, CI unlists the older versions, so nuget.org lists only the latest one. Unlisted versions don't appear in search results or the version list, but projects that already pin an old version number still restore normally. Old versions get no more fixes; if you hit a problem, upgrade to the latest version first.

The last part of the version number is the release date in Taipei plus a two-digit sequence number, for example `3.0.2026123000`. Any change to the code, the embedded data or the README publishes a release automatically, so there can be several versions on the same day. This site describes the latest version.

## Does the embedded data go out of date? {#data-freshness}

As long as the data sources keep the same URLs and formats, the data keeps updating even with nobody maintaining it. GitHub Actions syncs the office calendar from the Directorate-General of Personnel Administration every day and checks Chunghwa Post's zip code data on the 2nd of every month; a new release is generated and published only when the content changes, so upgrading to the latest version gets you the latest data.

- Office calendar: synced daily, with a new release published automatically when it changes.
- Zip codes: checked on the 2nd of every month, with a new release published automatically only when the data changes; a change to the generation date alone doesn't publish one.
- Releases use NuGet Trusted Publishing, so there's no API key to expire.
- GitHub disables scheduled workflows in public repositories after 60 days without activity; the daily sync job re-enables both schedules.

When a source changes its format, the sync fails and the package stays on the last data that synced successfully. You can check the embedded data from code:

```csharp Check the embedded data version
string zipVersion = ZipCode.DataVersion.Version;  // Date the zip code data was generated, format yyyy-MM-dd
int lastYear = RocHolidayDataSet.EmbeddedMaxYear; // Last year (Gregorian) covered by the embedded holiday data
```

If you don't want to wait for a new release, you can update the holiday data at run time with `RocHolidayDataSet.UpdateAsync()`; this method goes online, see [does it read files or go online at run time](/en/faq#offline).

## What if an address can't be found? {#address-not-found}

When `ZipCode.Find` finds nothing it returns `ZipCodeNotFoundResult` instead of throwing. To find out why, use `ZipCode.ValidateAddress`, whose `FailureReason` says whether the district or the road can't be found or the house number is outside the delivery ranges; to let users choose, use `ZipCode.GetSuggestions` to list candidate addresses and their zip codes.

```csharp Find the cause and candidate addresses
using TaiwanUtilities;

ZipCodeResult result = ZipCode.Find("臺北市信義區市府");
bool notFound = result is ZipCodeNotFoundResult; // true

PostalValidationResult check = ZipCode.ValidateAddress("臺北市信義區市府");
// check.FailureReason: PostalValidationFailureReason.RoadNotFound

IReadOnlyList<PostalAddressSuggestion> suggestions = ZipCode.GetSuggestions("臺北市信義區市府", maxResults: 5);
// suggestions[0].AddressText: "臺北市信義區市府路"
// suggestions[0].ZipCode: "110204"
```

台 versus 臺, full-width digits and punctuation don't affect lookups. Old county and city names (such as 臺北縣板橋市) and road-name typos recorded in the post office data are also replaced with current names before the lookup; details are in [Taiwan address parsing](/en/address).

## What do I need to change when upgrading from 2.x? {#upgrade-from-2x}

3.0 reorganized the public API: the five identifiers now come from `TaiwanIdentifiers`, `ZipCode.Find` returns separate types for found and not found, and some types and methods were renamed. The old names no longer exist, so the compiler reports them; behavior changes don't cause errors, so read the migration guide. The table lists the ones you're most likely to meet.

| 2.x | 3.0 |
|---|---|
| `NationalIdentificationCardNumber.Validate(...)` and the other four identifier static classes | `TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(...)` |
| `BusinessAdministrationNumber.Validate(...)` | `TaiwanIdentifiers.UnifiedBusinessNumber.Validate(...)` |
| `result.IsValid`, `result.ZipCode5` | `ZipCode.Find(text) is ZipCodeFoundResult found`, then read `found.ZipCode` (always 6 digits) |
| `ZipCode.ToEnglishAddress(text)` | `PostalAddress.TryParse(text, out var a) ? a.ToEnglish() : null` |
| `ChineseProfanity.Censor(text)` | `ChineseProfanity.Contains(text)` |
| `date.IsHoliday` | `date.Holiday.IsHoliday` |
| `HolidayRole` | `RocHolidayRole` |

For the full list of renames, behavior changes and type changes, see the migration guide on GitHub, [docs/MIGRATION_3_0.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/MIGRATION_3_0.md) (Chinese).
