---
title: C# 統一編號驗證（2023 起可被 5 整除）
description: 用 C# 驗證 8 碼的營利事業統一編號。財政部自 2023 年起把檢查碼規則從「可被 10 整除」放寬為「可被 5 整除」，TaiwanUtilities 預設用新規則，舊號碼同樣能通過；頁內逐步說明檢查碼怎麼算，以及第 7 碼是 7 的特殊情況。
path: /business-number
order: 32
types: UnifiedBusinessNumber
---
# 統一編號驗證

`TaiwanIdentifiers.UnifiedBusinessNumber.Validate` 檢查 8 碼營利事業統一編號的格式與檢查碼，預設採用財政部 2023 年起「可被 5 整除」的新規則。

## 怎麼用 C# 驗證統一編號？ {#quick-start}

從 `TaiwanIdentifiers.UnifiedBusinessNumber` 取得驗證器，呼叫 `Validate`。號碼是 8 個數字、檢查碼也符合規則時回傳 `true`，其餘情況回傳 `false`，不會丟例外。預設用 2023 年起可被 5 整除的新規則，依舊規則核發的號碼同樣能通過。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 驗證統一編號
using TaiwanUtilities;

UnifiedBusinessNumber businessNumber = TaiwanIdentifiers.UnifiedBusinessNumber;

bool valid = businessNumber.Validate("12345675");   // true
bool newRule = businessNumber.Validate("00000011"); // true（只符合新規則）
bool tooShort = businessNumber.Validate("1234567"); // false（只有 7 碼）
```

## 該用哪個方法？ {#api-overview}

統一編號只有一個驗證器 `UnifiedBusinessNumber`。只傳號碼的 `Validate(string?)` 用新規則；`Validate(string?, bool)` 的 `applyOldRules` 傳 `true` 時改用可被 10 整除的舊規則，只符合新規則的號碼會被拒絕。`Generate()` 產生的號碼總和可被 10 整除，新舊規則都能通過。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 用新規則驗證（可被 5 整除） | [`UnifiedBusinessNumber.Validate(string?)`](/api/taiwan-identifier#validate-string) | `bool` |
| 用舊規則驗證（可被 10 整除） | [`UnifiedBusinessNumber.Validate(string?, bool)`](/api/unified-business-number#validate-string-bool) | `bool` |
| 產生測試用的統一編號 | [`UnifiedBusinessNumber.Generate()`](/api/taiwan-identifier#generate) | `string` |
| 用固定種子的亂數產生 | [`UnifiedBusinessNumber.Generate(Random)`](/api/taiwan-identifier#generate-random) | `string` |

五種證號共用的方法，以及產生測試號碼的使用原則，見[證號總覽](/identifiers#api-overview)。

## 2023 年的統一編號新規則是什麼？ {#rule-2023}

財政部財政資訊中心在 2021 年 12 月公告，統一編號的空號預估在 2024 年用完，為了增加號碼、又和現有號碼相容，檢查邏輯由「可被 10 整除」改為「可被 5 整除」。公告請公私部門在 2023 年 3 月 31 日前改好檢核程式，2023 年 4 月以後再視舊號存量，逐步釋出新號碼。

公告與附件的計算範例：財政部財政資訊中心的[營利事業統一編號檢查碼邏輯修正說明](https://www.fia.gov.tw/singlehtml/3?cntId=c4d9cff38c8642ef8872774ee9987283)。

新規則是舊規則的放寬：總和能被 10 整除就一定能被 5 整除，所以舊號碼在新規則下照樣有效；總和只能被 5 整除的新號碼，在舊規則下會被拒絕。

```csharp 新規則與舊規則
UnifiedBusinessNumber businessNumber = TaiwanIdentifiers.UnifiedBusinessNumber;

bool newRule = businessNumber.Validate("00000011");                      // true
bool oldRule = businessNumber.Validate("00000011", applyOldRules: true); // false
bool both = businessNumber.Validate("12345675", applyOldRules: true);    // true
```

一般的驗證不需要 `applyOldRules`。它的用處是找出還沒改規則的舊系統會拒收的號碼，例如資料要轉給尚未更新的下游系統之前，先篩一次。

## 統一編號檢查碼怎麼算？ {#checksum}

8 個數字依序乘上權重 1、2、1、2、1、2、4、1，每個乘積的十位數與個位數相加後加總，總和能被 5 整除就有效，舊規則則要能被 10 整除。第 7 碼是 7 時，乘積 28 的兩位數相加得 10，這時總和加 1 後能整除也算有效。以 `12345675` 為例：

:::checksum
1. 8 個數字 `1 2 3 4 5 6 7 5` 依序乘上權重 `1 2 1 2 1 2 4 1`，得到 `1 4 3 8 5 12 28 5`。
2. 每個乘積的十位數與個位數相加：`12` 變成 `3`，`28` 變成 `10`，其餘不變，得到 `1 4 3 8 5 3 10 5`。
3. 加總：`1 + 4 + 3 + 8 + 5 + 3 + 10 + 5 = 39`，不能被 5 整除。
4. 第 7 碼是 7，再檢查 `39 + 1 = 40`：能被 5 整除，也能被 10 整除，所以 `12345675` 在新舊規則下都有效。
:::

財政部的說明寫法不同：28 的兩位數相加得 10 之後，再相加時取 1 或 0，總和分別是 30 與 29，其中一個能整除就有效。套件先用 10 算出 39，不能整除時再檢查 39 + 1；40 和 30 除以 5 或 10 的餘數相同，39 和 29 也一樣，所以兩種寫法的結果一致。

`00000011` 是只符合新規則的例子：第 7、8 碼的 1 分別乘上 4 與 1，總和是 5，能被 5 整除，不能被 10 整除。

## 要注意 {#pitfalls}

統一編號驗證最常見的問題，是沿用改規則以前的檢核程式，讓新核發的號碼輸入不進去。其他問題包括把 `applyOldRules: true` 當成比較嚴謹的選項，以及把統一編號存成數字，丟掉開頭的 0。前後空白與換行的處理，和其他證號相同。

- **沿用可被 10 整除的舊檢核程式**：依新規則核發、只符合新規則的號碼會被拒絕，例如 `00000011`，拿到新號碼的公司就填不進統一編號。改用只傳號碼的 `Validate(text)`，不傳 `applyOldRules`。
- **把 `applyOldRules: true` 當成比較嚴謹**：它不是更嚴格的檢查，而是已經被取代的舊規則，會拒絕新號碼。只有要模擬舊系統的行為時才傳 `true`。
- **把統一編號存成 `int` 或 `long`**：開頭的 0 會不見，`00000011` 變成 `11`，`Validate("11")` 回傳 `false`。統一編號一律存成字串。
- **前後空白與換行**：複製貼上帶進來的空白會讓驗證失敗，先 `Trim()`；其他輸入處理見[驗證會檢查什麼](/identifiers#what-is-checked)。

## 跟其他做法比較 {#comparison}

驗證統一編號，還可以只用正規表示式、自己寫檢查碼、用只處理統一編號的套件，或比對財政部的稅籍登記資料。前三種只看號碼本身；財政部的資料與 API 能確認號碼是否屬於營業中的營業人，但要下載整份資料，或另外申請帳號。

- **只用正規表示式 `^\d{8}$`**：任何 8 位數都會通過，例如檢查碼不對的 `12345678`；而且 .NET 的 `\d` 也比對全形數字，`１２３４５６７５` 一樣通過。
- **自己寫檢查碼**：網路上的範例程式不少，但規則改變以前寫的版本用可被 10 整除，會拒絕新號碼。第 7 碼是 7 的情況也要自己處理：`12345675` 的總和是 39，只看這個數字會誤判為無效。
- **只處理統一編號的套件**：NuGet 上有這類套件。採用前確認它已改成可被 5 整除，也處理了第 7 碼是 7 的情況。
- **財政部財政資訊中心的[全國營業(稅籍)登記資料集](https://data.gov.tw/dataset/9400)**：政府資料開放平臺上的官方資料，每天更新，有統一編號、營業人名稱、營業地址等欄位，可以確認號碼是否屬於營業中的營業人。只收營業中的資料，檔案也很大，要自己下載與比對。
- **財政部電子發票整合服務平台的營業人應用 API**：[API 規格](https://www.einvoice.nat.gov.tw/static/ptl/ein_upload/download/17.pdf)裡有「查詢統一編號是否為營業人」。要先向財政部財政資訊中心申請應用程式帳號（AppID）與金鑰，並開通固定 IP。
- **TaiwanUtilities 的 `UnifiedBusinessNumber`**：離線、可以大量驗證，預設用新規則，處理第 7 碼是 7 的情況，需要時可以切回舊規則。只看號碼本身，不確認公司存在或仍在營業。

## 還有哪些相關功能？ {#related}

統一編號以外的四種證號也在 `TaiwanIdentifiers`，用法相同：身分證字號與居留證號會驗檢查碼，自然人憑證號碼、手機條碼與捐贈碼只檢查格式。開立電子發票時常一起處理的手機條碼與捐贈碼，有自己的說明頁。

:::cards
- [台灣證號驗證](/identifiers) 五種證號的用途、屬性名稱與驗證規則，以及產生測試號碼的原則。 `TaiwanIdentifiers`
- [身分證字號與居留證號](/national-id) 檢查碼的逐步算法，新式與舊式統一證號怎麼驗證。 `NationalIdentificationCardNumber`
- [手機條碼與捐贈碼](/einvoice) 電子發票載具與捐贈碼的格式，以及到哪裡確認號碼存在。 `ElectronicInvoiceMobileBarCode` `ElectronicInvoiceDonateCode`
:::
