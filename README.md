# 🇹🇼 TaiwanUtilities

[![CI/CD](https://github.com/orlys/TaiwanUtilities/actions/workflows/ci.yml/badge.svg)](https://github.com/orlys/TaiwanUtilities/actions/workflows/ci.yml) [![NuGet Version](https://img.shields.io/nuget/v/TaiwanUtilities)](https://www.nuget.org/packages/TaiwanUtilities) [![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

文件網站：[orlys.github.io/TaiwanUtilities](https://orlys.github.io/TaiwanUtilities/)（[English](https://orlys.github.io/TaiwanUtilities/en/)）· 給 AI 工具讀的 [llms.txt](https://orlys.github.io/TaiwanUtilities/llms.txt)

處理台灣在地資料的 .NET 程式庫：地址與郵遞區號、中文數字與金額、民國日期與國定假日、證號的驗證與產生、中文髒話過濾。資料都編在套件裡，執行期不讀檔也不連線，裝好就能直接呼叫。

```bash
dotnet add package TaiwanUtilities
```

所有型別都在 `TaiwanUtilities` 命名空間。

想知道專案裡哪些程式碼能換成這個套件？把下面這段提示詞貼給你的 AI 程式助手：

```text
看看 TaiwanUtilities（https://github.com/orlys/TaiwanUtilities）這個 .NET 套件可以幫我們處理哪些部分。先讀 https://orlys.github.io/TaiwanUtilities/llms.txt 了解它的功能和 API，再找出我們專案裡自己處理郵遞區號、地址、民國日期與假日、身分證字號或統一編號等證號、中文數字與金額、髒話過濾的程式碼，列出每個可以換成這個套件的位置、對應的 API，以及換掉後行為會不會不同。
```

| 要做的事 | 用這個 |
|---|---|
| 查郵遞區號（3+3 碼）、驗證地址、地址自動完成 | [`ZipCode`](#郵遞區號-zipcode) |
| 把地址字串拆成縣市、路、巷、號、樓，或轉成英文地址 | [`PostalAddress`](#地址-postaladdress) |
| 中文數字、大寫金額與 `decimal` 互轉 | [`ChineseNumeric`、`ChineseCurrency`](#中文數字-chinesenumeric--chinesecurrency) |
| 民國日期的解析與格式化、查國定假日 | [`RocDateTime`](#民國日期-rocdatetime) |
| 驗證身分證字號、統一編號、自然人憑證、發票載具與捐贈碼，或產生測試用的號碼 | [`TaiwanIdentifiers`](#證號-taiwanidentifiers) |
| 偵測或遮蔽中文髒話 | [`ChineseProfanity`](#中文髒話-chineseprofanity) |

## 相容性

| 框架 | 版本 |
|------|------|
| .NET | 現行仍受支援的 LTS 版本 |
| .NET Standard | 2.0 |
| .NET Framework | 4.7.2 |

- .NET 的版本跟著微軟的支援週期走：CI 每月檢查一次，新的 LTS 正式發行就加入，舊的 LTS 結束支援就移除。
  目前有哪些版本，看 [nuget.org 套件頁](https://www.nuget.org/packages/TaiwanUtilities)的 Frameworks 分頁。
- .NET 的組件沒有執行期的第三方相依。
  .NET Standard 2.0 與 .NET Framework 4.7.2 的組件相依 System.Text.Json、Microsoft.Bcl.TimeProvider、System.Collections.Immutable（都是 10.0.x 以上）與 Microsoft.Bcl.HashCode，
  .NET Framework 4.7.2 另外相依 Lib.Harmony 與 System.Net.Http。
  建置時用的 Polyfill 已編進組件，不會傳給使用端。
- .NET Standard 2.0 與 .NET Framework 4.7.2 的組件少了下列 API，其餘 API 相同：
  - `IParsable<T>`、`ISpanParsable<T>`（`RocDateTime`、`ChineseNumeric`、`ChineseCurrency`；`PostalAddress` 只有 `IParsable<T>`），
    請直接呼叫 `Parse`、`TryParse`。
  - `RocDateTime` 的 `System.Numerics` 運算子介面（`IComparisonOperators`、`IEqualityOperators`、`IAdditionOperators`、`ISubtractionOperators`），
    以及 `RocDateTime`、`ChineseNumeric` 的 `IMinMaxValue<T>`。
    運算子與 `MinValue`、`MaxValue` 本身照常可用。
  - `RocDateTime.Deconstruct(out DateOnly, out TimeOnly)`，所以 `var (date, time) = roc;` 無法編譯。
- 清單以外的 .NET 版本，例如已結束支援的 .NET 8、9，NuGet 會挑 .NET Standard 2.0 的組件：上面那些 API 都用不到，執行期也會相依那三個 10.0.x 套件。
  直接參考 System.Text.Json 8.x、9.x 的專案會在還原時得到 NU1605（套件降級），把它升到 10.0.x 以上即可。
  .NET 7 以前的專案建置時另有 System.Text.Json 不支援該框架的警告。
- **.NET Framework 4.7.2 會修補 `JavaScriptSerializer`**：套件相依 Lib.Harmony，組件載入時修補整個行程內的 `System.Web.Script.Serialization.JavaScriptSerializer`，讓它把 `ChineseNumeric`、`RocDateTime`、`PostalAddress` 序列化成字串。其他型別的序列化結果不變；其他框架沒有這項修補。

從 2.x 升級請看 [docs/MIGRATION_3_0.md](docs/MIGRATION_3_0.md)。

---

## 郵遞區號 `ZipCode`

內嵌中華郵政全台約 8 萬筆投遞規則，CI 每月檢查中華郵政的資料，有變動就隨套件更新；資料版本可由 `ZipCode.DataVersion` 取得。

```csharp
using TaiwanUtilities;

// 查郵遞區號：查到是 ZipCodeFoundResult，查不到是 ZipCodeNotFoundResult，不會丟例外
if (ZipCode.Find("台北市信義區市府路1號") is ZipCodeFoundResult found)
{
    // found.ZipCode: "110204"
    // found.ZipCode3: "110"
    // found.NormalizedAddress: "臺北市信義區市府路1號"
}

bool missing = ZipCode.Find("這不是地址") is ZipCodeNotFoundResult; // true

// 驗證地址：失敗時 FailureReason 說明原因
PostalValidationResult ok = ZipCode.ValidateAddress("台北市信義區市府路1號");
// ok.IsValid: true
// ok.ZipCode: "110204"

PostalValidationResult bad = ZipCode.ValidateAddress("台北市信義區不存在路1號");
// bad.IsValid: false
// bad.FailureReason: PostalValidationFailureReason.RoadNotFound

// 自動完成：輸入到一半的地址，回傳候選地址與郵遞區號
IReadOnlyList<PostalAddressSuggestion> suggestions = ZipCode.GetSuggestions("台北市信義區市府", maxResults: 5);
// suggestions[0].AddressText: "臺北市信義區市府路"
// suggestions[0].ZipCode: "110204"
```

## 地址 `PostalAddress`

把地址字串拆成各個部分，並把「台」正規化成「臺」、全形數字轉半形。

```csharp
using TaiwanUtilities;

PostalAddress addr = PostalAddress.Parse("台北市信義區市府路1號5樓之3");
// addr.City: "臺北市"
// addr.District: "信義區"
// addr.Road: "市府路"
// addr.Number: 1
// addr.Floor: "5樓"
// addr.SubFloor: 3
// addr.NormalizedAddress: "臺北市信義區市府路1號5樓之3"

// 英文地址（中華郵政格式，路名用官方英譯）
string? english = PostalAddress.Parse("臺北市中正區忠孝東路一段1號5樓").ToEnglish();
// "5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City"

// 輸入不一定是地址時用 TryParse：字串裡沒有任何地址單位（縣市、路、號、樓…）就回傳 false
bool parsed = PostalAddress.TryParse("Hello World", out PostalAddress? none); // false
```

- `Parse` 遇到不是地址的字串會丟出 `FormatException`。
- `ToEnglish()` 在缺少縣市或行政區，或路名與村里都查不到官方英譯時回傳 `null`；沒有路名的村里地址會輸出官方村里英譯。

## 中文數字 `ChineseNumeric` / `ChineseCurrency`

中文數字與 `decimal` 互轉，繁體、簡體的大小寫和全形、半形數字都認得。金額另外用 `ChineseCurrency`，支票格式角、分不計，金額寫到元整。

```csharp
using TaiwanUtilities;

// 解析：大小寫混用、省略單位都可以
ChineseNumeric value = ChineseNumeric.Parse("貳千參陸九"); // 2369
decimal number = (decimal)value;                          // 2369

// 格式化
string upper = value.ToString("TW");      // 貳仟參佰陸拾玖（繁體大寫）
string lower = value.ToString("tw");      // 二千三百六十九（繁體小寫）
string simplified = value.ToString("CN"); // 贰仟参佰陆拾玖（簡體大寫）
string fullWidth = value.ToString("FW");  // ２３６９（全形數字）

// 金額
ChineseCurrency price = (ChineseCurrency)123.45m;
string twd = price.ToString("twd");   // 壹佰貳拾參元肆角伍分
string check = price.ToString("TWD"); // 壹佰貳拾參元整（支票寫法：角、分不計）
```

格式字串也可以用常數：`ChineseNumericFormats.TraditionalUppercase`、`ChineseCurrencyFormats.Check` 等。

## 民國日期 `RocDateTime`

民國紀年的日期時間，和 `DateTime`、`DateTimeOffset` 之間可以隱含轉換，民國前的日期也能用。國定假日查的是行政院公告的資料，從民國 87 年起。

```csharp
using TaiwanUtilities;

RocDateTime a = new DateTime(2025, 10, 24);  // 114年10月24日
RocDateTime b = new DateTime(1908, 6, 9);    // 民前4年6月9日

// 解析
RocDateTime c = RocDateTime.Parse("民國114年10月24日");
DateTime gregorian = c; // 2025-10-24
// 西元字串（"2025-10-24"、"20251024"）丟 FormatException，先用 DateTime.Parse 再指派
RocDateTime d = RocDateTime.ParseExact("1141024", "yyyMMdd"); // 照固定的格式解析，格式字串與 ToString 相同

// 格式化
string s1 = a.ToString("D");        // 114年10月24日
string s2 = a.ToString("g");        // 114/10/24（時間是午夜時省略時間）
string s3 = a.ToString("民國日期"); // 民國一百一十四年十月二十四日

// 國定假日
RocHoliday holiday = a.Holiday;
// holiday.IsHoliday: true
// holiday.Description: "補假"
```

<details>
<summary>格式字串對照表（以 112 年 3 月 5 日 14:30:45 為例）</summary>

| 格式 | 結果 | 說明 |
|------|------|------|
| `d` | `112/03/05` | 簡短日期 |
| `D` | `112年3月5日` | 完整日期 |
| `t` | `14:30:45` | 簡短時間 |
| `T` | `14時30分45秒` | 完整時間 |
| `f` | `112/03/05 14:30:45` | 簡短日期時間 |
| `F` | `112年3月5日14時30分45秒` | 完整日期時間 |
| `g` | `112/03/05 14:30:45` | 同 `f`，但時間是午夜時只輸出日期 |
| `G` | `112年3月5日 14時30分45秒` | 完整日期時間，日期與時間之間有空格；不帶格式的 `ToString()` 用這個 |
| `m` | `112/03` | 簡短年月 |
| `M` | `112年03月` | 完整年月 |
| `民國日期` | `民國一百一十二年三月五日` | 中文數字的民國日期 |
| `日期` | `一百一十二年三月五日` | 中文數字的日期 |
| `時間` | `十四時三十分四十五秒` | 中文數字的時間 |
| `民國年` | `民國一百一十二年` | 中文數字的民國年 |
| `年`、`月`、`日` | `一百一十二年`、`三月`、`五日` | 中文數字的年、月、日 |
| `時`、`分`、`秒` | `十四時`、`三十分`、`四十五秒` | 中文數字的時、分、秒 |
| `yyy`、`MM`、`dd` | `112`、`03`、`05` | 數字的年、月、日 |
| `HH`、`mm`、`ss` | `14`、`30`、`45` | 數字的時、分、秒 |

以上都有對應的常數，在 `RocDateTimeFormats`。

</details>

### 假日資料

查詢順序：手動增刪的 > 執行期更新的 > 套件內嵌的。套件每天由 CI 同步政府公告並發版；不想等新版的話，可以在執行期自行更新。

```csharp
// 手動加一天假
RocHolidayDataSet.Add(
    new RocDateTime(114, 12, 25),
    new RocHoliday(true, RocHolidayRole.All, "聖誕節"));

// 從遠端更新：先抓本專案的 GitHub Release，今年或明年還缺資料時再向 data.gov.tw 補；
// 連不上時丟 HttpRequestException；失敗的來源不會動到資料，另一個來源下載到的年份仍會更新
await RocHolidayDataSet.UpdateAsync();

// 從自己的 CSV 檔或串流更新
await RocHolidayDataSet.UpdateFromAsync("holidays.csv");
await RocHolidayDataSet.UpdateFromStreamAsync(stream);

// 丟掉執行期的變更，回到套件內嵌的資料
RocHolidayDataSet.Reload();
```

## 證號 `TaiwanIdentifiers`

五種證號都從 `TaiwanIdentifiers` 取得，每一種都能驗證，也能產生測試用的號碼。

```csharp
using TaiwanUtilities;

// 身分證字號
bool isNationalId = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y190290172"); // true

// 營利事業統一編號
bool isBan = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675"); // true

// 自然人憑證號碼
bool isCdc = TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AB12345678901234"); // true

// 電子發票手機條碼
bool isBarcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/2134567"); // true

// 電子發票捐贈碼
bool isDonateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("2134567"); // true
```

驗證只看號碼本身合不合規則（格式，以及有檢查碼的會驗檢查碼），不會查這個號碼是否真的存在。

身分證和統一編號各有一個多帶 `applyOldRules` 的版本：

```csharp
// 統一編號：2023 年起檢查碼由「可被 10 整除」放寬為「可被 5 整除」，預設用新規則
bool newRule = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("00000011");                      // true
bool oldRule = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("00000011", applyOldRules: true); // false

// 身分證：applyOldRules 為 true 時，也接受 2021 年以前核發的舊式統一證號（第二碼為 A 至 D）
```

### 產生測試用的號碼

```csharp
string fakeId = TaiwanIdentifiers.NationalIdentificationCardNumber.Generate();
string fakeBan = TaiwanIdentifiers.UnifiedBusinessNumber.Generate();

// 傳入固定種子的 Random，每次執行得到相同的序列
var random = new Random(42);
string first = TaiwanIdentifiers.UnifiedBusinessNumber.Generate(random);
string second = TaiwanIdentifiers.UnifiedBusinessNumber.Generate(random);
```

產生的號碼一定通過同一種證號的 `Validate`。號碼是隨機的，有可能剛好和真實存在的號碼相同，所以只適合當測試資料，不要拿去當成任何人的證號使用。

五種證號都繼承 `TaiwanIdentifier`，需要用同一段程式處理多種證號時可以用這個型別：

```csharp
TaiwanIdentifier identifier = TaiwanIdentifiers.UnifiedBusinessNumber;
bool valid = identifier.Validate(identifier.Generate()); // true
```

## 中文髒話 `ChineseProfanity`

偵測並遮蔽罵人的話與性相關的粗話，適合拿來做留言、暱稱這類使用者輸入的過濾。支援國語與閩南語用字（靠北、恁娘、拎北等）。

判斷時先把輸入正規化（簡體、全形、穿插的符號），再看這個字在句子裡怎麼用：同一個「操」，在「操場」是一般用字，在「操你」才是髒話。

```csharp
using TaiwanUtilities;

// 偵測
bool hit = ChineseProfanity.Contains("幹你娘都是說說的而已"); // true

// 刻意規避的寫法也抓得到
bool hit2 = ChineseProfanity.Contains("干你娘");     // true（簡體、同音字）
bool hit3 = ChineseProfanity.Contains("幹.你.娘");   // true（中間穿插符號）
bool hit4 = ChineseProfanity.Contains("靠你媽的北"); // true（詞中間插字）

// 遮蔽：長度不變，其餘文字原樣保留
string? circles = ChineseProfanity.Replace("幹你娘都是說說的而已");     // "○○○都是說說的而已"
string? masked = ChineseProfanity.Replace("幹你娘都是說說的而已", '*'); // "***都是說說的而已"

// 一般用字不會被當成髒話
bool safe1 = ChineseProfanity.Contains("今天在操場跑步三圈");   // false
bool safe2 = ChineseProfanity.Contains("程式寫這樣乾脆別寫了"); // false
bool safe3 = ChineseProfanity.Contains("幹部開會");             // false
```

### 嚴格與寬鬆

有些詞要看上下文才知道是不是在罵人，例如「母狗」可以是狗，「幹」可以是「做」。這種看不出來的情況交給 `ChineseProfanityMode` 決定：

| 模式 | 看不出來的時候 | 適合 |
|---|---|---|
| `Strict`（預設） | 當成髒話遮掉，寧可錯殺 | 不能漏的場合，例如公開顯示的留言 |
| `Lenient` | 放過，有證據才遮 | 誤遮的代價比漏掉高的場合，例如寵物、農業相關的內容 |

明確的髒話和明確的一般用法，兩種模式的結果相同。

```csharp
bool strict = ChineseProfanity.Contains("母狗趴下");                                // true
bool lenient = ChineseProfanity.Contains("母狗趴下", ChineseProfanityMode.Lenient); // false

// 有上下文可以判斷時，兩種模式都不會遮
bool pet = ChineseProfanity.Contains("我家母狗剛結紮"); // false
```

過濾全靠規則，會漏抓，也會誤判。在公開的論壇語料上以 `Strict` 模式量測：含不雅用語的句子抓到 99.2%；標為「非侮辱」的留言有 2.98% 被命中（其中一部分確實帶粗話，只是沒有在罵人）。量測方式與已知的限制寫在 [docs/PROFANITY_FALSE_POSITIVE_REVIEW.md](docs/PROFANITY_FALSE_POSITIVE_REVIEW.md)。

---

## 常見問題

### NuGet 上為什麼只有一個版本？

只保留最新版。每次發佈後，CI 會把舊版下架（unlist）：舊版不會出現在搜尋與版本清單，已經指定舊版號的專案仍可照常還原。舊版不再修正，遇到問題請先升到最新版。

### 內嵌的資料會不會過時？

只要資料來源的網址與格式不變，即使沒有人維護，資料也會持續更新：

- 辦公日曆表：GitHub Actions 每天向行政院人事行政總處（data.gov.tw，民國 106 年起）同步，有變動就自動發新版。
- 郵遞區號：每月 2 日下載中華郵政最新資料，內容有變動才重新產生並自動發新版。
- 發佈經過完整測試，並用 NuGet Trusted Publishing，不需要會過期的 API key。
- GitHub 會停用 60 天沒有活動的公開 repo 排程；每天的同步工作會重新啟用這兩個排程。

來源改版時同步會失敗，套件會停在最後一次成功的資料。郵遞區號資料的日期可由 `ZipCode.DataVersion` 取得；假日資料可在執行期用 `RocHolidayDataSet.UpdateAsync()` 自行更新。

## 文件

- [快速入門](docs/QUICKSTART.md)
- [地址與郵遞區號 API](docs/API.md)
- [測試用地址產生器 `PostalAddressGenerator`](docs/POSTAL_ADDRESS_GENERATOR_API.md)
- [從 2.x 升級到 3.0](docs/MIGRATION_3_0.md)
- [授權細節](docs/LICENSING.md)

## 授權

程式碼採 [MIT License](LICENSE)。內嵌資料依資料種類各有授權：郵遞區號資料依中華郵政股份有限公司「3+3 郵遞區號」公開授權聲明；辦公日曆表（國定假日）資料中，民國 106 年（2017）起的部分取自 data.gov.tw，採[政府資料開放授權條款第 1 版](https://data.gov.tw/license)（OGDL-Taiwan-1.0）；民國 87–105 年是本專案整理的歷史資料，不主張授權或來源。細節見 [docs/LICENSING.md](docs/LICENSING.md)。

## 感謝

- 郵遞區號資料：[中華郵政](https://www.post.gov.tw/)
- 國定假日資料（民國 106 年起）：[行政院人事行政總處](https://data.gov.tw/dataset/14718)
- 身分證驗證的原始版本：[enylin/taiwan-id-validator](https://github.com/enylin/taiwan-id-validator)（MIT 授權）

此儲存庫基於「取之於社群，回饋於社群」的愛與信念而存在 ❤️
