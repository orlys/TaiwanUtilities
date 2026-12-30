---
title: TaiwanUtilities 常見問題：版本、離線、授權與資料更新
description: TaiwanUtilities 的常見問題：支援哪些 .NET 版本、執行期會不會讀檔或連網、能不能商用、郵遞區號與假日資料從哪裡來、多久更新一次、NuGet 為什麼只有一個版本、地址查不到怎麼辦，以及從 2.x 升級到 3.0 要改什麼。
path: /faq
order: 90
nav: 常見問題
---
# 常見問題

關於 TaiwanUtilities 的版本支援、離線使用、授權、資料來源與更新，以及從 2.x 升級的問題。

## 支援哪些 .NET 版本？ {#dotnet-versions}

TaiwanUtilities 支援 Microsoft 仍在支援期內的每一個 .NET LTS 版本，另外加上 .NET Standard 2.0 與 .NET Framework 4.7.2。套件每個月對照一次 Microsoft 的支援清單，新的 LTS 版本會自動加入，已結束支援的版本會自動移除，不需要等人手動更新。

現行的目標框架列在 [NuGet 頁面](https://www.nuget.org/packages/TaiwanUtilities)。LTS 版本的組件沒有執行期的第三方相依；.NET Standard 2.0 與 .NET Framework 4.7.2 會帶入 System.Text.Json、Microsoft.Bcl.TimeProvider、System.Collections.Immutable、Microsoft.Bcl.HashCode 等相容套件，.NET Framework 4.7.2 另外帶入 Lib.Harmony 與 System.Net.Http。

其他版本由 NuGet 挑最接近的組件：比目前 LTS 更新的非 LTS 版本（例如 .NET 11）用最新 LTS 的組件；已結束支援的版本（例如 .NET 8、.NET 9、.NET 6）用 .NET Standard 2.0 的組件。

- `IParsable<T>` 這類泛型解析介面只有 LTS 版本的組件才有；拿到 .NET Standard 2.0 組件的專案（含已結束支援的 .NET 8、.NET 9）請直接呼叫 `Parse`、`TryParse`。
- .NET Framework 4.7.2 會修補 `JavaScriptSerializer`：套件相依 Lib.Harmony，組件載入時修補整個行程內的 `System.Web.Script.Serialization.JavaScriptSerializer`，讓它把 `ChineseNumeric`、`RocDateTime`、`PostalAddress` 序列化成字串。其他型別的序列化結果不變，其他框架也沒有這項修補。

## 執行期會讀檔或連網嗎？ {#offline}

不會。郵遞區號、地址英譯、國定假日與髒話詞庫都編在組件裡，查詢、驗證、解析與格式化都不讀檔、不連網，也不需要初始化，離線環境裡同樣能用。唯一的例外是使用者主動呼叫 `RocHolidayDataSet` 的更新方法，自己決定要不要讀取新的假日資料。

- `RocHolidayDataSet.UpdateAsync()` 會連網：先抓本專案 GitHub Release 上的假日檔，今年或明年還缺資料時，再向政府資料開放平臺補抓。連不上或回應錯誤時丟 `HttpRequestException`；失敗的來源不會動到資料，另一個來源下載到的年份仍會更新。
- `RocHolidayDataSet.UpdateFromAsync(path)` 讀取指定的 CSV 檔，`UpdateFromStreamAsync(stream)` 讀取傳入的串流。

更新後的資料只存在記憶體，整個行程共用；`RocHolidayDataSet.Reload()` 會丟掉執行期的變更，回到套件內嵌的資料。

## 可以商用嗎？ {#commercial-use}

可以，但程式碼與資料的授權要分開看。程式碼採 MIT License，保留著作權與授權聲明即可商用、修改，也不必公開原始碼；民國 106 年起的辦公日曆表採政府資料開放授權條款第 1 版（OGDL-Taiwan-1.0），允許商用但要標示來源；郵遞區號資料依中華郵政「3+3 郵遞區號」公開授權聲明，無償、非專屬，但附有條件。

郵遞區號聲明的條件是：不得違反中華郵政的相關軟體使用條款與各國法律，也不得侵害中華郵政或第三人的合法權益。聲明沒有寫的事，本專案不代為認定，商用前請自行閱讀聲明全文。

- OGDL-Taiwan-1.0 全文：[政府資料開放授權條款](https://data.gov.tw/license)
- 完整說明與建議的來源標示寫法：GitHub 上的 [docs/LICENSING.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/LICENSING.md)

## 資料從哪裡來？ {#data-sources}

郵遞區號與地址資料來自中華郵政官網下載專區的「3+3郵遞區號應用系統」安裝檔。國定假日民國 106 年起來自行政院人事行政總處在政府資料開放平臺發布的辦公日曆表，民國 87 到 105 年是本專案整理的歷史資料。兩者都轉成程式碼編進套件，執行期不需要再下載。

- 郵遞區號：只讀安裝檔裡的投遞規則、村里名稱與英文名稱、村里別名、路名錯字對照四個表，其他表不讀取。來源是[中華郵政下載專區](https://www.post.gov.tw/post/internet/Download/all_list.jsp?ID=2201)。
- 中華郵政已停止在政府資料開放平臺提供 3+3 郵遞區號資料，所以本專案不使用那裡的郵遞區號資料集。
- 辦公日曆表：[政府資料開放平臺的辦公日曆表資料集](https://data.gov.tw/dataset/14718)。

內嵌資料多久更新一次，見[內嵌的資料會不會過時](/faq#data-freshness)。

## NuGet 上為什麼只有一個版本？ {#single-version}

因為每次發佈後，CI 會把舊版下架（unlist），nuget.org 上只列出最新版。下架的舊版不會出現在搜尋結果與版本清單，但已經指定舊版號的專案仍可照常還原。舊版不再修正，遇到問題請先升到最新版。

版號的最後一段是發佈當天的台北日期加上兩位數序號，例如 `3.0.2026123000`。程式碼、內嵌資料或 README 一有變動就自動發佈，所以同一天可能有好幾版。本網站描述的是最新版。

## 內嵌的資料會不會過時？ {#data-freshness}

只要資料來源的網址與格式不變，即使沒有人維護，資料也會持續更新。辦公日曆表每天由 GitHub Actions 向行政院人事行政總處同步，郵遞區號每月 2 日檢查中華郵政的資料，內容有變動才重新產生並發佈新版，升到最新版就有最新的資料。

- 辦公日曆表：每天同步，有變動就自動發新版。
- 郵遞區號：每月 2 日檢查，資料有變動才自動發新版；只改了產生日期的不發。
- 發佈用 NuGet Trusted Publishing，不需要會過期的 API key。
- GitHub 會停用 60 天沒有活動的公開 repo 排程；每天的同步工作會重新啟用這兩個排程。

來源改版時同步會失敗，套件會停在最後一次成功的資料。程式裡可以這樣查目前內嵌的資料：

```csharp 查內嵌資料的版本
string zipVersion = ZipCode.DataVersion.Version;  // 郵遞區號資料的產生日期，格式 yyyy-MM-dd
int lastYear = RocHolidayDataSet.EmbeddedMaxYear; // 內嵌假日資料涵蓋的最後一年（西元）
```

不想等新版的話，假日資料可以在執行期用 `RocHolidayDataSet.UpdateAsync()` 自行更新，這個方法會連網，見[執行期會讀檔或連網嗎](/faq#offline)。

## 地址查不到怎麼辦？ {#address-not-found}

`ZipCode.Find` 查不到時回傳 `ZipCodeNotFoundResult`，不會丟例外。想知道原因就改用 `ZipCode.ValidateAddress`，它的 `FailureReason` 會說明是找不到行政區、路名，還是門牌不在投遞範圍內；想讓使用者挑選，就用 `ZipCode.GetSuggestions` 列出候選地址與郵遞區號。

```csharp 查不到時找原因與候選地址
using TaiwanUtilities;

ZipCodeResult result = ZipCode.Find("臺北市信義區市府");
bool notFound = result is ZipCodeNotFoundResult; // true

PostalValidationResult check = ZipCode.ValidateAddress("臺北市信義區市府");
// check.FailureReason: PostalValidationFailureReason.RoadNotFound

IReadOnlyList<PostalAddressSuggestion> suggestions = ZipCode.GetSuggestions("臺北市信義區市府", maxResults: 5);
// suggestions[0].AddressText: "臺北市信義區市府路"
// suggestions[0].ZipCode: "110204"
```

「台」與「臺」、全形數字與標點不影響查詢；舊縣市名（例如臺北縣板橋市）與郵局資料收錄的路名錯字，也會先換成現行名稱再查，細節見[台灣地址解析](/address)。

## 從 2.x 升級要改什麼？ {#upgrade-from-2x}

3.0 重新整理了公開 API：五種證號改由 `TaiwanIdentifiers` 取得，`ZipCode.Find` 的結果改成查到與查不到兩種型別，另有部分型別與方法改名。舊名已經不存在，編譯時就會報錯；行為改變則不會報錯，要看升級指南。下表是最常遇到的幾項。

| 2.x | 3.0 |
|---|---|
| `NationalIdentificationCardNumber.Validate(...)` 等五個靜態類別 | `TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(...)` |
| `BusinessAdministrationNumber.Validate(...)` | `TaiwanIdentifiers.UnifiedBusinessNumber.Validate(...)` |
| `result.IsValid`、`result.ZipCode5` | `ZipCode.Find(text) is ZipCodeFoundResult found`，再讀 `found.ZipCode`（一律 6 碼） |
| `ZipCode.ToEnglishAddress(text)` | `PostalAddress.TryParse(text, out var a) ? a.ToEnglish() : null` |
| `ChineseProfanity.Censor(text)` | `ChineseProfanity.Contains(text)` |
| `date.IsHoliday` | `date.Holiday.IsHoliday` |
| `HolidayRole` | `RocHolidayRole` |

完整的改名對照、行為改變與型別改變，見 GitHub 上的升級指南 [docs/MIGRATION_3_0.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/MIGRATION_3_0.md)。
