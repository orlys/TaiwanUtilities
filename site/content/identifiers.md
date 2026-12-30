---
title: C# 台灣證號驗證：身分證、統編、自然人憑證號碼
description: 用 C# 驗證台灣五種證號：身分證字號與居留證號、營利事業統一編號、自然人憑證號碼、電子發票手機條碼與捐贈碼。五種都從 TaiwanIdentifiers 取得，用法相同，也能產生測試用的號碼；驗證只看格式與檢查碼，不查號碼是否真的存在。
path: /identifiers
order: 30
nav: 證號
types: TaiwanIdentifiers, TaiwanIdentifier, CitizenDigitalCertificateNumber
---
# 台灣證號驗證

`TaiwanIdentifiers` 提供台灣五種證號的驗證器，每一種都能用 `Validate` 檢查號碼的格式與檢查碼，也能用 `Generate` 產生測試用的號碼。

## 怎麼用 C# 驗證台灣的證號？ {#quick-start}

從 NuGet 安裝 TaiwanUtilities，從 `TaiwanIdentifiers` 取出要用的證號，再呼叫 `Validate`。號碼符合規則時回傳 `true`；不符合、`null` 或空白時回傳 `false`，不會丟例外。五種證號的用法相同，差別只在屬性名稱；所有型別都在 `TaiwanUtilities` 命名空間，不需要初始化。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 驗證五種證號
using TaiwanUtilities;

// 身分證字號
bool nationalId = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y190290172"); // true

// 營利事業統一編號
bool businessNumber = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675"); // true

// 自然人憑證號碼
bool certificate = TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AB12345678901234"); // true

// 電子發票手機條碼
bool barcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/2134567"); // true

// 電子發票捐贈碼
bool donateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("2134567"); // true
```

## 可以驗證哪五種證號？ {#overview}

`TaiwanIdentifiers` 有五個靜態屬性，各對應一種證號。身分證字號與統一編號有檢查碼，`Validate` 會驗算；自然人憑證號碼、手機條碼與捐贈碼沒有檢查碼，只檢查長度與每一碼的字元。下表列出各自的用途、屬性名稱與驗證規則，細節在各自的說明頁。

| 證號 | 用途 | `TaiwanIdentifiers` 的屬性 | 驗證規則 | 說明 |
|---|---|---|---|---|
| 身分證字號、居留證號 | 國民與外來人口的識別號碼 | `NationalIdentificationCardNumber` | 10 碼，大寫英文字母開頭，驗檢查碼 | [身分證字號與居留證號](/national-id) |
| 營利事業統一編號 | 營利事業與扣繳單位的編號 | `UnifiedBusinessNumber` | 8 個數字，驗檢查碼，2023 年起可被 5 整除 | [統一編號驗證](/business-number) |
| 自然人憑證號碼 | 自然人憑證，也是電子發票的共通性載具 | `CitizenDigitalCertificateNumber` | 2 個英文字母加 14 個數字，沒有檢查碼 | [本頁](/identifiers#citizen-digital-certificate) |
| 電子發票手機條碼 | 消費者儲存雲端發票的共通性載具 | `ElectronicInvoiceMobileBarCode` | `/` 加 7 個數字、英文字母或 `.` `-` `+`，沒有檢查碼 | [手機條碼與捐贈碼](/einvoice) |
| 電子發票捐贈碼 | 把發票捐給受捐贈機關或團體 | `ElectronicInvoiceDonateCode` | 3 至 7 個數字，沒有檢查碼 | [手機條碼與捐贈碼](/einvoice) |

## 該用哪個方法？ {#api-overview}

五種證號的型別都繼承抽象類別 `TaiwanIdentifier`，共用 `Validate` 與 `Generate` 兩組方法。身分證與統一編號另有多一個 `applyOldRules` 參數的 `Validate`，用來接受舊式統一證號，或改用統一編號的舊規則。驗證器都從 `TaiwanIdentifiers` 取得，組件外無法自己建立或繼承。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 驗證號碼 | [`TaiwanIdentifier.Validate(string?)`](/api/taiwan-identifier#validate-string) | `bool` |
| 驗證身分證，也接受舊式統一證號 | [`NationalIdentificationCardNumber.Validate(string?, bool)`](/api/national-identification-card-number#validate-string-bool) | `bool` |
| 用舊規則（可被 10 整除）驗證統一編號 | [`UnifiedBusinessNumber.Validate(string?, bool)`](/api/unified-business-number#validate-string-bool) | `bool` |
| 產生測試用的號碼 | [`TaiwanIdentifier.Generate()`](/api/taiwan-identifier#generate) | `string` |
| 用固定種子的亂數產生，可以重現 | [`TaiwanIdentifier.Generate(Random)`](/api/taiwan-identifier#generate-random) | `string` |

要用同一段程式處理多種證號時，把驗證器存成 `TaiwanIdentifier`，例如依表單欄位挑選驗證器：

```csharp 依欄位挑選驗證器
Dictionary<string, TaiwanIdentifier> validators = new()
{
    ["nationalId"] = TaiwanIdentifiers.NationalIdentificationCardNumber,
    ["businessNumber"] = TaiwanIdentifiers.UnifiedBusinessNumber,
};

bool valid = validators["businessNumber"].Validate("12345675"); // true
```

透過 `TaiwanIdentifier` 呼叫的 `Validate` 用各證號的預設規則：身分證不接受舊式統一證號，統一編號用新規則。要指定 `applyOldRules`，變數的型別必須是 `NationalIdentificationCardNumber` 或 `UnifiedBusinessNumber`。

## 驗證會檢查什麼？ {#what-is-checked}

`Validate` 只看號碼本身：長度、每一碼能出現的字元，以及身分證字號與統一編號的檢查碼。它不會查號碼是否真的核發過、屬於誰或是否仍然有效，也不連網，所以回傳 `true` 只代表號碼符合規則。要確認號碼存在，得查政府機關的服務，見[跟其他做法比較](/identifiers#comparison)。

輸入不會先去掉空白或轉成半形，英文字母大小寫的處理則依證號而定：

- 前後的空白與換行不會自動去掉：`" Y190290172"` 與結尾多一個 `\n` 的號碼都回傳 `false`。
- 全形數字不算數字：`Y19029017２` 回傳 `false`。
- `null`、空字串與只有空白的字串回傳 `false`，不丟例外。
- 身分證字號的英文字母必須大寫，`y190290172` 回傳 `false`；自然人憑證號碼與手機條碼不分大小寫，`ab12345678901234` 與 `/ab12345` 都回傳 `true`。

## 自然人憑證號碼怎麼驗證？ {#citizen-digital-certificate}

自然人憑證號碼是 2 個英文字母加 14 個數字，共 16 碼，沒有檢查碼，所以 `TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate` 只檢查長度與字元。英文字母不分大小寫；字母的位置出現數字、數字的位置出現字母，或長度不是 16 碼，都回傳 `false`。

```csharp 驗證自然人憑證號碼
CitizenDigitalCertificateNumber certificate = TaiwanIdentifiers.CitizenDigitalCertificateNumber;

bool valid = certificate.Validate("AB12345678901234");      // true
bool lowercase = certificate.Validate("ab12345678901234");  // true
bool tooShort = certificate.Validate("AB1234567890123");    // false（數字只有 13 個）
bool digitFirst = certificate.Validate("A112345678901234"); // false（第 2 碼要是英文字母）
```

它只檢查號碼的寫法，不讀取 IC 卡，也不檢查憑證是否有效。

## 怎麼產生測試用的號碼？ {#generate}

每種證號都有 `Generate()`，隨機產生一個一定能通過同一種證號 `Validate` 的號碼，可以當單元測試的假資料。號碼是隨機的，有可能剛好和真實存在的號碼相同，所以只能用在測試，不能當成任何人或任何公司的號碼使用。

```csharp 產生測試用的號碼
string fakeId = TaiwanIdentifiers.NationalIdentificationCardNumber.Generate();
bool valid = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(fakeId); // true

// 傳入固定種子的 Random，每次執行都得到同一個號碼
string first = TaiwanIdentifiers.UnifiedBusinessNumber.Generate(new Random(42));
string again = TaiwanIdentifiers.UnifiedBusinessNumber.Generate(new Random(42));
// first 與 again 相同
```

各證號產生的號碼長什麼樣子，例如身分證只產生身分證字號、統一編號產生新舊規則都能通過的號碼，寫在各自的說明頁。

## 要注意 {#pitfalls}

證號驗證最常出錯的地方，是把使用者的輸入直接丟進 `Validate`，或把通過驗證當成號碼真的存在。輸入要先去掉前後空白；通過驗證只代表格式與檢查碼正確；`Generate()` 的號碼只能當測試資料；要用舊規則時，不能透過 `TaiwanIdentifier` 呼叫。

- **沒有先去掉前後空白**：從別處複製來的號碼可能帶著空白或換行，`Validate(" Y190290172")` 回傳 `false`，使用者會以為自己的號碼錯了。驗證前先 `Trim()`；全形數字用 `Normalize(NormalizationForm.FormKC)` 轉成半形，`"Y19029017２"` 轉完就能通過。
- **把通過驗證當成號碼存在**：格式與檢查碼都對的假號碼一樣回傳 `true`，例如 `Generate()` 產生的號碼。需要確認號碼存在、屬於某人或某家公司時，改查政府機關的服務，見[跟其他做法比較](/identifiers#comparison)。
- **把 `Generate()` 的號碼當成正式資料**：產生的號碼可能剛好屬於真實的人或公司，寫進正式資料或公開的畫面，就可能用到別人的號碼。只在測試裡使用。
- **透過 `TaiwanIdentifier` 驗證舊式號碼**：基底型別只有預設規則的 `Validate(string?)`，舊式統一證號 `AA00000009` 會回傳 `false`。需要舊規則時呼叫 `TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(text, applyOldRules: true)`。

## 跟其他做法比較 {#comparison}

驗證台灣證號，除了本套件，還可以只用正規表示式、自己寫檢查碼、用只處理單一證號的套件，或查政府機關的服務。前三種跟本套件一樣只看號碼本身；只有政府機關的服務能回答號碼是否真的存在，但要逐筆查詢、下載資料或另外申請。

- **只用正規表示式**：寫起來最快，但只檢查格式，身分證與統一編號的檢查碼錯了也會通過。例子見[身分證](/national-id#comparison)與[統一編號](/business-number#comparison)的比較段落。
- **自己寫檢查碼**：不必多一個相依套件。但身分證英文字母的對照順序不規則，統一編號改成可被 5 整除、第 7 碼是 7 的特殊情況也要自己處理；規則改變以前寫的程式用的是可被 10 整除的舊規則。
- **只處理單一證號的套件**：NuGet 上有只驗證身分證或統一編號的套件，只需要一種證號時也是選擇。採用前確認它的統一編號是否已改成可被 5 整除，身分證是否接受新式統一證號。
- **政府機關的服務**：能確認號碼的狀態，但各有條件。身分證的領補換資料要到內政部戶政司的網頁逐筆查詢；統一編號可以比對財政部的稅籍登記資料；手機條碼與捐贈碼要呼叫財政部電子發票整合服務平台的 API，須先申請。細節見[身分證](/national-id#comparison)、[統一編號](/business-number#comparison)與[手機條碼與捐贈碼](/einvoice#comparison)的比較段落。
- **TaiwanUtilities 的 `TaiwanIdentifiers`**：五種證號同一套用法，離線執行；統一編號用新規則並處理第 7 碼是 7 的情況，身分證同時接受居留證號，也能產生測試用的號碼。只看號碼本身，不確認號碼是否存在。

## 還有哪些相關功能？ {#related}

自然人憑證號碼以外的四種證號分在三個專頁，手機條碼與捐贈碼共用一頁。身分證頁有檢查碼的逐步算法，以及新式與舊式統一證號怎麼驗證；統一編號頁有 2023 年的新規則與第 7 碼是 7 的算法；手機條碼與捐贈碼頁有格式規則，以及到哪裡確認號碼存在。

:::cards
- [身分證字號與居留證號](/national-id) 檢查碼的逐步算法，新式與舊式統一證號怎麼驗證。 `NationalIdentificationCardNumber`
- [統一編號驗證](/business-number) 2023 年起可被 5 整除的新規則與檢查碼算法。 `UnifiedBusinessNumber`
- [手機條碼與捐贈碼](/einvoice) 電子發票載具與捐贈碼的格式，以及到哪裡確認號碼存在。 `ElectronicInvoiceMobileBarCode` `ElectronicInvoiceDonateCode`
:::
