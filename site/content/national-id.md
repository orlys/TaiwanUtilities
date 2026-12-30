---
title: C# 身分證字號驗證：檢查碼算法與居留證號
description: 用 C# 驗證中華民國身分證字號與外來人口統一證號（居留證號），並逐步說明檢查碼怎麼算。同一個驗證器兩種都接受；傳 applyOldRules: true 時，也接受 2021 年以前核發、第二碼為 A 至 D 的舊式統一證號。英文字母須為大寫。
path: /national-id
order: 31
types: NationalIdentificationCardNumber
---
# 身分證字號與居留證號

`TaiwanIdentifiers.NationalIdentificationCardNumber.Validate` 檢查中華民國身分證字號與外來人口統一證號（居留證號）的格式與檢查碼，都正確時回傳 `true`。

## 怎麼用 C# 驗證身分證字號？ {#quick-start}

從 `TaiwanIdentifiers.NationalIdentificationCardNumber` 取得驗證器，呼叫 `Validate`。號碼是 10 碼、第 1 碼是大寫英文字母、第 2 碼是 1、2、8 或 9，而且檢查碼正確時回傳 `true`，其餘情況回傳 `false`，不會丟例外。同一個方法也接受外來人口的新式統一證號，也就是一般說的居留證號。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 驗證身分證字號
using TaiwanUtilities;

NationalIdentificationCardNumber nationalId = TaiwanIdentifiers.NationalIdentificationCardNumber;

bool valid = nationalId.Validate("Y190290172");      // true
bool resident = nationalId.Validate("A800000014");   // true（新式統一證號）
bool wrongCheck = nationalId.Validate("Y190290173"); // false（檢查碼不對）
bool lowercase = nationalId.Validate("y190290172");  // false（英文字母要大寫）
```

## 該用哪個方法？ {#api-overview}

身分證字號與統一證號共用一個驗證器 `NationalIdentificationCardNumber`。`Validate(string?)` 接受身分證字號與新式統一證號；多一個 `applyOldRules` 參數的 `Validate(string?, bool)` 傳 `true` 時，另外接受 2021 年以前核發的舊式統一證號。`Generate()` 只產生身分證字號，不產生統一證號。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 驗證身分證字號或新式統一證號 | [`NationalIdentificationCardNumber.Validate(string?)`](/api/taiwan-identifier#validate-string) | `bool` |
| 另外接受舊式統一證號 | [`NationalIdentificationCardNumber.Validate(string?, bool)`](/api/national-identification-card-number#validate-string-bool) | `bool` |
| 產生測試用的身分證字號 | [`NationalIdentificationCardNumber.Generate()`](/api/taiwan-identifier#generate) | `string` |
| 用固定種子的亂數產生 | [`NationalIdentificationCardNumber.Generate(Random)`](/api/taiwan-identifier#generate-random) | `string` |

五種證號共用的方法，以及產生測試號碼的使用原則，見[證號總覽](/identifiers#api-overview)。

## 身分證字號與居留證號的格式是什麼？ {#format}

兩種號碼都是 10 碼：第 1 碼是英文字母，第 2 碼是性別碼，最後一碼是檢查碼，其餘是數字。身分證字號的第 1 碼代表直轄市、縣（市）別，第 2 碼是 1 或 2；2021 年 1 月 2 日起核發的新式統一證號，第 1 碼比照國人的格式，第 2 碼是 8（男性）或 9（女性）。

| 號碼 | 第 2 碼 | `Validate(text)` | `Validate(text, applyOldRules: true)` |
|---|---|---|---|
| 身分證字號 | `1` 或 `2` | 接受 | 接受 |
| 新式統一證號（2021 年 1 月 2 日起核發） | `8` 或 `9` | 接受 | 接受 |
| 舊式統一證號（2021 年 1 月 1 日以前核發） | `A` 至 `D` | 不接受 | 接受 |

- 身分證字號的編碼規定在內政部的[國民身分證及戶口名簿格式內容製發相片影像檔建置管理辦法](https://glrs.moi.gov.tw/LawContent.aspx?id=FL047559)第 3 條。
- 新式統一證號每一碼的意義見內政部移民署的[新式統號的具體格式](https://www.immigration.gov.tw/5385/12162/238449/240415)；新舊統一證號的定義與換發，見移民署的[外來人口統一證號申請及換發送件須知](https://www.immigration.gov.tw/5385/7445/238440/238446/247454/cp_news)。

## 身分證檢查碼怎麼算？ {#checksum}

把第 1 碼的英文字母換成兩位數，整個號碼就成了 11 個數字。這 11 個數字依序乘上權重 1、9、8、7、6、5、4、3、2、1、1 再相加，總和能被 10 整除，號碼就正確；最後一碼檢查碼的作用，就是把總和補成 10 的倍數。以 `Y190290172` 為例：

:::checksum
1. 第 1 碼 `Y` 換成 `31`，號碼變成 11 個數字：`3 1 1 9 0 2 9 0 1 7 2`。
2. 依序乘上權重 `1 9 8 7 6 5 4 3 2 1 1`，得到 `3 9 8 63 0 10 36 0 2 7 2`。
3. 全部相加：`3 + 9 + 8 + 63 + 0 + 10 + 36 + 0 + 2 + 7 + 2 = 140`。
4. 140 能被 10 整除，所以 `Y190290172` 的檢查碼正確。
:::

英文字母對應的數字不完全照字母順序：

| 英文字母 | 對應的數字 |
|---|---|
| `A` 至 `H` | 10 至 17 |
| `J` 至 `N` | 18 至 22 |
| `P` 至 `V` | 23 至 29 |
| `X`、`Y`、`W`、`Z`、`I`、`O` | 依序為 30、31、32、33、34、35 |

舊式統一證號的第 2 碼也是英文字母，套件取它對應數字的個位數：`A` 是 0、`B` 是 1、`C` 是 2、`D` 是 3，其餘算法相同。新式統一證號的第 2 碼本來就是數字，算法和身分證字號完全一樣。

## 居留證號怎麼驗證？ {#resident-certificate}

外來人口統一證號（居留證號）由內政部移民署核發，`Validate` 預設接受 2021 年 1 月 2 日起核發的新式統一證號。2021 年以前核發的舊式統一證號是 2 個英文字母加 8 個數字，要傳 `applyOldRules: true` 才接受；移民署公告舊式統一證號可以用到 2030 年 12 月 31 日。

```csharp 新式與舊式統一證號
NationalIdentificationCardNumber nationalId = TaiwanIdentifiers.NationalIdentificationCardNumber;

bool newFormat = nationalId.Validate("A800000014");                          // true
bool oldFormat = nationalId.Validate("AA00000009");                          // false
bool oldAccepted = nationalId.Validate("AA00000009", applyOldRules: true);   // true
bool stillAccepted = nationalId.Validate("Y190290172", applyOldRules: true); // true
```

`applyOldRules: true` 只是多接受一種格式，身分證字號與新式統一證號照樣通過。

## 要注意 {#pitfalls}

身分證字號驗證的問題，多半出在大小寫、舊式統一證號與測試資料。英文字母必須是大寫；不傳 `applyOldRules` 時，舊式統一證號會驗證失敗；`Generate()` 只產生身分證字號，測不到居留證號的情況。前後空白與換行的處理，和其他證號相同。

- **使用者輸入小寫字母**：`Validate("y190290172")` 回傳 `false`，雖然號碼本身是對的。驗證前先用 `ToUpperInvariant()` 轉成大寫。自然人憑證號碼與手機條碼不分大小寫，只有身分證要求大寫。
- **不傳 `applyOldRules`**：持舊式統一證號的外來人口，例如 `AA00000009`，會被當成號碼錯誤，但舊號在停用前都還有效，停用日見[居留證號怎麼驗證](/national-id#resident-certificate)。收外來人口號碼的表單傳 `applyOldRules: true`；身分證字號與新式統一證號照樣通過，所以可以一律傳 `true`。
- **用 `Generate()` 測居留證號的流程**：它只產生第 2 碼是 1 或 2 的身分證字號，測不到統一證號的分支。居留證號的測試資料自己準備固定值，例如新式的 `A800000014`、舊式的 `AA00000009`。
- **前後空白與換行**：複製貼上帶進來的空白會讓驗證失敗，先 `Trim()`；其他輸入處理見[驗證會檢查什麼](/identifiers#what-is-checked)。

## 跟其他做法比較 {#comparison}

驗證身分證字號，常見的做法還有只用正規表示式、自己寫檢查碼、只處理身分證的套件，以及內政部戶政司的查詢網頁。前三種只看號碼本身；戶政司的網頁能查一張身分證的領補換資料，但要人工逐筆輸入證件上的資料。

- **只用正規表示式 `^[A-Z][12][0-9]{8}$`**：只檢查格式，檢查碼錯的 `Y190290173` 也會通過；第 2 碼只寫 1 或 2 時，新式統一證號 `A800000014` 反而不通過。
- **自己寫檢查碼**：算法不長，但字母對照表不照字母順序（`X`、`Y`、`W`、`Z`、`I`、`O` 排在最後），容易抄錯，新式與舊式統一證號也要另外處理。
- **只處理身分證的套件**：NuGet 上有這類套件。採用前確認它是否接受 2021 年起的新式統一證號，以及能不能接受舊式統一證號。
- **內政部戶政司的[國民身分證領補換資料查詢作業](https://www.ris.gov.tw/apply-idCard/app/idcard/IDCardReissue/main)**：官方網頁，可以查一張身分證的領補換資料。要輸入身分證字號、發證日期，以及發證地點或領補換類別，再加上圖形驗證碼；資料從 2005 年 12 月 21 日起，同一天輸入錯誤 2 次就不能再查。適合人工核對證件，不適合從程式批次呼叫。
- **TaiwanUtilities 的 `NationalIdentificationCardNumber`**：離線、可以大量驗證，同時接受身分證字號與新舊式統一證號。只看格式與檢查碼，不確認號碼屬於誰，也不知道證件是否仍然有效。

## 還有哪些相關功能？ {#related}

其他四種證號的驗證也在 `TaiwanIdentifiers`，用法和身分證相同：統一編號有 2023 年起可被 5 整除的新規則，自然人憑證號碼、手機條碼與捐贈碼只檢查格式。五種證號的對照表與產生測試號碼的原則，集中在證號總覽頁。

:::cards
- [台灣證號驗證](/identifiers) 五種證號的用途、屬性名稱與驗證規則，以及產生測試號碼的原則。 `TaiwanIdentifiers`
- [統一編號驗證](/business-number) 2023 年起可被 5 整除的新規則與檢查碼算法。 `UnifiedBusinessNumber`
- [手機條碼與捐贈碼](/einvoice) 電子發票載具與捐贈碼的格式，以及到哪裡確認號碼存在。 `ElectronicInvoiceMobileBarCode` `ElectronicInvoiceDonateCode`
:::
