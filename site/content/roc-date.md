---
title: C# 民國年轉西元：民國日期解析與格式化
description: 用 C# 處理民國紀年：RocDateTime 和 DateTime、DateTimeOffset 之間可以隱含轉換，能解析「民國114年10月24日」「1141024」這類字串，也能輸出「114/10/24」或中文數字的民國日期，民國前的日期同樣支援；並比較 TaiwanCalendar 與 AddYears(-1911) 在閏年和民前日期的限制。
path: /roc-date
order: 40
nav: 民國日期
types: RocDateTime, RocDateTimeFormats
---
# 民國日期

`RocDateTime` 是民國紀年的日期時間型別，可以和 `DateTime` 直接互相指派，也能解析與輸出「114年10月24日」「民前4年6月9日」這類寫法。

## 怎麼用 C# 把西元轉成民國年？ {#quick-start}

從 NuGet 安裝 TaiwanUtilities，把 `DateTime` 指派給 `RocDateTime` 就完成轉換：`Year` 是民國年，`ToString("D")` 輸出「114年10月24日」，再指派回 `DateTime` 就轉回西元。民國前的日期也能轉，`Year` 是負數，文字寫成「民前4年」。型別都在 `TaiwanUtilities` 命名空間，不需要初始化。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 西元與民國互轉
using TaiwanUtilities;

RocDateTime date = new DateTime(2025, 10, 24);
int year = date.Year;             // 114
string text = date.ToString("D"); // "114年10月24日"
DateTime gregorian = date;        // 2025-10-24

RocDateTime early = new DateTime(1908, 6, 9);
int earlyYear = early.Year;             // -4
string earlyText = early.ToString("D"); // "民前4年6月9日"
```

`RocDateTime` 一律是臺北時間（UTC+8），`DateTime` 的 `Kind` 怎麼處理，見[時區](#time-zone)。

## 該用哪個型別與方法？ {#api-overview}

民國日期的型別是 `RocDateTime`，它是不可變的結構，和 `DateTime`、`DateTimeOffset` 之間可以隱含轉換。解析用 `Parse` 或 `TryParse`，格式固定時用 `ParseExact`，輸出用 `ToString`，格式字串的常數在 `RocDateTimeFormats`。當天是不是國定假日，讀 `Holiday` 屬性，回傳的 `RocHoliday` 寫出放假的原因。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 西元轉民國 | `RocDateTime date = dateTime;` 或 [`RocDateTime.From(DateTime)`](/api/roc-date-time#from-date-time) | `RocDateTime` |
| 轉換可能是 `null` 的 `DateTime?` | [`RocDateTime.From(DateTime?)`](/api/roc-date-time#from-date-time-2) | `RocDateTime?` |
| 民國轉西元 | `DateTime d = date;` 或 [`RocDateTime.ToDateTime()`](/api/roc-date-time#to-date-time) | `DateTime` |
| 轉成帶時區位移的時間 | `DateTimeOffset o = date;` 或 [`RocDateTime.ToDateTimeOffset()`](/api/roc-date-time#to-date-time-offset) | `DateTimeOffset` |
| 用民國年月日建立 | [`new RocDateTime(int, int, int)`](/api/roc-date-time#roc-date-time-int-int-int) | `RocDateTime` |
| 解析民國日期字串 | [`RocDateTime.Parse(string)`](/api/roc-date-time#parse-string) | `RocDateTime` |
| 解析失敗時不丟例外 | [`RocDateTime.TryParse(string?, out RocDateTime)`](/api/roc-date-time#try-parse-string-roc-date-time) | `bool` |
| 照固定的格式解析 | [`RocDateTime.ParseExact(string, string)`](/api/roc-date-time#parse-exact-string-string) | `RocDateTime` |
| 照固定的格式解析，失敗時不丟例外 | [`RocDateTime.TryParseExact(string?, string, out RocDateTime)`](/api/roc-date-time#try-parse-exact-string-string-roc-date-time) | `bool` |
| 輸出成指定格式 | [`RocDateTime.ToString(string?)`](/api/roc-date-time#to-string-string) | `string` |
| 取得今天 | [`RocDateTime.Today`](/api/roc-date-time#today) | `RocDateTime` |
| 查當天的國定假日 | [`RocDateTime.Holiday`](/api/roc-date-time#holiday) | [`RocHoliday`](/holidays) |

`Year` 是民國年，民國前是負數；`Month`、`Day`、`Hour`、`DayOfWeek` 等屬性和 `DateTime` 相同，`IsBeforeEra` 表示是否在民國元年以前。支援的範圍是民前 999 年 1 月 1 日到民國 999 年 12 月 31 日，也就是 `RocDateTime.MinValue` 與 `RocDateTime.MaxValue`。

## 民國年怎麼換算？民前的日期怎麼表示？ {#year-conversion}

民國元年是西元 1912 年，民國年等於西元年減 1911。西元 1911 年是民前 1 年，中間沒有民國 0 年，所以民前的年數是 1912 減西元年。`RocDateTime` 的 `Year` 用負數表示民前，例如民前 4 年是 `-4`，建構式也接受同樣的寫法。

```csharp 民前的日期
RocDateTime lastYear = new DateTime(1911, 12, 31);
int year = lastYear.Year;                    // -1（民前1年，沒有民國0年）

RocDateTime built = new RocDateTime(-4, 6, 9);
DateTime gregorian = built;                  // 1908-06-09
string shortText = built.ToString("d");      // "^4/06/09"
string chinese = built.ToString("民國日期"); // "民國前四年六月九日"
```

數字格式用 `^` 表示民前（`RocDateTime.BeforeEraSymbol`），文字格式寫成「民前」或「民國前」。沒有民國 0 年，所以 `new RocDateTime(0, 1, 1)` 會丟 `ArgumentOutOfRangeException`。

## 怎麼解析民國日期字串？ {#parse}

`RocDateTime.Parse` 認得用斜線、連字號或點分隔的「114/10/24」、沒有分隔的「1141024」、「民國114年10月24日」「民前4年6月9日」，以及中文數字與全形數字的寫法，後面還可以接時間。認不得的字串、不存在的日期、有兩種以上讀法的數字，以及「2025-10-24」「20251024」這類西元日期（判斷方式見下文）都丟 `FormatException`，不想處理例外就用 `TryParse`。

```csharp 解析民國日期
DateTime slash = RocDateTime.Parse("114/10/24");                   // 2025-10-24
DateTime full = RocDateTime.Parse("民國114年10月24日");            // 2025-10-24
DateTime chinese = RocDateTime.Parse("民國一百一十四年十月二十四日"); // 2025-10-24
DateTime compact = RocDateTime.Parse("1141024");                   // 2025-10-24
DateTime padded = RocDateTime.Parse("0990101");                    // 2010-01-01
DateTime beforeEra = RocDateTime.Parse("民前4年6月9日");           // 1908-06-09
DateTime withTime = RocDateTime.Parse("114/10/24 14:30");          // 2025-10-24 14:30
bool ok = RocDateTime.TryParse("88/02/29", out _);                 // false（民國 88 年沒有 2 月 29 日）
```

`Parse` 的 `IFormatProvider` 參數與執行環境的文化設定都不影響結果。數字可以是半形、全形或中文數字；每段中文數字各自換算，中間隔空白就是兩個數字，例如「一一四/十/二十 九」是民國 114 年 10 月 20 日 9 時。認得的寫法如下，其他寫法都丟例外：

- **民前**：開頭可以加「民國」；民前寫成「民前」「民國前」「前」、`^` 或 `-`，後面可以隔空白，例如「民前4年6月9日」「^0040609」。
- **有分隔的日期**：年 1 到 3 位、月與日 1 到 2 位，用 `/`、`-`、`.` 或空白分隔，例如「79.10.24」「99 12 1」。也可以用「年」「月」「日」標記，「日」可以省略或寫成「號」，例如「114年10月24號」；標記不能與 `/`、`-`、`.` 或當分隔的空白混用，「114年10-24」「114.10.24日」「114 10 24日」都丟例外。
- **補零的緊湊日期**：年不為 00、月在 01 到 12、日在 01 到 31 的 6 位數是 `yyMMdd`，7 位數是 `yyyMMdd`，例如「791024」是民國 79 年 10 月 24 日，「1141024」是民國 114 年 10 月 24 日；日期不存在時丟例外，不會改用別的拆法，例如「791131」（11 月沒有 31 日）。
- **沒補零的緊湊日期**：5 位數，或年、月、日不像 `yyMMdd` 的 6 位數，試遍各種拆法，只有一種拆法的年不為 0、月在 1 到 12、日在 1 到 31 時才收，例如「99120」是民國 99 年 1 月 20 日，「114325」是民國 114 年 3 月 25 日，「001011」的年 00 不算，是民國 1 年 1 月 1 日；「114102」可以是 1 月 2 日或 10 月 2 日，「34229」可以是 34 年 2 月 29 日或 342 年 2 月 9 日，都丟例外。5 位數也讀得成年月 `yyyMM`（年 1 到 999、月 01 到 12）時丟例外，例如「11410」可以是民國 114 年 10 月。
- **日期直接接時間**：8 到 13 位數時，偶數位日期取 6 位、奇數取 7 位，剩下的是時、時分或時分秒，例如「11410241430」。7 到 9 位數直接接「時」「點」或「:」時，是補零的日期加一或兩位數的時，只有一種拆法的年不為 0、月在 1 到 12、日在 1 到 31、時在 0 到 23 才收，例如「11410249:30」；「03102310時」也可以是 31 年 2 月 31 日 0 時，丟例外；「99010114時」可以是 99 年 1 月 1 日 14 時或 990 年 10 月 11 日 4 時，丟例外，不接「時」的「99010114」則是 99 年 1 月 1 日 14 時。
- **時間**：接在空白後面，「日」後面可以直接相連，緊湊日期後面也可以隔一個 `-`。寫成「14:30」「14:30:15」、「14時30分15秒」（「分」「秒」可以省略），或純數字的時、時分、時分秒，例如「114/10/24 14:30」「114年10月24日14時30分」「1141024-1430」「990101 9」。7 位數隔 `-` 接一或兩位數，而前 6 位也是日期時，有兩種讀法，丟例外：「9901019-15」可以是 990 年 10 月 19 日 15 時，也可以是 99 年 1 月 1 日 9 時 15 分。
- **範圍**：時 0 到 23、分與秒 0 到 59，日期要存在；超出範圍丟例外，不會改用別的拆法，例如「114/10/24 25」。

西元日期丟 `FormatException`，看第一段數字判斷（中文數字與全形數字換算後）：

- 剛好四位數，後面接 `/`、`-`、`.`、空白或「年」，不論年份，例如「2025/10/24」「1799/1231」；民國年最多三位數。
- 8、10、12 或 14 位數、後面是結尾或空白，整段讀得成年份在 1800 到 2099 的 `yyyyMMdd`、`yyyyMMddHH`、`yyyyMMddHHmm` 或 `yyyyMMddHHmmss`，例如「20251024」。
- 6 位數讀不成合法的 `yyMMdd`，而前 4 位是 1800 到 2099、後 2 位是 01 到 12，是西元年月，例如「202510」；「200101」讀得成 `yyMMdd`，仍是民國 20 年 1 月 1 日。

1800 年以前、2099 年以後的日期寫成 8 位數，剛好讀得成 6 位日期加兩位數的時，會照民國的寫法讀：「17010101」讀成民國 17 年 1 月 1 日 1 時。西元字串怎麼轉，見[要注意](#pitfalls)。

先前的版本會把時間的數字借給日期，有兩種讀法時挑一種，超出範圍時改用別的拆法：「114/10/12 3:30」讀成 10 月 1 日 23 時 30 分，「1141024-1430」讀成 1 月 2 日 4 時 14 分 30 秒，「114102」讀成 1 月 2 日。現在照上面的規則讀，讀不出唯一的結果就丟例外。

## 有哪些格式字串？ {#formats}

`ToString` 接受下表的格式字串，大部分在 `RocDateTimeFormats` 都有對應的常數。數字格式輸出「112/03/05」這類寫法，中文格式把年月日寫成中文數字；不帶參數的 `ToString()` 用 `G`，時間是午夜時只輸出日期。輸出固定是民國紀年，不受文化設定影響。

下表以 112 年 3 月 5 日 14:30:45 為例：

| 格式 | `RocDateTimeFormats` 常數 | 結果 | 說明 |
|---|---|---|---|
| `d` | `ShortDate` | `112/03/05` | 簡短日期 |
| `D` | `LongDate` | `112年3月5日` | 完整日期 |
| `t` | `ShortTime` | `14:30:45` | 簡短時間 |
| `T` | `LongTime` | `14時30分45秒` | 完整時間 |
| `f` | `ShortFull` | `112/03/05 14:30:45` | 簡短日期時間 |
| `F` | `LongFull` | `112年3月5日14時30分45秒` | 完整日期時間 |
| `g` | `ShortGeneral` | `112/03/05 14:30:45` | 同 `f`，但時間是午夜時只輸出日期 |
| `G` | `LongGeneral` | `112年3月5日 14時30分45秒` | 日期與時間之間有空格，時間是午夜時只輸出日期；`ToString()` 用這個 |
| `m` | `ShortYearMonth` | `112/03` | 簡短年月 |
| `M` | `LongYearMonth` | `112年03月` | 完整年月 |
| `民國日期` | `EraDate` | `民國一百一十二年三月五日` | 中文數字的民國日期 |
| `日期` | `Date` | `一百一十二年三月五日` | 中文數字的日期 |
| `時間` | `Time` | `十四時三十分四十五秒` | 中文數字的時間 |
| `民國年` | `EraYear` | `民國一百一十二年` | 中文數字的民國年 |
| `年`、`月`、`日` | `Year`、`Month`、`Day` | `一百一十二年`、`三月`、`五日` | 中文數字的年、月、日 |
| `時`、`分`、`秒` | `Hour`、`Minute`、`Second` | `十四時`、`三十分`、`四十五秒` | 中文數字的時、分、秒 |
| `yyy`、`MM`、`dd` | （無） | `112`、`03`、`05` | 數字的年、月、日，可以組合成 `yyy/MM/dd` |
| `HH`、`mm`、`ss` | （無） | `14`、`30`、`45` | 數字的時、分、秒 |

```csharp 格式化
var date = new RocDateTime(112, 3, 5, 14, 30, 45);
string shortDate = date.ToString(RocDateTimeFormats.ShortDate); // "112/03/05"
string custom = date.ToString("yyy/MM/dd");                     // "112/03/05"
string chinese = date.ToString("民國日期");                     // "民國一百一十二年三月五日"
```

`RocDateTime.SetDefaultFormat` 可以改掉 `ToString()` 的預設格式，但會影響整個行程裡所有未指定格式的呼叫。

## 怎麼照固定的格式解析？ {#parse-exact}

`RocDateTime.ParseExact` 用和 `ToString` 相同的格式字串解析，例如 `yyy/MM/dd`、`yyyMMdd` 或 `RocDateTimeFormats` 的常數，`ToString` 用某個格式寫出的字串，用同一個格式就讀得回來。字串與格式不符、日期不存在都丟 `FormatException`，`TryParseExact` 則回傳 `false`。

```csharp 照固定的格式解析
DateTime slash = RocDateTime.ParseExact("114/10/24", "yyy/MM/dd");            // 2025-10-24
DateTime compact = RocDateTime.ParseExact("1141024", "yyyMMdd");              // 2025-10-24
DateTime withTime = RocDateTime.ParseExact("114/10/24 14:30:00", "f");        // 2025-10-24 14:30
DateTime chinese = RocDateTime.ParseExact("民國一百一十四年十月二十四日", "民國日期"); // 2025-10-24
DateTime month = RocDateTime.ParseExact("114/10", "m");                       // 2025-10-01（沒寫到的日是 1）
DateTime either = RocDateTime.ParseExact("1141024", "yyy/MM/dd", "yyyMMdd");  // 2025-10-24（第一個相符的格式）
bool ok = RocDateTime.TryParseExact("114/1/24", "yyy/MM/dd", out _);         // false（MM 要兩位數）
```

資料的格式固定時用 `ParseExact`，只照指定的格式讀。比對的規則如下：

- **數字**：`yyy` 是 1 到 3 位數的年，前面可以有 `^` 表示民前；`ToString` 寫 3 位，`114`、`99`、`001` 都收。`MM`、`dd`、`HH`、`mm`、`ss` 要兩位數。數字只收半形。
- **具名與中文格式**：`d`、`D`、`f`、`民國日期` 這類格式照 `ToString` 的寫法比對，民前跟著格式寫成 `^` 或「民前」。中文數字要和 `ToString` 寫的相同：114 是「一百一十四」，0 是「〇」，「一一四」不收。`g`、`G` 只有日期、日期加時間兩種寫法都收。
- **其他字元**：照字面比對，空白也是。但「年」「月」「日」在自訂格式裡本身就是格式（見[要注意](#pitfalls)），`yyy年MM月dd日` 讀不了「114年10月24日」；要讀「114年10月24日」「114年03月05日」這類寫法，格式用 `D`。
- **沒寫到的欄位**：月與日是 1，時、分、秒是 0，所以 `m` 讀出當月 1 日。沒寫到年的格式，例如 `MM`、`t`、`時間`，讀不出日期，丟 `FormatException`。
- **多個格式**：依序嘗試，第一個相符的格式勝出。

## 時區怎麼處理？ {#time-zone}

`RocDateTime` 一律是臺北時間（UTC+8），不讀執行機器的時區設定。`Kind` 是 `Utc` 或 `Local` 的 `DateTime` 會先換算成臺北時間；`Unspecified` 沒有時區資訊，直接當成臺北的時間。轉回 `DateTime` 時得到 `Unspecified` 的臺北時間，轉成 `DateTimeOffset` 則帶 `+08:00`。

```csharp 時區
RocDateTime fromUtc = new DateTime(2025, 10, 24, 20, 0, 0, DateTimeKind.Utc);
string utcText = fromUtc.ToString("G");   // "114年10月25日 4時0分0秒"（換算成臺北時間）

RocDateTime wallClock = new DateTime(2025, 10, 24, 20, 0, 0); // Kind 是 Unspecified
string wallText = wallClock.ToString("G"); // "114年10月24日 20時0分0秒"
DateTimeOffset offset = wallClock;         // 2025-10-24 20:00:00 +08:00
```

所以程式放在 UTC 時區的雲端主機上，`RocDateTime.Today` 仍是臺灣的今天。`Now` 與 `Today` 從 `TimeProvider` 取得現在的時間，測試時可以用 `RocDateTime.SetTimeProvider` 換掉，這同樣會影響整個行程。

## 要注意 {#pitfalls}

`RocDateTime` 的問題多半出在輸入：西元字串交給 `Parse`、沒補零的緊湊日期、資料庫讀出的 UTC 時間沒有標記時區，或拿 `DateTime.MinValue` 這類預設值來轉換。輸出時則要留意自訂格式裡的「年月日」、照搬 `DateTime` 的格式字串，以及 JSON 的寫法。

- **把西元日期字串交給 `RocDateTime.Parse`**：`Parse` 只認民國年，「2025/10/24」「2025-10-24」「20251024」都丟 `FormatException`。西元字串先用 `DateTime.Parse` 或 `DateTime.ParseExact` 解析，再指派給 `RocDateTime`。民國 18 到 20 年的日期連同時間寫成一整段數字時，可能被當成西元：民國 20 年 1 月 1 日 14 時寫成「20010114」，讀得成西元 2001 年 1 月 14 日而丟例外。日期與時間之間加空白，寫成「200101 14:00」。
- **沒補零的 6 位數日期**：6 位數讀得成合法的 `yyMMdd` 時一律照 `yyMMdd` 讀，「100110 9」是民國 10 年 1 月 10 日 9 時，不是 100 年 1 月 10 日。緊湊寫法的月與日要補零，民國 100 年 1 月 10 日 9 時寫成「1000110 9」。
- **資料庫讀出的 UTC 時間直接轉換**：從資料庫讀出的 `DateTime` 通常是 `Unspecified`，會被當成臺北時間，結果差 8 小時。資料存的是 UTC 時，先用 `DateTime.SpecifyKind(value, DateTimeKind.Utc)` 標記，或改存 `DateTimeOffset`。
- **拿 `DateTime.MinValue` 表示「沒有日期」**：它不在支援的範圍內，轉換時丟 `ArgumentOutOfRangeException`；反過來，`default(RocDateTime)` 是民國 1 年 1 月 1 日，也不代表空值。沒有日期時用 `RocDateTime?`，`RocDateTime.From(DateTime?)` 收到 `null` 會回傳 `null`。
- **在自訂格式裡直接寫「年」「月」「日」**：這三個字本身就是格式字串，`ToString("yyy年MM月dd日")` 會得到 `112一百一十二年03三月05五日`。要「112年3月5日」用 `D`；要補零的「112年03月05日」，用字串插值 `$"{date:yyy}年{date:MM}月{date:dd}日"`。
- **照搬 `DateTime` 的格式字串**：`M` 在 `DateTime` 是月日，在 `RocDateTime` 是年月（`112年03月`）；`yyyy` 會輸出 `112y`。改照[格式字串表](#formats)寫。
- **把 `RocDateTime` 直接放進 API 的回應**：`System.Text.Json` 把它寫成民國日期字串，預設的編碼器還會把中文跳脫，得到 `"114\u5E7410\u670824\u65E5"`，其他系統通常讀不懂。對外的資料型別用 `DateTimeOffset`，要顯示時再轉成 `RocDateTime`。

## 跟其他做法比較 {#comparison}

不用套件時，可以用 .NET 內建的 `TaiwanCalendar` 搭配文化設定，或用 `AddYears(-1911)`、`Year - 1911` 自己換算。民國元年以後的日常日期，這幾種做法都能用；差別在民前的日期、閏年的 2 月 29 日與中文數字。下面的結果都在 .NET 10 實際跑過。

```csharp 內建做法的限制
using System.Globalization;

var calendar = new TaiwanCalendar();
int year = calendar.GetYear(new DateTime(2025, 10, 24)); // 114
// calendar.GetYear(new DateTime(1908, 6, 9)) 丟 ArgumentOutOfRangeException

string shifted = new DateTime(2024, 2, 29).AddYears(-1911)
    .ToString("yyy/MM/dd", CultureInfo.InvariantCulture); // "113/02/28"（2 月 29 日變成 28 日）

RocDateTime leapDay = new DateTime(2024, 2, 29);
string rocText = leapDay.ToString("d");                    // "113/02/29"
```

- **`TaiwanCalendar`**：`GetYear` 與 `ToDateTime` 可以換算西元與民國年，只支援 1912 年 1 月 1 日以後的日期，更早的丟 `ArgumentOutOfRangeException`。要輸出或解析民國日期字串，得複製 `zh-TW` 的 `CultureInfo`，把 `DateTimeFormat.Calendar` 換成 `TaiwanCalendar`：`zh-TW` 預設用西元曆，`yyy/MM/dd` 輸出 `2025/10/24`，換過之後才是 `114/10/24`，`DateTime.ParseExact` 也才解析得了「114/10/24」。中文數字的日期解析不了，長日期 `D` 的寫法由作業系統的文化資料決定。
- **`AddYears(-1911)`**：把 `DateTime` 的年份直接改成民國年，再用 `yyy` 輸出。減完的年份是西元 113 年，不是閏年，所以 2024 年 2 月 29 日會變成 113 年 2 月 28 日；`DayOfWeek` 也不對，2025 年 10 月 24 日是星期五，減完變成星期三；1911 年以前的日期丟 `ArgumentOutOfRangeException`。減完的值不是真的日期，不能再拿去比較或計算。
- **`Year - 1911` 自己組字串**：1912 年以後只用來顯示沒問題。民前的日期會差一年，1908 年算出 `-3`，正確是民前 4 年；1911 年算出 `0`。解析也要自己寫。
- **TaiwanUtilities 的 `RocDateTime`**：民前 999 年到民國 999 年都能轉，能解析多種寫法、輸出中文數字的日期，也能查國定假日。時區固定是臺北時間，範圍外的值（例如 `DateTime.MinValue`）會丟例外。

## 還有哪些相關功能？ {#related}

民國日期常和國定假日一起用，`RocDateTime.Holiday` 查當天是否放假、補假或補行上班。中文數字的民國日期由 `ChineseNumeric` 產生，同一個型別也能把任意數字寫成國字。支援的 .NET 版本、執行期會不會連網與授權，集中在常見問題頁。

:::cards
- [國定假日與補班日](/holidays) 查某一天是否放假、補假或補行上班，資料從民國 87 年起。 `RocHoliday` `RocHolidayDataSet`
- [中文數字與大寫金額](/chinese-numerals) 中文數字、大寫金額與 decimal 互轉，支票寫法到元整。 `ChineseNumeric` `ChineseCurrency`
- [常見問題](/faq) 支援的 .NET 版本、執行期會不會連網、能不能商用。
:::
