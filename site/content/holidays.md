---
title: C# 國定假日與辦公日曆表：查放假與補班
description: 用 C# 查台灣的國定假日、補假與補行上班日。內嵌資料從民國 87 年起，民國 106 年起取自行政院人事行政總處的辦公日曆表，CI 每天同步政府公告；不想等新版時，可以在執行期呼叫 RocHolidayDataSet.UpdateAsync() 自行更新。
path: /holidays
order: 41
types: RocHoliday, RocHolidayDataSet, RocHolidayRole
---
# 國定假日與補班日

`RocDateTime.Holiday` 回傳 `RocHoliday`：`IsHoliday` 表示當天是否放假，`Description` 寫出原因，例如「國慶日」「補假」或「補行上班」。

## 怎麼用 C# 判斷某一天是不是國定假日？ {#quick-start}

從 NuGet 安裝 TaiwanUtilities，建立那一天的 `RocDateTime`，讀它的 `Holiday` 屬性。回傳的 `RocHoliday` 裡，`IsHoliday` 表示是否放假，`Description` 是原因，`Role` 是適用對象。資料編在套件裡，查詢時不連網，不需要初始化，週末、補假與補行上班都已經算進去。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 查國定假日
using TaiwanUtilities;

RocHoliday nationalDay = new RocDateTime(114, 10, 10).Holiday;
// nationalDay.IsHoliday: true
// nationalDay.Description: "國慶日"

RocDateTime friday = new DateTime(2025, 10, 24);
RocHoliday bridge = friday.Holiday;
// bridge.IsHoliday: true
// bridge.Description: "補假"

RocHoliday saturday = new RocDateTime(114, 2, 8).Holiday;
// saturday.IsHoliday: false
// saturday.Description: "補行上班"
```

## 該用哪個型別與方法？ {#api-overview}

查詢只需要 `RocDateTime.Holiday`，它回傳不可變的 `RocHoliday`。資料的管理集中在靜態類別 `RocHolidayDataSet`：查內嵌資料涵蓋的年份、手動增刪某一天、在執行期更新資料。`RocHolidayDataSet` 的年份參數一律是西元年，所有公開方法都可以從多個執行緒同時呼叫。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 查某一天的假日資訊 | [`RocDateTime.Holiday`](/api/roc-date-time#holiday) | `RocHoliday` |
| 當天是否放假 | [`RocHoliday.IsHoliday`](/api/roc-holiday#is-holiday) | `bool` |
| 放假或上班的原因 | [`RocHoliday.Description`](/api/roc-holiday#description) | `string` |
| 適用對象 | [`RocHoliday.Role`](/api/roc-holiday#role) | `RocHolidayRole` |
| 內嵌資料涵蓋的第一年與最後一年（西元） | [`RocHolidayDataSet.EmbeddedMinYear`](/api/roc-holiday-data-set#embedded-min-year)、[`RocHolidayDataSet.EmbeddedMaxYear`](/api/roc-holiday-data-set#embedded-max-year) | `int` |
| 某一年有沒有資料 | [`RocHolidayDataSet.ContainsYear(int)`](/api/roc-holiday-data-set#contains-year-int) | `bool` |
| 加入或覆寫某一天 | [`RocHolidayDataSet.Add(RocDateTime, RocHoliday)`](/api/roc-holiday-data-set#add-roc-date-time-roc-holiday) | `void` |
| 把某一天標成不放假 | [`RocHolidayDataSet.Remove(RocDateTime)`](/api/roc-holiday-data-set#remove-roc-date-time) | `bool` |
| 從網路更新資料 | [`RocHolidayDataSet.UpdateAsync(CancellationToken)`](/api/roc-holiday-data-set#update-async-cancellation-token) | `Task` |
| 從 CSV 檔或串流更新資料 | [`RocHolidayDataSet.UpdateFromAsync(string, CancellationToken)`](/api/roc-holiday-data-set#update-from-async-string-cancellation-token)、[`RocHolidayDataSet.UpdateFromStreamAsync(Stream, CancellationToken)`](/api/roc-holiday-data-set#update-from-stream-async-stream-cancellation-token) | `Task` |
| 丟掉執行期的變更 | [`RocHolidayDataSet.Reload()`](/api/roc-holiday-data-set#reload) | `void` |

民國日期本身的解析與格式化，見[民國日期](/roc-date)。

## RocHoliday 的三個欄位代表什麼？ {#holiday-fields}

`IsHoliday` 是當天是否放假：國定假日、補假與週六、週日是 `true`，平日與補行上班的週六是 `false`。`Description` 是放假或上班的原因，取自辦公日曆表的備註，一般的週末與平日寫「週六」「週日」「工作日」。`Role` 是適用對象：全體放假是 `All`，只有部分對象放假時是 `Labor`、`Soldier` 等值，上班日是 `None`。

| 日期 | `IsHoliday` | `Role` | `Description` |
|---|---|---|---|
| 114 年 10 月 10 日（星期五） | `true` | `All` | `國慶日` |
| 114 年 10 月 24 日（星期五） | `true` | `All` | `補假` |
| 114 年 2 月 8 日（星期六） | `false` | `None` | `補行上班` |
| 114 年 9 月 3 日（星期三） | `true` | `Soldier` | `軍人節` |
| 113 年 5 月 1 日（星期三） | `true` | `Labor` | `勞動節` |
| 114 年 5 月 1 日（星期四） | `true` | `All` | `勞動節` |
| 114 年 10 月 11 日（星期六） | `true` | `All` | `週六` |
| 114 年 10 月 15 日（星期三） | `false` | `None` | `工作日` |

`RocHolidayRole` 是旗標列舉：`Labor` 是勞工、`Soldier` 是軍人、`Teacher` 是教師，`All` 是三者的組合，`None` 表示不放假。勞動節在 113 年以前只有勞工放假，114 年起全體放假，資料裡的 `Role` 也跟著不同。

## 資料涵蓋哪些年份？查詢順序是什麼？ {#coverage}

內嵌資料從民國 87 年（西元 1998 年）起，到 `RocHolidayDataSet.EmbeddedMaxYear` 那一年為止；範圍外的日期若沒有手動加入或執行期更新的資料，回傳 `RocHoliday.None`，週末也一樣。查詢時依序看三層資料：手動增刪的、執行期更新的、套件內嵌的，前一層有那一天就不再往下找。

```csharp 資料涵蓋的年份
int firstYear = RocHolidayDataSet.EmbeddedMinYear;    // 1998（民國 87 年）
bool covered = RocHolidayDataSet.ContainsYear(1997);  // false

RocHoliday old = new RocDateTime(86, 10, 10).Holiday; // 民國 86 年的國慶日
// old.IsHoliday: false（沒有資料）
// old.Description: null
```

`RocHoliday.None` 的 `IsHoliday` 是 `false`、`Role` 是 `None`、`Description` 是 `null`。內嵌資料涵蓋到哪一年、多久更新，見常見問題的[內嵌的資料會不會過時](/faq#data-freshness)。

## 怎麼手動加假日或更新資料？ {#update}

`RocHolidayDataSet.Add` 覆寫某一天，`Remove` 把某一天標成不放假；`UpdateAsync` 從網路抓最新的資料，`UpdateFromAsync` 與 `UpdateFromStreamAsync` 讀自己準備的 CSV。這些變更只存在記憶體，整個行程共用，重新啟動就消失；`Reload` 會丟掉全部變更，回到內嵌的資料。

```csharp 手動增刪與更新
// 加入公司自訂的假日，覆寫那一天原本的資料
RocHolidayDataSet.Add(
    new RocDateTime(114, 12, 24),
    new RocHoliday(true, RocHolidayRole.All, "公司創立紀念日"));

// 把某一天標成不放假
RocHolidayDataSet.Remove(new RocDateTime(114, 12, 24));

// 從網路更新：先抓本專案 GitHub Release 的假日檔，今年或明年還缺資料時，再向政府資料開放平臺補抓；
// 連不上時丟 HttpRequestException；失敗的來源不會動到資料，另一個來源下載到的年份仍會更新
await RocHolidayDataSet.UpdateAsync();

// 從自己的 CSV 檔或串流更新
await RocHolidayDataSet.UpdateFromAsync("holidays.csv");
await RocHolidayDataSet.UpdateFromStreamAsync(stream);

// 丟掉執行期的所有變更，回到套件內嵌的資料
RocHolidayDataSet.Reload();
```

三個更新方法讀到的年份，都會整年換掉之前更新的資料，`Add` 與 `Remove` 的變更則不受影響。CSV 的第一行是標題，之後每一行依序是日期（`yyyyMMdd`）、是否放假（`true` 或 `false`）、適用對象（`all`、`labor`、`soldier`、`teacher` 或 `none`）與說明，以逗號分隔，和本專案 `data/holidays/` 裡的檔案相同。`UpdateAsync` 是套件裡唯一會連網的方法，見常見問題的[執行期會讀檔或連網嗎](/faq#offline)。

## 辦公日曆表沒有哪些資訊？ {#limits}

辦公日曆表是行政院人事行政總處事先公告的全年行事曆，對象是政府行政機關。颱風等天然災害的停班停課，由各直轄市長、縣（市）長視情況決定發布，不在資料裡，那一天查到的仍是平常的結果。民間公司與學校的上班日，也不一定和行政機關相同。

- 停班停課由誰決定，規定在《天然災害停止上班及上課作業辦法》第 9 條，見[全國法規資料庫](https://law.moj.gov.tw/LawClass/LawAll.aspx?pcode=S0110022)。
- 只有部分對象放假的日子，用 `Role` 區分，見 [RocHoliday 的三個欄位](#holiday-fields)。

## 要注意 {#pitfalls}

使用假日資料時，問題多半出在只看 `IsHoliday`、查了沒有資料的年份，或以為執行期的更新一定成功、會保留下來。`RocHolidayDataSet` 的年份參數是西元年，`UpdateAsync` 連不上網路時丟 `HttpRequestException`，手動加入的假日則會影響整個行程。

- **只看 `IsHoliday`，不看 `Role`**：114 年 9 月 3 日軍人節的 `IsHoliday` 是 `true`，`Role` 卻是 `Soldier`，一般上班族照常上班。替勞工算上班日時，改判斷 `holiday.IsHoliday && holiday.Role.HasFlag(RocHolidayRole.Labor)`。
- **查沒有資料的年份**：沒有另外加入或更新資料時，民國 87 年以前，以及內嵌資料最後一年之後，每一天都回傳 `RocHoliday.None`，連週末的 `IsHoliday` 也是 `false`。查詢前先用 `RocHolidayDataSet.ContainsYear` 確認那一年有資料。
- **年份參數傳民國年**：`RocHolidayDataSet.ContainsYear(114)` 回傳 `false`，因為參數是西元年，要傳 `2025`。`EmbeddedMinYear` 與 `EmbeddedMaxYear` 也是西元年。
- **呼叫 `UpdateAsync` 卻沒有接住例外**：連不上網路、逾時、伺服器回應錯誤或回應的格式認不得時，`UpdateAsync` 丟 `HttpRequestException`；在程式啟動時呼叫又沒有 `try`/`catch`，離線環境就會啟動失敗。失敗的來源不會動到資料，另一個來源下載到的年份仍會更新，內嵌的資料也照常可用，接住例外記錄下來即可；需要的年份有沒有資料，再用 `ContainsYear` 確認。
- **把某個客戶或租戶的假日寫進 `Add`**：`Add` 與 `Remove` 改的是整個行程共用的資料，同一個行程裡所有的使用者都會看到。各自不同的假日存在自己的資料表，查 `Holiday` 之前先比對。
- **用 `IsHoliday` 判斷颱風假**：停班停課不在辦公日曆表裡，見[辦公日曆表沒有哪些資訊](#limits)。颱風天要另外接各縣市政府的停班停課公告。

## 跟其他做法比較 {#comparison}

判斷上班日，常見的做法還有只看星期六日、自己維護假日表、直接讀政府資料開放平臺的辦公日曆表，以及第三方的假日 API。差別在於補假與補行上班算不算得到、查詢時要不要連網，以及新一年的行事曆公告之後，由誰負責更新資料。

- **只看星期六日**：寫法最短，但 114 年 10 月 24 日（星期五）的補假與 114 年 2 月 8 日（星期六）的補行上班都會判斷錯，國定假日也完全沒算到。
- **自己維護假日表**：寫在程式或設定檔裡，內容自己掌握。每年行事曆公告後都要有人更新，漏了就會算錯。
- **直接讀政府資料開放平臺的辦公日曆表**：第一手資料，但平臺上只有民國 106 年起的檔案。要連網，每一年是不同的 CSV 檔，年中更新時會另外發布新檔，欄位也要自己解析。資料以行政機關為準，例如 113 年的檔案把勞動節與軍人節標成上班日，備註是空的。
- **第三方的假日 API**：不用自己維護資料，但查詢時要連網，也要評估服務能維持多久、資料從哪裡來。
- **TaiwanUtilities 的 `RocHoliday`**：離線查詢，資料從民國 87 年起，比政府資料開放平臺多了 87 到 105 年，補假、補行上班與適用對象都算進去，[每天由 CI 同步](/faq#data-freshness)。新公告的年份要升級套件或呼叫 `UpdateAsync` 才拿得到，也不含颱風假。

## 資料從哪裡來？ {#data-source}

民國 106 年起的假日資料，是行政院人事行政總處在政府資料開放平臺發布的「中華民國政府行政機關辦公日曆表」，依政府資料開放授權條款第 1 版（OGDL-Taiwan-1.0）使用，允許商用但要標示來源。民國 87 到 105 年是本專案整理的歷史辦公日曆資料，兩者都轉成程式碼編進套件。

- 資料集：[政府資料開放平臺的辦公日曆表資料集](https://data.gov.tw/dataset/14718)。
- 標示來源的建議寫法：GitHub 上的 [docs/LICENSING.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/LICENSING.md)。
- 授權條件：見常見問題的[可以商用嗎](/faq#commercial-use)。
- 更新頻率：見常見問題的[內嵌的資料會不會過時](/faq#data-freshness)。

## 還有哪些相關功能？ {#related}

假日查詢建立在 `RocDateTime` 上，民國日期的解析、格式化與時區處理寫在民國日期頁。資料多久更新、執行期什麼時候會連網、資料能不能商用，集中在常見問題頁。要把數字或金額寫成國字，見中文數字頁。

:::cards
- [民國日期](/roc-date) 民國日期的解析與格式化，和 DateTime 互轉，民前的日期也能用。 `RocDateTime`
- [中文數字與大寫金額](/chinese-numerals) 中文數字、大寫金額與 decimal 互轉，支票寫法到元整。 `ChineseNumeric` `ChineseCurrency`
- [常見問題](/faq#data-freshness) 資料多久更新、執行期會不會連網、能不能商用。
:::
