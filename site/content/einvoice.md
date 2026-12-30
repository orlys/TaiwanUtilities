---
title: C# 電子發票手機條碼與捐贈碼驗證
description: 用 C# 驗證電子發票的手機條碼（/ 加 7 碼）與捐贈碼（3 至 7 個數字）。兩者都沒有檢查碼，TaiwanUtilities 只驗證格式；條碼或捐贈碼是否真的存在，要呼叫財政部電子發票整合服務平台的 API 查詢，使用前須先申請帳號。
path: /einvoice
order: 33
types: ElectronicInvoiceMobileBarCode, ElectronicInvoiceDonateCode
---
# 手機條碼與捐贈碼

`TaiwanIdentifiers.ElectronicInvoiceMobileBarCode` 與 `TaiwanIdentifiers.ElectronicInvoiceDonateCode` 檢查電子發票手機條碼與捐贈碼的格式，在結帳或開立發票前擋下格式不對的號碼。

## 怎麼用 C# 驗證手機條碼與捐贈碼？ {#quick-start}

從 `TaiwanIdentifiers` 取出 `ElectronicInvoiceMobileBarCode` 或 `ElectronicInvoiceDonateCode`，呼叫 `Validate`。格式正確時回傳 `true`，否則回傳 `false`，不會丟例外。兩者都沒有檢查碼，只能確認格式；號碼是否真的存在，要透過財政部電子發票整合服務平台的 API 查詢，使用前須先申請帳號。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 驗證手機條碼與捐贈碼
using TaiwanUtilities;

bool barcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/2134567"); // true
bool donateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("2134567");  // true
```

## 該用哪個型別與方法？ {#api-overview}

手機條碼與捐贈碼各有一個驗證器，都從 `TaiwanIdentifiers` 取得，方法只有 `Validate` 與 `Generate` 兩組，沒有 `applyOldRules` 這類選項。`Generate()` 依格式隨機組成號碼，可能剛好和真實的條碼或捐贈碼相同，只能當測試資料，使用原則見[證號總覽](/identifiers#generate)。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 驗證手機條碼 | [`ElectronicInvoiceMobileBarCode.Validate(string?)`](/api/taiwan-identifier#validate-string) | `bool` |
| 驗證捐贈碼 | [`ElectronicInvoiceDonateCode.Validate(string?)`](/api/taiwan-identifier#validate-string) | `bool` |
| 產生測試用的手機條碼 | [`ElectronicInvoiceMobileBarCode.Generate()`](/api/taiwan-identifier#generate) | `string` |
| 產生測試用的捐贈碼 | [`ElectronicInvoiceDonateCode.Generate()`](/api/taiwan-identifier#generate) | `string` |

## 手機條碼的格式是什麼？ {#mobile-barcode}

手機條碼是電子發票的共通性載具，消費者在財政部電子發票整合服務平台申請，用來儲存雲端發票。套件檢查的格式是開頭一個 `/`，後面接 7 個字元，每個字元是數字、英文字母、`.`、`-` 或 `+`，共 8 碼；英文字母不分大小寫。

```csharp 手機條碼的格式
ElectronicInvoiceMobileBarCode barcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode;

bool valid = barcode.Validate("/AB.-+12");     // true
bool lowercase = barcode.Validate("/ab12345"); // true（不分大小寫）
bool noSlash = barcode.Validate("2134567");    // false（少了開頭的 /）
bool tooLong = barcode.Validate("/ABCD1234");  // false（斜線後有 8 碼）
bool symbol = barcode.Validate("/ABCD$12");    // false（不能有 $）
```

申請與使用的規定，見財政部財政資訊中心的[手機條碼申請、使用及相關注意事項](https://www.einvoice.nat.gov.tw/static/ptl/ein_upload/download/2142.pdf)。

## 捐贈碼的格式是什麼？ {#donate-code}

捐贈碼代表一個受捐贈機關或團體，消費者結帳時出示捐贈碼，就能把雲端發票捐出去。套件檢查的格式是 3 到 7 個數字，不能有英文字母或其他符號；財政部的電子發票資料交換規格，也把發票上的捐贈碼寫成 3 至 7 碼。

```csharp 捐贈碼的格式
ElectronicInvoiceDonateCode donateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode;

bool shortest = donateCode.Validate("123");     // true（3 碼）
bool longest = donateCode.Validate("2134567");  // true（7 碼）
bool tooShort = donateCode.Validate("00");      // false（只有 2 碼）
bool tooLong = donateCode.Validate("12345678"); // false（8 碼）
bool letters = donateCode.Validate("ab3456");   // false（不能有英文字母）
```

規格見財政部財政資訊中心的[電子發票資料交換標準訊息建置指引](https://www.einvoice.nat.gov.tw/static/ptl/ein_upload/download/5340.pdf)：「發票捐贈對象」欄位填受捐贈對象的統一編號，或完整的捐贈碼。

## 要注意 {#pitfalls}

手機條碼與捐贈碼只驗格式，最常見的誤會是把通過驗證當成號碼存在。另外要注意兩種號碼共用一個輸入框時怎麼分辨，以及手機條碼存檔前要統一大小寫。前後空白與換行的處理，和其他證號相同。

- **把通過驗證當成條碼存在**：沒有人申請過、但格式正確的條碼也回傳 `true`，打錯一碼而格式仍對時也一樣。需要確認存在時，呼叫平台的「手機條碼驗證」與「捐贈碼驗證」API，見[跟其他做法比較](/einvoice#comparison)。
- **同一個輸入框收兩種號碼，卻只用一種驗證器**：`ElectronicInvoiceDonateCode.Validate("/2134567")` 回傳 `false`，`ElectronicInvoiceMobileBarCode.Validate("2134567")` 也回傳 `false`。先看開頭有沒有 `/`：有就驗手機條碼，沒有再驗捐贈碼。
- **存檔前沒有統一大小寫**：`/ab12345` 與 `/AB12345` 都會通過，同一個條碼可能存成兩種寫法。驗證通過後，用 `ToUpperInvariant()` 轉成大寫再存。
- **前後空白與換行**：複製貼上帶進來的空白會讓驗證失敗，先 `Trim()`；其他輸入處理見[驗證會檢查什麼](/identifiers#what-is-checked)。

## 跟其他做法比較 {#comparison}

手機條碼與捐贈碼沒有檢查碼，離線能做的只有檢查格式，自己寫正規表示式或用本套件都一樣。要確認號碼真的存在，只能問財政部電子發票整合服務平台：它提供給營業人的 API 會回答條碼或捐贈碼是否存在，但要先申請帳號。

- **財政部電子發票整合服務平台的營業人應用 API**：[API 規格](https://www.einvoice.nat.gov.tw/static/ptl/ein_upload/download/17.pdf)裡的「手機條碼驗證」與「捐贈碼驗證」，依傳入的號碼回答是否存在於平台（`isExist` 為 `Y` 或 `N`），每次查一筆。要先向財政部財政資訊中心申請應用程式帳號（AppID）與金鑰，並開通固定 IP。
- **自己寫正規表示式**：能做到跟本套件相同的格式檢查。但 .NET 的 `$` 允許字串結尾多一個換行，`Regex.IsMatch("/2134567\n", "^/[0-9A-Z.+-]{7}$")` 回傳 `true`，結尾要改用 `\z`；英文字母要不要接受小寫，也要自己決定。
- **TaiwanUtilities 的 `TaiwanIdentifiers`**：跟其他三種證號同一套用法，離線執行，不分大小寫，也能產生測試資料。只檢查格式，不會向財政部查詢。

## 還有哪些相關功能？ {#related}

電子發票也常用到統一編號：事業單位採購時可以要求發票註記統一編號，它有檢查碼，2023 年起改為可被 5 整除。自然人憑證也是電子發票的共通性載具，它的號碼規則和五種證號的對照表，都在證號總覽頁。

:::cards
- [統一編號驗證](/business-number) 2023 年起可被 5 整除的新規則與檢查碼算法。 `UnifiedBusinessNumber`
- [台灣證號驗證](/identifiers) 五種證號的對照表，以及自然人憑證號碼的格式。 `TaiwanIdentifiers`
- [身分證字號與居留證號](/national-id) 檢查碼的逐步算法，新式與舊式統一證號怎麼驗證。 `NationalIdentificationCardNumber`
:::
