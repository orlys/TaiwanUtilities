---
title: Taiwan Public Holidays API in C# with Make-Up Workdays
description: Check Taiwan public holidays, substitute holidays and make-up workdays in C# offline, with data from 1998 and the government office calendar from 2017.
path: /en/holidays
order: 41
---
# Taiwan Public Holidays and Make-Up Workdays

`RocDateTime.Holiday` returns a `RocHoliday`: `IsHoliday` says whether the day is a day off, and `Description` gives the reason, such as 國慶日 (National Day), 補假 (substitute holiday) or 補行上班 (make-up workday).

## How do I check whether a date is a public holiday in Taiwan with C#? {#quick-start}

Install TaiwanUtilities from NuGet, create a `RocDateTime` for the day and read its `Holiday` property. In the `RocHoliday` it returns, `IsHoliday` says whether it's a day off, `Description` gives the reason and `Role` says who the day off applies to. The data is compiled into the package, so lookups need no network access or initialization, and weekends, substitute holidays and make-up workdays are already included.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Look up a public holiday
using TaiwanUtilities;

RocHoliday nationalDay = new RocDateTime(114, 10, 10).Holiday;
// nationalDay.IsHoliday: true
// nationalDay.Description: "國慶日" (National Day)

RocDateTime friday = new DateTime(2025, 10, 24);
RocHoliday bridge = friday.Holiday;
// bridge.IsHoliday: true
// bridge.Description: "補假" (substitute holiday)

RocHoliday saturday = new RocDateTime(114, 2, 8).Holiday;
// saturday.IsHoliday: false
// saturday.Description: "補行上班" (make-up workday)
```

## Which type and method should I use? {#api-overview}

Lookups only need `RocDateTime.Holiday`, which returns an immutable `RocHoliday`. Managing the data is the job of the static class `RocHolidayDataSet`: checking which years the embedded data covers, adding or removing individual days, and updating the data at run time. Year parameters on `RocHolidayDataSet` are always Gregorian years, and every public method can be called from several threads at once.

| Task | Call | Returns |
|---|---|---|
| Look up holiday information for a day | [`RocDateTime.Holiday`](/api/roc-date-time#holiday) (Chinese) | `RocHoliday` |
| Whether the day is a day off | [`RocHoliday.IsHoliday`](/api/roc-holiday#is-holiday) (Chinese) | `bool` |
| Reason for the day off or workday | [`RocHoliday.Description`](/api/roc-holiday#description) (Chinese) | `string` |
| Who the day off applies to | [`RocHoliday.Role`](/api/roc-holiday#role) (Chinese) | `RocHolidayRole` |
| First and last year covered by the embedded data (Gregorian) | [`RocHolidayDataSet.EmbeddedMinYear`](/api/roc-holiday-data-set#embedded-min-year) (Chinese), [`RocHolidayDataSet.EmbeddedMaxYear`](/api/roc-holiday-data-set#embedded-max-year) (Chinese) | `int` |
| Whether a year has data | [`RocHolidayDataSet.ContainsYear(int)`](/api/roc-holiday-data-set#contains-year-int) (Chinese) | `bool` |
| Add or overwrite a day | [`RocHolidayDataSet.Add(RocDateTime, RocHoliday)`](/api/roc-holiday-data-set#add-roc-date-time-roc-holiday) (Chinese) | `void` |
| Mark a day as not a day off | [`RocHolidayDataSet.Remove(RocDateTime)`](/api/roc-holiday-data-set#remove-roc-date-time) (Chinese) | `bool` |
| Update the data from the internet | [`RocHolidayDataSet.UpdateAsync(CancellationToken)`](/api/roc-holiday-data-set#update-async-cancellation-token) (Chinese) | `Task` |
| Update the data from a CSV file or stream | [`RocHolidayDataSet.UpdateFromAsync(string, CancellationToken)`](/api/roc-holiday-data-set#update-from-async-string-cancellation-token) (Chinese), [`RocHolidayDataSet.UpdateFromStreamAsync(Stream, CancellationToken)`](/api/roc-holiday-data-set#update-from-stream-async-stream-cancellation-token) (Chinese) | `Task` |
| Discard run-time changes | [`RocHolidayDataSet.Reload()`](/api/roc-holiday-data-set#reload) (Chinese) | `void` |

Parsing and formatting the ROC dates themselves is covered in [ROC dates](/en/roc-date).

## What do the three RocHoliday fields mean? {#holiday-fields}

`IsHoliday` says whether the day is a day off: `true` for public holidays, substitute holidays, Saturdays and Sundays, and `false` for weekdays and for Saturdays that are make-up workdays. `Description` is the reason, taken from the notes in the office calendar, with 週六, 週日 and 工作日 (Saturday, Sunday, workday) for ordinary days. `Role` says who gets the day off: `All` for everyone, values such as `Labor` or `Soldier` when only some groups do, and `None` on workdays.

| Date | `IsHoliday` | `Role` | `Description` |
|---|---|---|---|
| Friday, October 10, 2025 (ROC 114) | `true` | `All` | `國慶日` (National Day) |
| Friday, October 24, 2025 (ROC 114) | `true` | `All` | `補假` (substitute holiday) |
| Saturday, February 8, 2025 (ROC 114) | `false` | `None` | `補行上班` (make-up workday) |
| Wednesday, September 3, 2025 (ROC 114) | `true` | `Soldier` | `軍人節` (Armed Forces Day) |
| Wednesday, May 1, 2024 (ROC 113) | `true` | `Labor` | `勞動節` (Labor Day) |
| Thursday, May 1, 2025 (ROC 114) | `true` | `All` | `勞動節` (Labor Day) |
| Saturday, October 11, 2025 (ROC 114) | `true` | `All` | `週六` (Saturday) |
| Wednesday, October 15, 2025 (ROC 114) | `false` | `None` | `工作日` (workday) |

`RocHolidayRole` is a flags enum: `Labor` means workers, `Soldier` military personnel and `Teacher` teachers, `All` is the combination of the three, and `None` means no day off. Up to ROC year 113, Labor Day was a day off only for workers; from year 114 it is a day off for everyone, and `Role` in the data changes accordingly.

## Which years are covered, and in what order is the data looked up? {#coverage}

The embedded data runs from ROC year 87 (1998) to the year in `RocHolidayDataSet.EmbeddedMaxYear`. Dates outside that range return `RocHoliday.None`, weekends included, unless you've added data by hand or updated it at run time. A lookup checks three layers in order — manual additions and removals, run-time updates, then the embedded data — and stops at the first layer that has the day.

```csharp Years covered by the data
int firstYear = RocHolidayDataSet.EmbeddedMinYear;    // 1998 (ROC year 87)
bool covered = RocHolidayDataSet.ContainsYear(1997);  // false

RocHoliday old = new RocDateTime(86, 10, 10).Holiday; // National Day in ROC year 86
// old.IsHoliday: false (no data)
// old.Description: null
```

`RocHoliday.None` has `IsHoliday` set to `false`, `Role` set to `None` and `Description` set to `null`. Which year the embedded data reaches and how often it is updated are covered in the FAQ entry on [whether the embedded data goes out of date](/en/faq#data-freshness).

## How do I add holidays by hand or update the data? {#update}

`RocHolidayDataSet.Add` overwrites a day and `Remove` marks a day as not a day off; `UpdateAsync` fetches the latest data from the internet, and `UpdateFromAsync` and `UpdateFromStreamAsync` read a CSV you supply. These changes live only in memory, are shared by the whole process and disappear on restart; `Reload` discards all of them and returns to the embedded data.

```csharp Manual changes and updates
// Add a company holiday (公司創立紀念日, "company founding day"), overwriting that day's existing data
RocHolidayDataSet.Add(
    new RocDateTime(114, 12, 24),
    new RocHoliday(true, RocHolidayRole.All, "公司創立紀念日"));

// Mark a day as not a day off
RocHolidayDataSet.Remove(new RocDateTime(114, 12, 24));

// Update from the internet: fetch the holiday file from this project's GitHub Release first, then fill in from the government open data platform if this year or next year is still missing;
// throws HttpRequestException when it can't connect; a failed source leaves the data untouched, and years downloaded from the other source are still updated
await RocHolidayDataSet.UpdateAsync();

// Update from your own CSV file or stream
await RocHolidayDataSet.UpdateFromAsync("holidays.csv");
await RocHolidayDataSet.UpdateFromStreamAsync(stream);

// Discard all run-time changes and return to the embedded data
RocHolidayDataSet.Reload();
```

Each of the three update methods replaces whole years of previously updated data with the years it reads, while changes made with `Add` and `Remove` stay in effect. The CSV starts with a header line; each following line holds the date (`yyyyMMdd`), whether it is a day off (`true` or `false`), who it applies to (`all`, `labor`, `soldier`, `teacher` or `none`) and a description, separated by commas — the same layout as the files in this project's `data/holidays/`. `UpdateAsync` is the only method in the package that goes online; see the FAQ entry on [whether it reads files or goes online at run time](/en/faq#offline).

## What isn't in the office calendar? {#limits}

The office calendar is the full-year calendar that the Directorate-General of Personnel Administration, Executive Yuan, announces in advance for government agencies. Closures of offices and schools for typhoons and other natural disasters are decided and announced as needed by each city mayor or county magistrate, so they aren't in the data, and those days still return their usual result. Private companies and schools don't necessarily have the same workdays as government agencies either.

- Who decides closures is set out in Article 9 of the regulations on suspending work and classes for natural disasters (天然災害停止上班及上課作業辦法), in the [Laws & Regulations Database](https://law.moj.gov.tw/LawClass/LawAll.aspx?pcode=S0110022) (Chinese).
- Days off for only some groups are told apart by `Role`; see [the three RocHoliday fields](#holiday-fields).

## Common pitfalls {#pitfalls}

Problems with holiday data usually come from looking only at `IsHoliday`, querying years with no data, or assuming that a run-time update always succeeds and is kept. Year parameters on `RocHolidayDataSet` are Gregorian, `UpdateAsync` throws `HttpRequestException` when the network is unreachable, and holidays added by hand affect the whole process.

- **Looking only at `IsHoliday`, not `Role`**: Armed Forces Day on September 3, 2025 (ROC 114), has `IsHoliday` set to `true`, but `Role` is `Soldier`, and ordinary office workers work as usual. When counting workdays for workers, check `holiday.IsHoliday && holiday.Role.HasFlag(RocHolidayRole.Labor)` instead.
- **Querying years with no data**: unless you've added or updated data, every day before ROC year 87 and after the last embedded year returns `RocHoliday.None`, so even weekends have `IsHoliday` set to `false`. Check with `RocHolidayDataSet.ContainsYear` that the year has data before querying it.
- **Passing an ROC year as the year parameter**: `RocHolidayDataSet.ContainsYear(114)` returns `false` because the parameter is a Gregorian year; pass `2025`. `EmbeddedMinYear` and `EmbeddedMaxYear` are Gregorian years too.
- **Calling `UpdateAsync` without catching its exception**: when the network is unreachable, the request times out, the server returns an error or the response is in a format it doesn't recognize, `UpdateAsync` throws `HttpRequestException`; called at startup without `try`/`catch`, it makes the app fail to start offline. A failed source leaves the data untouched, years downloaded from the other source are still updated, and the embedded data still works, so catch the exception and log it; then check with `ContainsYear` whether the years you need have data.
- **Putting one customer's or tenant's holidays into `Add`**: `Add` and `Remove` change data shared by the whole process, so every user in that process sees the change. Store per-customer holidays in your own table and check it before reading `Holiday`.
- **Using `IsHoliday` to detect typhoon days off**: closures aren't in the office calendar; see [what isn't in the office calendar](#limits). For typhoon days, consume each city or county government's closure announcements separately.

## How does it compare with other approaches? {#comparison}

Other common ways to work out workdays are checking only for Saturday and Sunday, maintaining your own holiday table, reading the office calendar from the government open data platform directly, and third-party holiday APIs. They differ in whether substitute holidays and make-up workdays are counted, whether lookups need the network, and who updates the data once a new year's calendar is announced.

- **Checking only for Saturday and Sunday**: the shortest code, but it gets the substitute holiday on Friday, October 24, 2025, and the make-up workday on Saturday, February 8, 2025, wrong, and misses public holidays entirely.
- **Maintaining your own holiday table**: kept in code or a config file, under your own control. Someone has to update it every year after the calendar is announced, and if that's missed the results are wrong.
- **Reading the office calendar from the government open data platform directly**: first-hand data, but the platform only has files from ROC year 106 (2017) onward. It needs the network, each year is a separate CSV file, mid-year revisions are published as new files, and you have to parse the fields yourself. The data follows government agencies: the ROC year 113 file, for example, marks Labor Day and Armed Forces Day as workdays with empty notes.
- **Third-party holiday APIs**: no data to maintain, but lookups need the network, and you have to judge how long the service will last and where its data comes from.
- **TaiwanUtilities `RocHoliday`**: offline lookups with data from ROC year 87 (1998) — years 87 to 105 more than the open data platform — with substitute holidays, make-up workdays and who each day applies to already worked in, and [synced daily by CI](/en/faq#data-freshness). Newly announced years need a package upgrade or a call to `UpdateAsync`, and typhoon days off aren't included.

## Where does the data come from? {#data-source}

Holiday data from ROC year 106 (2017) onward is the government office calendar (中華民國政府行政機關辦公日曆表) that the Directorate-General of Personnel Administration publishes on the government open data platform, used under the Open Government Data License, version 1.0 (OGDL-Taiwan-1.0), which allows commercial use with attribution. ROC years 87 to 105 (1998 to 2016) are historical office calendar data compiled by this project; both are converted to code and compiled into the package.

- Dataset: [the office calendar dataset on data.gov.tw](https://data.gov.tw/dataset/14718) (Chinese).
- Suggested attribution wording: [docs/LICENSING.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/LICENSING.md) (Chinese) on GitHub.
- License terms: see the FAQ entry on [commercial use](/en/faq#commercial-use).
- Update frequency: see the FAQ entry on [whether the embedded data goes out of date](/en/faq#data-freshness).

## Related features {#related}

Holiday lookups are built on `RocDateTime`, whose parsing, formatting and time zone handling are on the ROC dates page. How often the data is updated, when anything goes online at run time and whether the data can be used commercially are covered in the FAQ. To write numbers or amounts in Chinese characters, see the Chinese numerals page.

:::cards
- [ROC dates](/en/roc-date) Parse and format ROC dates and convert them to and from DateTime, including dates before 1912. `RocDateTime`
- [Chinese numerals and uppercase amounts](/en/chinese-numerals) Convert between Chinese numerals, uppercase money amounts and decimal; the check style ends at whole yuan (元整). `ChineseNumeric` `ChineseCurrency`
- [FAQ](/en/faq#data-freshness) How often the data is updated, whether anything goes online at run time, and commercial use.
:::
