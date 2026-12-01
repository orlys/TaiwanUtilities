# TaiwanUtilities Postal API 文件

郵遞區號模組的完整 API 參考。

---

## 目錄

1. [ZipCode](#zipcode-類別) — 郵遞區號查詢
2. [PostalAddress](#postaladdress-類別) — 地址解析
3. [ZipCodeResult](#zipcoderesult-類別) — 查詢結果
4. [PostalValidationResult](#addressvalidationresult-類別) — 驗證結果
6. [PostalAddressSuggestion](#postaladdresssuggestion-類別) — 地址候選
7. [資料版本](#資料版本) — `ZipCode.DataVersion`

---

## ZipCode 類別

郵遞區號查詢的主要入口。

```csharp
public static class ZipCode
```

### Find

```csharp
public static ZipCodeResult Find(string address)
```

查詢地址的郵遞區號。查到時回傳 `ZipCodeFoundResult`，查不到時回傳 `ZipCodeNotFoundResult`，永遠不會回傳 `null`，也不會因為輸入不是地址而丟例外。

```csharp
if (ZipCode.Find("臺北市信義區市府路1號") is ZipCodeFoundResult found)
{
    // found.ZipCode: "110204"
}
```

### ValidateAddress

```csharp
public static PostalValidationResult ValidateAddress(string address)
```

驗證地址是否合法，包含門牌號碼範圍檢查。

```csharp
var r1 = ZipCode.ValidateAddress("臺北市信義區市府路1號");
// r1.IsValid: true, r1.ZipCode: "110204"

var r2 = ZipCode.ValidateAddress("臺北市信義區市府路99999號");
// r2.IsValid: false, r2.FailureReason: NumberOutOfRange
```

### GetSuggestions

```csharp
public static IReadOnlyList<PostalAddressSuggestion> GetSuggestions(
    string partialAddress, int maxResults = 10)
```

取得地址候選清單（自動完成）。

```csharp
var suggestions = ZipCode.GetSuggestions("臺北市中正區中", 5);
foreach (var s in suggestions)
{
    Console.WriteLine($"{s.AddressText} [{s.ZipCode}]");
}
```

---

## PostalAddress 類別

結構化的台灣郵政地址。

```csharp
public class PostalAddress
```

### 屬性

| 屬性 | 型別 | 說明 |
|------|------|------|
| `City` | `string?` | 縣市 |
| `District` | `string?` | 行政區 |
| `Village` | `string?` | 村里 |
| `Neighborhood` | `string?` | 鄰 |
| `Road` | `string?` | 路街 |
| `Section` | `string?` | 段 |
| `Lane` | `string?` | 巷 |
| `Alley` | `string?` | 弄 |
| `SubAlley` | `string?` | 子弄 |
| `Number` | `int?` | 門牌號碼 |
| `SubNumbers` | `IReadOnlyList<int>?` | 附號（多層：150之1之1 → [1, 1]） |
| `IsTemporary` | `bool` | 臨時門牌 |
| `IsBasement` | `bool` | 地下室 |
| `Floor` | `string?` | 樓層 |
| `SubFloor` | `int?` | 之幾樓 |
| `Room` | `string?` | 室 |
| `Locality` | `string?` | 地區名稱（部落、眷村等） |
| `RawAddress` | `string` | 原始地址 |
| `NormalizedAddress` | `string` | 正規化地址 |

### 靜態方法

#### Parse / TryParse

```csharp
public static PostalAddress Parse(string address)
public static bool TryParse(string? address, out PostalAddress? result)
```

```csharp
var addr = PostalAddress.Parse("臺北市信義區市府路1之2號3樓");
// addr.City: "臺北市", addr.Road: "市府路", addr.Number: 1
```

#### Validate

```csharp
public PostalAddressValidation ValidateComponents()
```

驗證地址組件有效性（縣市、行政區、路街是否存在於資料庫中）。

```csharp
var addr = PostalAddress.Parse("臺北市信義區市府路1號");
PostalAddressValidation v = addr.ValidateComponents();
// v.IsValidCity: true
// v.IsValidDistrict: true
// v.IsValidRoad: true
// v.IsValid: true
```

### 實例方法

```csharp
public string GetFullNumber()     // "1之2號"
public string GetBaseAddress()    // "臺北市信義區市府路"
public string? ToEnglish()        // 中華郵政格式的英文地址，轉不出來時為 null
public override string ToString()
```

```csharp
var addr = PostalAddress.Parse("臺北市中正區忠孝東路一段1號5樓");
string? english = addr.ToEnglish();
// "5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City"
```

缺縣市、行政區或路名，或查不到官方英文路名時，`ToEnglish()` 回傳 `null`。

---

## PostalAddressValidation

```csharp
public record PostalAddressValidation
```

| 屬性 | 型別 | 說明 |
|------|------|------|
| `IsValidCity` | `bool` | 縣市有效 |
| `IsValidDistrict` | `bool` | 行政區有效 |
| `IsValidRoad` | `bool` | 路街有效 |
| `IsValidLocality` | `bool` | 地區名有效 |
| `IsValidLane` | `bool` | 巷有效 |
| `IsValidAlley` | `bool` | 弄有效 |
| `IsValidNumber` | `bool` | 門牌有效 |
| `Messages` | `IReadOnlyList<string>` | 訊息 |
| `IsValid` | `bool` | 整體是否有效 |

---

## ZipCodeResult 類別

```csharp
public abstract class ZipCodeResult
public sealed class ZipCodeFoundResult : ZipCodeResult
public sealed class ZipCodeNotFoundResult : ZipCodeResult
```

`ZipCode.Find` 的結果是封閉的兩種狀態，組件外無法新增第三種；以模式比對分派。

### 共同屬性（`ZipCodeResult`）

| 屬性 | 型別 | 說明 |
|------|------|------|
| `OriginalAddress` | `string` | 呼叫端傳入的原始地址字串 |
| `NormalizedAddress` | `string` | 正規化後的地址字串 |
| `Address` | `PostalAddress` | 解析出的地址組件 |

### `ZipCodeFoundResult`

| 屬性 | 型別 | 說明 |
|------|------|------|
| `ZipCode` | `string` | 3+3 共 6 碼的郵遞區號 |
| `ZipCode3` | `string` | 郵遞區號的前 3 碼（行政區） |
| `MatchedScope` | `string` | 比對到的投遞範圍文字 |
| `Department` | `string?` | 投遞單位 |
| `Office` | `string?` | 負責的郵局 |

### `ZipCodeNotFoundResult`

沒有額外屬性。需要知道查不到的原因時改用 `ZipCode.ValidateAddress`。

---

## PostalValidationResult 類別

```csharp
public record PostalValidationResult
```

| 屬性 | 型別 | 說明 |
|------|------|------|
| `IsValid` | `bool` | 驗證通過 |
| `ZipCode` | `string` | 郵遞區號 |
| `NormalizedAddress` | `string` | 正規化地址 |
| `Messages` | `IReadOnlyList<string>` | 驗證訊息 |
| `FailureReason` | `PostalValidationFailureReason?` | 失敗原因；通過時為 `null` |
| `Suggestions` | `IReadOnlyList<string>` | 建議地址 |

### PostalValidationFailureReason 列舉

| 值 | 說明 |
|----|------|
| `InvalidFormat` | 格式無效 |
| `AddressNotFound` | 找不到地址 |
| `NumberOutOfRange` | 門牌超出範圍 |
| `NumberRuleMismatch` | 不符合單雙號規則 |
| `DistrictNotFound` | 區域不存在 |
| `RoadNotFound` | 路街不存在 |

---

## PostalAddressSuggestion 類別

```csharp
public record PostalAddressSuggestion(string AddressText, string ZipCode, PostalAddress? Address)
```

---

## 資料版本

```csharp
PostalDatabaseVersionInfo version = ZipCode.DataVersion;
```

套件內嵌的中華郵政資料版本。資料每季由 CI 自動更新並隨套件發佈，執行期不會變動。

### PostalDatabaseVersionInfo

```csharp
public record PostalDatabaseVersionInfo
```

| 屬性 | 型別 | 說明 |
|------|------|------|
| `Version` | `string` | 資料生成日期（yyyy-MM-dd） |
| `RecordCount` | `int` | 規則筆數 |

---

## 執行緒安全性

- `ZipCode` — 靜態唯讀資料，所有方法執行緒安全
- `PostalAddress` — 解析完成後不再變動的物件可安全共享
- `ZipCodeResult` 及其子型別、`PostalValidationResult` — 本身的屬性建立後不可變；但 `ZipCodeResult.Address` 是可變的 `PostalAddress`，跨執行緒共用同一個結果時不要修改它

---

## 其他資源

- [README.md](../README.md) — 專案概述
- [快速入門](QUICKSTART.md) — 5 分鐘上手
- [內嵌資源](EMBEDDED_RESOURCE.md) — 資料庫嵌入技術
- [地址生成器](POSTAL_ADDRESS_GENERATOR_API.md) — 測試地址生成
