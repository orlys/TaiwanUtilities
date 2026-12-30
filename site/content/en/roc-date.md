---
title: ROC Date Conversion in C#: Minguo Year to Gregorian
description: Convert between Gregorian and ROC (Minguo) dates in C#: parse strings such as 民國114年10月24日, format ROC dates, and handle dates before 1912.
path: /en/roc-date
order: 40
nav: ROC dates
---
# ROC (Minguo) Dates

`RocDateTime` is a date and time type for the Republic of China (Minguo) calendar used in Taiwan. You can assign it to and from `DateTime` directly, and it parses and formats forms such as 114年10月24日 and 民前4年6月9日.

## How do I convert a Gregorian date to an ROC year in C#? {#quick-start}

Install TaiwanUtilities from NuGet and assign a `DateTime` to a `RocDateTime`: `Year` is the ROC year, `ToString("D")` gives 114年10月24日, and assigning it back to a `DateTime` returns the Gregorian date. Dates before the ROC era work too, with a negative `Year` and text such as 民前4年 (4 years before the ROC). All the types are in the `TaiwanUtilities` namespace and need no initialization.

```shell Install
dotnet add package TaiwanUtilities
```

```csharp Convert between Gregorian and ROC dates
using TaiwanUtilities;

RocDateTime date = new DateTime(2025, 10, 24);
int year = date.Year;             // 114
string text = date.ToString("D"); // "114年10月24日"
DateTime gregorian = date;        // 2025-10-24

RocDateTime early = new DateTime(1908, 6, 9);
int earlyYear = early.Year;             // -4
string earlyText = early.ToString("D"); // "民前4年6月9日"
```

`RocDateTime` is always Taipei time (UTC+8); for how `DateTime.Kind` is handled, see [time zones](#time-zone).

## Which type and method should I use? {#api-overview}

The ROC date type is `RocDateTime`, an immutable struct that converts implicitly to and from `DateTime` and `DateTimeOffset`. Parse with `Parse` or `TryParse` (`ParseExact` for a fixed format), format with `ToString`, and find constants for the format strings in `RocDateTimeFormats`. To find out whether a day is a public holiday, read the `Holiday` property; the `RocHoliday` it returns gives the reason.

| Task | Call | Returns |
|---|---|---|
| Gregorian to ROC | `RocDateTime date = dateTime;` or [`RocDateTime.From(DateTime)`](/api/roc-date-time#from-date-time) (Chinese) | `RocDateTime` |
| Convert a `DateTime?` that may be `null` | [`RocDateTime.From(DateTime?)`](/api/roc-date-time#from-date-time-2) (Chinese) | `RocDateTime?` |
| ROC to Gregorian | `DateTime d = date;` or [`RocDateTime.ToDateTime()`](/api/roc-date-time#to-date-time) (Chinese) | `DateTime` |
| Convert to a time with a UTC offset | `DateTimeOffset o = date;` or [`RocDateTime.ToDateTimeOffset()`](/api/roc-date-time#to-date-time-offset) (Chinese) | `DateTimeOffset` |
| Create from an ROC year, month and day | [`new RocDateTime(int, int, int)`](/api/roc-date-time#roc-date-time-int-int-int) (Chinese) | `RocDateTime` |
| Parse an ROC date string | [`RocDateTime.Parse(string)`](/api/roc-date-time#parse-string) (Chinese) | `RocDateTime` |
| Parse without throwing on failure | [`RocDateTime.TryParse(string?, out RocDateTime)`](/api/roc-date-time#try-parse-string-roc-date-time) (Chinese) | `bool` |
| Parse with a fixed format | [`RocDateTime.ParseExact(string, string)`](/api/roc-date-time#parse-exact-string-string) (Chinese) | `RocDateTime` |
| Parse with a fixed format without throwing on failure | [`RocDateTime.TryParseExact(string?, string, out RocDateTime)`](/api/roc-date-time#try-parse-exact-string-string-roc-date-time) (Chinese) | `bool` |
| Format with a given format string | [`RocDateTime.ToString(string?)`](/api/roc-date-time#to-string-string) (Chinese) | `string` |
| Get today's date | [`RocDateTime.Today`](/api/roc-date-time#today) (Chinese) | `RocDateTime` |
| Look up the day's public holiday | [`RocDateTime.Holiday`](/api/roc-date-time#holiday) (Chinese) | [`RocHoliday`](/en/holidays) |

`Year` is the ROC year, negative before the era; `Month`, `Day`, `Hour`, `DayOfWeek` and the other properties match `DateTime`, and `IsBeforeEra` says whether the date falls before ROC year 1. The supported range runs from January 1, 999 years before the ROC era, to December 31 of ROC year 999, exposed as `RocDateTime.MinValue` and `RocDateTime.MaxValue`.

## How do ROC years convert, and how are dates before 1912 written? {#year-conversion}

ROC year 1 is 1912, so the ROC year is the Gregorian year minus 1911. 1911 is 1 year before the ROC (民前1年) and there is no year 0, so the number of years before the era is 1912 minus the Gregorian year. `RocDateTime.Year` writes years before the era as negative numbers — 民前4年 is `-4` — and the constructor accepts the same.

```csharp Dates before the ROC era
RocDateTime lastYear = new DateTime(1911, 12, 31);
int year = lastYear.Year;                    // -1 (1 year before the ROC; there is no year 0)

RocDateTime built = new RocDateTime(-4, 6, 9);
DateTime gregorian = built;                  // 1908-06-09
string shortText = built.ToString("d");      // "^4/06/09"
string chinese = built.ToString("民國日期"); // "民國前四年六月九日"
```

Numeric formats mark years before the era with `^` (`RocDateTime.BeforeEraSymbol`), and text formats write 民前 or 民國前. Because there is no year 0, `new RocDateTime(0, 1, 1)` throws `ArgumentOutOfRangeException`.

## How do I parse an ROC date string? {#parse}

`RocDateTime.Parse` understands 114/10/24 with slashes, hyphens or dots, the compact 1141024, 民國114年10月24日 and 民前4年6月9日, as well as forms written in Chinese numerals or full-width digits, optionally followed by a time. Unrecognized strings, dates that don't exist, digits that can be read more than one way, and Gregorian dates such as 2025-10-24 or 20251024 (detected as described below) all throw `FormatException`; use `TryParse` if you'd rather not handle exceptions.

```csharp Parse ROC dates
DateTime slash = RocDateTime.Parse("114/10/24");                   // 2025-10-24
DateTime full = RocDateTime.Parse("民國114年10月24日");            // 2025-10-24
DateTime chinese = RocDateTime.Parse("民國一百一十四年十月二十四日"); // 2025-10-24
DateTime compact = RocDateTime.Parse("1141024");                   // 2025-10-24
DateTime padded = RocDateTime.Parse("0990101");                    // 2010-01-01
DateTime beforeEra = RocDateTime.Parse("民前4年6月9日");           // 1908-06-09
DateTime withTime = RocDateTime.Parse("114/10/24 14:30");          // 2025-10-24 14:30
bool ok = RocDateTime.TryParse("88/02/29", out _);                 // false (ROC year 88 has no February 29)
```

Neither the `IFormatProvider` argument of `Parse` nor the current culture affects the result. Digits can be ASCII, full-width or Chinese numerals; each run of Chinese numerals is converted on its own, so whitespace between two runs makes two numbers: 一一四/十/二十 九 is 9:00 on October 20 of ROC year 114. These forms are accepted, and any other form throws:

- **Before the era**: the string may start with 民國; years before the era are written 民前, 民國前, 前, `^` or `-`, optionally followed by whitespace, as in 民前4年6月9日 or ^0040609.
- **Separated dates**: a 1- to 3-digit year and a 1- or 2-digit month and day, separated by `/`, `-`, `.` or whitespace, as in 79.10.24 or 99 12 1. The 年, 月 and 日 markers work too, with 日 optional or written 號, as in 114年10月24號; markers can't be mixed with `/`, `-`, `.` or whitespace used as a separator, so 114年10-24, 114.10.24日 and 114 10 24日 throw.
- **Padded compact dates**: 6 digits with a year other than 00, a month from 01 to 12 and a day from 01 to 31 are `yyMMdd`, and 7 digits are `yyyMMdd`, so 791024 is October 24 of ROC year 79 and 1141024 October 24 of ROC year 114; a date that doesn't exist throws instead of being split another way, as in 791131 (November has no 31st).
- **Unpadded compact dates**: 5 digits, or 6 digits whose year, month and day don't fit `yyMMdd`, are tried in every split and accepted only when exactly one split has a year other than 0, a month from 1 to 12 and a day from 1 to 31: 99120 is January 20 of ROC year 99, 114325 March 25 of ROC year 114, and 001011, whose year 00 doesn't count, January 1 of ROC year 1, while 114102 could be January 2 or October 2 and 34229 could be February 29 of ROC year 34 or February 9 of ROC year 342, so both throw. Five digits that also read as a year and month `yyyMM` (year 1 to 999, month 01 to 12) throw, as in 11410, which could be October of ROC year 114.
- **Date and time in one run**: with 8 to 13 digits, an even count takes a 6-digit date and an odd count a 7-digit one, and the rest is the hour, hour and minutes, or hour, minutes and seconds, as in 11410241430. A run of 7 to 9 digits followed directly by 時, 點 or `:` is a padded date and a one- or two-digit hour, accepted only when exactly one split has a year other than 0, a month from 1 to 12, a day from 1 to 31 and an hour from 0 to 23, as in 11410249:30; 03102310時 could also be 0:00 on February 31 of ROC year 31 and throws; 99010114時 could be 14:00 on January 1 of ROC year 99 or 4:00 on October 11 of ROC year 990 and throws, while 99010114 without 時 is 14:00 on January 1 of ROC year 99.
- **Time**: after whitespace, directly after 日, or after a compact date also after a single `-`. It is written 14:30, 14:30:15, 14時30分15秒 (分 and 秒 optional), or as digits for the hour, hour and minutes, or hour, minutes and seconds, as in 114/10/24 14:30, 114年10月24日14時30分, 1141024-1430 or 990101 9. A 7-digit run followed by `-` and one or two digits throws when its first 6 digits are also a date, since it has two readings: 9901019-15 could be 15:00 on October 19 of ROC year 990 or 9:15 on January 1 of ROC year 99.
- **Ranges**: hours 0 to 23, minutes and seconds 0 to 59, and the date must exist; a part out of range throws instead of being split another way, as in 114/10/24 25.

Gregorian dates throw `FormatException`, judged by the first run of digits after Chinese numerals and full-width digits are converted:

- Exactly four digits followed by `/`, `-`, `.`, whitespace or 年, whatever the year, as in 2025/10/24 or 1799/1231; an ROC year has at most three digits.
- A run of 8, 10, 12 or 14 digits that ends the string or is followed by whitespace and reads in full as `yyyyMMdd`, `yyyyMMddHH`, `yyyyMMddHHmm` or `yyyyMMddHHmmss` with a year from 1800 to 2099, such as 20251024.
- A 6-digit run that isn't a valid `yyMMdd` and whose first 4 digits are 1800 to 2099 followed by 01 to 12 is a Gregorian year and month, such as 202510; 200101 reads as `yyMMdd` and stays January 1 of ROC year 20.

A date before 1800 or after 2099 written as 8 digits that happen to read as a 6-digit date and a two-digit hour is read as an ROC form: 17010101 reads as 1:00 on January 1 of ROC year 17. The [pitfalls](#pitfalls) show how to convert Gregorian strings.

Earlier versions lent digits of the time to the date, picked one reading when there were two, and split the digits another way when a part was out of range: 114/10/12 3:30 read as 23:30 on October 1, 1141024-1430 as 4:14:30 on January 2, and 114102 as January 2. These forms now follow the rules above, and a string without exactly one reading throws.

## What format strings are available? {#formats}

`ToString` accepts the format strings in the table below, and most of them have a constant in `RocDateTimeFormats`. Numeric formats produce text such as 112/03/05, Chinese formats write the year, month and day in Chinese numerals, and `ToString()` with no argument uses `G`, which leaves out the time at midnight. The output is always in the ROC calendar, whatever the culture.

The table uses 14:30:45 on March 5 of ROC year 112 as the example:

| Format | `RocDateTimeFormats` constant | Result | Notes |
|---|---|---|---|
| `d` | `ShortDate` | `112/03/05` | Short date |
| `D` | `LongDate` | `112年3月5日` | Long date |
| `t` | `ShortTime` | `14:30:45` | Short time |
| `T` | `LongTime` | `14時30分45秒` | Long time |
| `f` | `ShortFull` | `112/03/05 14:30:45` | Short date and time |
| `F` | `LongFull` | `112年3月5日14時30分45秒` | Long date and time |
| `g` | `ShortGeneral` | `112/03/05 14:30:45` | Like `f`, but only the date at midnight |
| `G` | `LongGeneral` | `112年3月5日 14時30分45秒` | Space between date and time, only the date at midnight; used by `ToString()` |
| `m` | `ShortYearMonth` | `112/03` | Short year and month |
| `M` | `LongYearMonth` | `112年03月` | Long year and month |
| `民國日期` | `EraDate` | `民國一百一十二年三月五日` | ROC date in Chinese numerals |
| `日期` | `Date` | `一百一十二年三月五日` | Date in Chinese numerals |
| `時間` | `Time` | `十四時三十分四十五秒` | Time in Chinese numerals |
| `民國年` | `EraYear` | `民國一百一十二年` | ROC year in Chinese numerals |
| `年`, `月`, `日` | `Year`, `Month`, `Day` | `一百一十二年`, `三月`, `五日` | Year, month and day in Chinese numerals |
| `時`, `分`, `秒` | `Hour`, `Minute`, `Second` | `十四時`, `三十分`, `四十五秒` | Hour, minute and second in Chinese numerals |
| `yyy`, `MM`, `dd` | (none) | `112`, `03`, `05` | Numeric year, month and day; combine them as `yyy/MM/dd` |
| `HH`, `mm`, `ss` | (none) | `14`, `30`, `45` | Numeric hour, minute and second |

```csharp Format ROC dates
var date = new RocDateTime(112, 3, 5, 14, 30, 45);
string shortDate = date.ToString(RocDateTimeFormats.ShortDate); // "112/03/05"
string custom = date.ToString("yyy/MM/dd");                     // "112/03/05"
string chinese = date.ToString("民國日期");                     // "民國一百一十二年三月五日"
```

`RocDateTime.SetDefaultFormat` changes the default format of `ToString()`, but it affects every call without a format anywhere in the process.

## How do I parse with a fixed format? {#parse-exact}

`RocDateTime.ParseExact` parses with the same format strings as `ToString`, such as `yyy/MM/dd`, `yyyMMdd` or a `RocDateTimeFormats` constant, so a string that `ToString` wrote with a format reads back with the same format. Text that doesn't match the format and dates that don't exist throw `FormatException`; `TryParseExact` returns `false` instead.

```csharp Parse with a fixed format
DateTime slash = RocDateTime.ParseExact("114/10/24", "yyy/MM/dd");            // 2025-10-24
DateTime compact = RocDateTime.ParseExact("1141024", "yyyMMdd");              // 2025-10-24
DateTime withTime = RocDateTime.ParseExact("114/10/24 14:30:00", "f");        // 2025-10-24 14:30
DateTime chinese = RocDateTime.ParseExact("民國一百一十四年十月二十四日", "民國日期"); // 2025-10-24
DateTime month = RocDateTime.ParseExact("114/10", "m");                       // 2025-10-01 (the missing day is 1)
DateTime either = RocDateTime.ParseExact("1141024", "yyy/MM/dd", "yyyMMdd");  // 2025-10-24 (the first format that matches)
bool ok = RocDateTime.TryParseExact("114/1/24", "yyy/MM/dd", out _);         // false (MM takes two digits)
```

When your data always uses one format, use `ParseExact`: it reads the text by that format alone. The rules:

- **Digits**: `yyy` is a year of 1 to 3 digits, optionally preceded by `^` for a year before the era; `ToString` writes 3 digits, and `114`, `99` and `001` are all accepted. `MM`, `dd`, `HH`, `mm` and `ss` take two digits. Only ASCII digits are accepted.
- **Named and Chinese formats**: formats such as `d`, `D`, `f` and `民國日期` are matched the way `ToString` writes them, with a year before the era written as `^` or 民前 depending on the format. Chinese numerals must be written the way `ToString` writes them: 114 is 一百一十四 and 0 is 〇, so 一一四 is rejected. `g` and `G` accept both the date alone and the date with a time.
- **Other characters**: matched literally, whitespace included. But 年, 月 and 日 are formats themselves inside a custom format (see [Common pitfalls](#pitfalls)), so `yyy年MM月dd日` can't read 114年10月24日; to read forms such as 114年10月24日 or 114年03月05日, use the format `D`.
- **Fields the format doesn't write**: the month and day are 1 and the time is 00:00:00, so `m` reads the first day of the month. A format without a year, such as `MM`, `t` or `時間`, can't produce a date and throws `FormatException`.
- **Several formats**: tried in order; the first that matches wins.

## How are time zones handled? {#time-zone}

`RocDateTime` is always Taipei time (UTC+8) and ignores the time zone setting of the machine it runs on. A `DateTime` whose `Kind` is `Utc` or `Local` is converted to Taipei time first, while `Unspecified` carries no time zone information and is taken as Taipei time as it is. Converting back gives an `Unspecified` `DateTime` in Taipei time, and converting to `DateTimeOffset` gives `+08:00`.

```csharp Time zones
RocDateTime fromUtc = new DateTime(2025, 10, 24, 20, 0, 0, DateTimeKind.Utc);
string utcText = fromUtc.ToString("G");   // "114年10月25日 4時0分0秒" (converted to Taipei time)

RocDateTime wallClock = new DateTime(2025, 10, 24, 20, 0, 0); // Kind is Unspecified
string wallText = wallClock.ToString("G"); // "114年10月24日 20時0分0秒"
DateTimeOffset offset = wallClock;         // 2025-10-24 20:00:00 +08:00
```

So even when your code runs on a cloud host set to UTC, `RocDateTime.Today` is still today in Taiwan. `Now` and `Today` read the current time from a `TimeProvider`, which tests can replace with `RocDateTime.SetTimeProvider`; this also affects the whole process.

## Common pitfalls {#pitfalls}

Most `RocDateTime` problems come from input: Gregorian strings passed to `Parse`, unpadded compact dates, UTC times read from a database without a time zone marker, and default values such as `DateTime.MinValue`. On output, watch out for 年, 月 and 日 inside custom formats, format strings copied from `DateTime`, and how JSON writes the value.

- **Passing a Gregorian date string to `RocDateTime.Parse`**: `Parse` reads only ROC years, so 2025/10/24, 2025-10-24 and 20251024 all throw `FormatException`. Parse Gregorian strings with `DateTime.Parse` or `DateTime.ParseExact` first, then assign the result to a `RocDateTime`. An ROC year 18 to 20 date written together with its time as one run of digits may be read as Gregorian: 20010114, meant as 2 p.m. on January 1 of ROC year 20, reads as January 14, 2001 and throws. Put a space between the date and the time, as in 200101 14:00.
- **Writing an unpadded 6-digit date**: 6 digits that read as a valid `yyMMdd` are always read that way, so 100110 9 is 9:00 on January 10 of ROC year 10, not of ROC year 100. Pad the month and day in compact dates: 9:00 on January 10 of ROC year 100 is 1000110 9.
- **Converting UTC times from a database directly**: a `DateTime` read from a database is usually `Unspecified`, so it is treated as Taipei time and ends up 8 hours off. If the stored value is UTC, mark it with `DateTime.SpecifyKind(value, DateTimeKind.Utc)` first, or store a `DateTimeOffset` instead.
- **Using `DateTime.MinValue` to mean "no date"**: it is outside the supported range and throws `ArgumentOutOfRangeException` on conversion; conversely, `default(RocDateTime)` is January 1 of ROC year 1, which isn't an empty value either. Use `RocDateTime?` when there is no date; `RocDateTime.From(DateTime?)` returns `null` when given `null`.
- **Writing 年, 月 or 日 literally in a custom format**: these characters are format strings themselves, so `ToString("yyy年MM月dd日")` gives `112一百一十二年03三月05五日`. For 112年3月5日 use `D`; for the zero-padded 112年03月05日 use string interpolation: `$"{date:yyy}年{date:MM}月{date:dd}日"`.
- **Copying format strings from `DateTime`**: `M` means month and day for `DateTime` but year and month for `RocDateTime` (`112年03月`), and `yyyy` outputs `112y`. Follow the [format string table](#formats) instead.
- **Returning `RocDateTime` directly from an API**: `System.Text.Json` writes it as an ROC date string, and the default encoder escapes the Chinese characters, giving `"114\u5E7410\u670824\u65E5"`, which other systems usually can't read. Use `DateTimeOffset` in outward-facing data types and convert to `RocDateTime` only for display.

## How does it compare with other approaches? {#comparison}

Without a package, you can use .NET's built-in `TaiwanCalendar` with a culture, or convert by hand with `AddYears(-1911)` or `Year - 1911`. All of these work for everyday dates from ROC year 1 (1912) onward; they differ on dates before 1912, February 29 in leap years and Chinese numerals. Every result below was actually run on .NET 10.

```csharp Limits of the built-in approaches
using System.Globalization;

var calendar = new TaiwanCalendar();
int year = calendar.GetYear(new DateTime(2025, 10, 24)); // 114
// calendar.GetYear(new DateTime(1908, 6, 9)) throws ArgumentOutOfRangeException

string shifted = new DateTime(2024, 2, 29).AddYears(-1911)
    .ToString("yyy/MM/dd", CultureInfo.InvariantCulture); // "113/02/28" (February 29 becomes the 28th)

RocDateTime leapDay = new DateTime(2024, 2, 29);
string rocText = leapDay.ToString("d");                    // "113/02/29"
```

- **`TaiwanCalendar`**: `GetYear` and `ToDateTime` convert between Gregorian and ROC years, but only for dates from January 1, 1912; earlier dates throw `ArgumentOutOfRangeException`. To format or parse ROC date strings you have to clone the `zh-TW` `CultureInfo` and set its `DateTimeFormat.Calendar` to a `TaiwanCalendar`: `zh-TW` uses the Gregorian calendar by default, so `yyy/MM/dd` outputs `2025/10/24`, and only after the swap do you get `114/10/24` and can `DateTime.ParseExact` parse 114/10/24. Dates in Chinese numerals can't be parsed, and the long date format `D` depends on the operating system's culture data.
- **`AddYears(-1911)`**: changes the `DateTime`'s year to the ROC year, then outputs it with `yyy`. The shifted year is AD 113, which isn't a leap year, so February 29, 2024, becomes February 28 of year 113. `DayOfWeek` is wrong too — October 24, 2025, is a Friday, but the shifted date is a Wednesday — and dates in 1911 or earlier throw `ArgumentOutOfRangeException`. The shifted value isn't a real date, so don't compare or calculate with it.
- **Building the string yourself from `Year - 1911`**: fine for display from 1912 onward. Before 1912 it is off by one: 1908 gives `-3`, but the correct answer is 4 years before the ROC, and 1911 gives `0`. You also have to write the parsing yourself.
- **TaiwanUtilities `RocDateTime`**: converts anything from 999 years before the ROC era to ROC year 999, parses many written forms, outputs dates in Chinese numerals and looks up public holidays. The time zone is fixed to Taipei time, and out-of-range values such as `DateTime.MinValue` throw.

## Related features {#related}

ROC dates are often used together with public holidays: `RocDateTime.Holiday` tells you whether a day is a holiday, a substitute holiday or a make-up workday. Dates in Chinese numerals are written by `ChineseNumeric`, which can also write any number in Chinese characters. Supported .NET versions, network access at run time and licensing are covered in the FAQ.

:::cards
- [Taiwan public holidays and make-up workdays](/en/holidays) Check whether a day is a holiday, a substitute holiday or a make-up workday, with data from ROC year 87 (1998). `RocHoliday` `RocHolidayDataSet`
- [Chinese numerals and uppercase amounts](/en/chinese-numerals) Convert between Chinese numerals, uppercase money amounts and decimal; the check style ends at whole yuan (元整). `ChineseNumeric` `ChineseCurrency`
- [FAQ](/en/faq) Supported .NET versions, whether anything goes online at run time, and commercial use.
:::
