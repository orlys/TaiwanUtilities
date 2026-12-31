# 地址與郵遞區號 API

`ZipCode`、`PostalAddress` 與相關型別的成員。入門範例見[快速入門](QUICKSTART.md)；測試用的地址產生器另有[一份文件](POSTAL_ADDRESS_GENERATOR_API.md)。

每個公開型別在文件網站都有一頁，見 [API 參考](https://orlys.github.io/TaiwanUtilities/api/)。

所有型別都在 `TaiwanUtilities` 命名空間。

- [`ZipCode`](#zipcode)：查郵遞區號、驗證地址、自動完成
- [`ZipCodeResult`](#zipcoderesult)：`Find` 的結果
- [`PostalValidationResult`](#postalvalidationresult)：`ValidateAddress` 的結果
- [`PostalAddressSuggestion`](#postaladdresssuggestion)：`GetSuggestions` 的結果
- [`PostalAddress`](#postaladdress)：拆解後的地址
- [`PostalAddressValidation`](#postaladdressvalidation)：`ValidateComponents` 的結果
- [資料版本](#資料版本)
- [執行緒安全](#執行緒安全)

## ZipCode

```csharp
public static class ZipCode
```

### Find

```csharp
public static ZipCodeResult Find(string address)
```

查地址的郵遞區號。查到回傳 `ZipCodeFoundResult`，查不到回傳 `ZipCodeNotFoundResult`；不會回傳 `null`，輸入不是地址也不會丟例外。

地址開頭寫的郵遞區號（3 碼或 6 碼，可加括號、空白或連字號，6 碼也可以寫成 `110-204`）與「臺灣」「臺灣省」「中華民國」會先拿掉，只照地址查：`110 臺北市信義區市府路1號` 和 `臺北市信義區市府路1號` 結果相同。後面要接縣市才拿，所以 `臺灣大道…` 不受影響。舊的 3+2 五碼目前不處理，開頭寫五碼會查不到。

```csharp
if (ZipCode.Find("臺北市信義區市府路1號") is ZipCodeFoundResult found)
{
    // found.ZipCode: "110204"
    // found.ZipCode3: "110"
}
```

門牌不是必填，但沒有門牌時只有整條路都是同一個郵遞區號才查得到：地址要剛好是「縣市＋行政區＋路名」，或郵局資料裡沒有路名的地名（`高雄市旗津區東沙` 得到 `817001`）。一條路分成好幾個郵遞區號時（`臺北市信義區市府路` 有 1 號的 `110204` 和其他門牌的 `110051`），要寫到門牌才分得出來，沒寫會得到 `ZipCodeNotFoundResult`。只有縣市和行政區（`臺北市信義區`）也查不到。

投遞規則重疊時，先選起點或迄點就寫著這個門牌的規則（`學成路351號` 用「單 351號以下」，不用「單 305號至 361號」），沒有時選範圍最窄的規則；同一個門牌有兩個郵遞區號（不同的大宗收件單位）時選數字小的。公開的投遞規則推不出官方答案的門牌（同一門牌的大宗收件單位、郵局依門牌另外分段的路），依中華郵政官方查詢的答案另外列表（`tools/postal/Postal.Builder/OfficialAnswers.tsv`），查詢時先比；官方查不到 3+3 的門牌，`Find` 也查不到。表裡寫「全」的列（整條路或整條巷）連同其中的巷弄；有起迄的範圍只收地址就在那一層的門牌，範圍裡的巷弄照公開的投遞規則，查過的巷另外列；鳳山明昌街查過的巷都是同一個郵遞區號，這條路的每一條巷（連同巷裡的弄）依此推論歸那個郵遞區號。所有向官方查過的地址，查到的都和官方答案一致；沒查過的門牌仍可能不同。

### ValidateAddress

```csharp
public static PostalValidationResult ValidateAddress(string address)
```

和 `Find` 查的是同一份資料，差別在查不到時會說明原因。

```csharp
var ok = ZipCode.ValidateAddress("臺北市信義區市府路1號");
// ok.IsValid: true
// ok.ZipCode: "110204"

var bad = ZipCode.ValidateAddress("臺北市信義區富陽街200號");
// bad.IsValid: false
// bad.FailureReason: PostalValidationFailureReason.NumberOutOfRange
// bad.Messages[0]: "門牌號碼不在任何投遞規則範圍內"
```

各種失敗原因見 [`PostalValidationFailureReason`](#postalvalidationfailurereason)。

地址開頭寫了郵遞區號、但和查到的不一致時，驗證仍然通過，`Messages` 多一則說明。寫 3 碼比前 3 碼，寫 6 碼比整組；比的是比對到的投遞範圍的郵遞區號，不是行政區的區號：

```csharp
var written = ZipCode.ValidateAddress("242新北市新莊區五工路1號");
// written.IsValid: true
// written.ZipCode: "248016"
// written.Messages[1]: "地址開頭的郵遞區號 242 和查到的 248016 不一致"
```

### GetSuggestions

```csharp
public static IReadOnlyList<PostalAddressSuggestion> GetSuggestions(
    string partialAddress, int maxResults = 10)
```

給打到一半的地址，回傳候選的路段與郵遞區號，用來做自動完成。沒有符合的候選時回傳空清單。

```csharp
var suggestions = ZipCode.GetSuggestions("臺北市中正區中", maxResults: 5);
// suggestions[0].AddressText: "臺北市中正區中山北路一段"
// suggestions[0].ZipCode: "100009"
```

### DataVersion

```csharp
public static PostalDatabaseVersionInfo DataVersion { get; }
```

見[資料版本](#資料版本)。

## ZipCodeResult

```csharp
public abstract class ZipCodeResult
public sealed class ZipCodeFoundResult : ZipCodeResult
public sealed class ZipCodeNotFoundResult : ZipCodeResult
```

只有這兩種子型別，組件外無法再加第三種，用模式比對分辨。

兩種結果都有的屬性：

| 屬性 | 型別 | 說明 |
|------|------|------|
| `OriginalAddress` | `string` | 呼叫時傳入的字串 |
| `NormalizedAddress` | `string` | 正規化後的地址 |
| `Address` | `PostalAddress` | 拆解後的地址 |

`ZipCodeFoundResult` 另外有：

| 屬性 | 型別 | 說明 |
|------|------|------|
| `ZipCode` | `string` | 3+3 共 6 碼的郵遞區號 |
| `ZipCode3` | `string` | 前 3 碼，是負責投遞的郵局區號；多半和行政區相同，由鄰區郵局投遞的路段不同（`新北市新莊區五工路1號` 是 `248016`，新莊區的區號是 242） |
| `MatchedScope` | `string` | 比對到的投遞範圍 |
| `Department` | `string?` | 大宗戶或大樓名稱，如「澄清醫院」「騰雲大樓」；只有專屬郵遞區號的機構或建築才有，其他地址為 `null` |
| `Office` | `string?` | 投遞單位，即負責投遞的郵局投遞股與路線，如「臺北郵局中正投遞股-大宗8車」；資料沒有記載時為 `null` |

`ZipCodeNotFoundResult` 沒有額外的屬性。要知道為什麼查不到，改用 `ZipCode.ValidateAddress`。

## PostalValidationResult

```csharp
public record PostalValidationResult
```

| 屬性 | 型別 | 說明 |
|------|------|------|
| `IsValid` | `bool` | 是否通過 |
| `ZipCode` | `string` | 郵遞區號；沒通過時是空字串 |
| `NormalizedAddress` | `string` | 正規化後的地址 |
| `FailureReason` | `PostalValidationFailureReason?` | 失敗原因；通過時為 `null` |
| `Messages` | `IReadOnlyList<string>` | 給人看的說明文字 |
| `Suggestions` | `IReadOnlyList<string>` | 目前一律是空清單，沒有填入建議；要列候選地址用 `ZipCode.GetSuggestions` |

### PostalValidationFailureReason

| 值 | 意思 | 會得到這個結果的輸入 |
|----|------|------|
| `AddressNotFound` | 認不出是哪裡的地址 | `火星市某區某路1號`、`Hello World` |
| `DistrictNotFound` | 這個縣市沒有這個行政區 | `臺北市不存在區市府路1號` |
| `RoadNotFound` | 這個行政區沒有這條路，或地址沒寫路名 | `臺北市信義區不存在路1號`、`臺北市信義區` |
| `NumberOutOfRange` | 門牌不在這條路的任何投遞範圍內 | `臺北市信義區富陽街200號` |
| `NumberRuleMismatch` | 地址沒寫門牌（找得到路，但沒有門牌號碼） | `臺北市中正區三元街` |
| `InvalidFormat` | 空字串，或地址沒寫縣市 | 空字串、`市府路1號` |

## PostalAddressSuggestion

```csharp
public record PostalAddressSuggestion(string AddressText, string ZipCode, PostalAddress? Address)
```

| 屬性 | 型別 | 說明 |
|------|------|------|
| `AddressText` | `string` | 候選地址 |
| `ZipCode` | `string` | 候選地址的郵遞區號 |
| `Address` | `PostalAddress?` | 候選地址拆解後的結果 |

## PostalAddress

```csharp
public class PostalAddress
```

拆解後的台灣地址。

### Parse、TryParse

```csharp
public static PostalAddress Parse(string address)
public static bool TryParse(string? address, out PostalAddress? result)
```

```csharp
var addr = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號地下1樓之3");
// addr.City: "臺北市"
// addr.District: "大安區"
// addr.Road: "忠孝東路"
// addr.Section: "三段"
// addr.Lane: "217巷"
// addr.LaneNumber: 217
// addr.Alley: "3弄"
// addr.Number: 1
// addr.SubNumbers: [2]
// addr.IsBasement: true
// addr.Floor: "地下1樓"
// addr.SubFloor: 3
```

字串裡要至少有一個地址單位（縣市、行政區、路、巷、號、樓等）才算地址：

- `Parse` 在 `address` 是 `null` 時丟 `ArgumentNullException`，不是地址時丟 `FormatException`。
- `TryParse` 在這兩種情況回傳 `false`，`result` 為 `null`。

解析時會對照郵局資料做幾項正規化，原始字串仍在 `RawAddress`：

- 路名寫錯字時，`Road` 回傳正名：`臺中市霧峰區復與二段1號` 的 `Road` 是 `復興路`，`Section` 是 `二段`，`ZipCode.Find` 也查得到。路名本身正確時不會被改寫。
- 村里是郵局資料內已知的名稱或別名時，`Village` 回傳正名：`豊里里` 是 `豐里里`，`新埤裡` 是 `新埤村`，`護國村` 是 `護國里`。不認得的村里維持原本的切法（`火星里` 還是 `火星里`）。結尾是「鄉」「鎮」的別名（如 `南和鎮`）不採用。
- 接受合併前的縣名（`臺北縣`、`桃園縣`、`臺中縣`、`臺南縣`、`高雄縣`，`台` 或 `臺` 皆可）和舊的鄉鎮市寫法（`板橋市`、`瑞芳鎮`、`頭份鎮`）。`City` 與 `District` 回傳現行名稱：`新北市`、`板橋區`、`頭份市`。
- 門牌、巷弄與樓層的中文數字整串轉成阿拉伯數字：`一百二十二之一號` 是 `122之1號`，`廿二號` 是 `22號`，`十樓` 是 `10樓`。門牌後面寫成 `1F`、`B1F` 的樓層改成 `1樓`、`地下1樓`，中間隔著棟別（`1號B棟5F`）也一樣；夾在英數字中間的（`1FL`）不動。附號寫在「號」後面又接著樓層時（`1號之1 2F`、`1號之1五樓`），先改成 `1之1號`，附號和樓層的數字不會黏在一起。
- 大寫的段號（`參段`、`伍段`）改成 `三段`、`五段`；常被誤打的「巿」（U+5DFF）改成「市」；簡體的「号」「楼」「层」改成「號」「樓」「層」。

解析只看字面，不檢查地址是否存在。`火星市某區某路1號` 解析得出來，要確認存在請用 `ValidateComponents()` 或 `ZipCode.ValidateAddress`。

兩個方法各有一個多帶 `IFormatProvider?` 的版本，是為了實作 `IParsable<PostalAddress>`（只有 .NET 的組件才有），傳入的值不影響結果。

### 屬性

| 屬性 | 型別 | 說明 |
|------|------|------|
| `City` | `string?` | 縣市；合併前的縣名回傳現行名稱 |
| `District` | `string?` | 鄉鎮市區；舊寫法回傳現行名稱 |
| `Village` | `string?` | 村里；郵局資料內已知的寫法回傳正名 |
| `Neighborhood` | `string?` | 鄰 |
| `Road` | `string?` | 路、街；錯字回傳正名 |
| `Section` | `string?` | 段，含單位字（`三段`） |
| `Lane` | `string?` | 巷，含單位字（`96巷`）；有附號時含附號（`439之17巷`，解析時和 `439巷` 分開；查郵遞區號時，`439巷` 的門牌在 `439之17巷` 的規則涵蓋範圍內就用那條規則，和中華郵政官方查詢一致）；也可能是有名字的巷（`中一巷`） |
| `LaneNumber` | `int?` | 巷的號碼（`439之17巷` 是 `439`）；沒有巷或巷有名字時為 `null` |
| `Alley` | `string?` | 弄，含單位字（`17弄`）；有附號時含附號（`22之12弄`；和巷一樣，只寫 `22弄` 時門牌在 `22之12弄` 的規則涵蓋範圍內就用那條規則） |
| `AlleyNumber` | `int?` | 弄的號碼；沒有弄或弄有名字時為 `null` |
| `SubAlley` | `string?` | 衖，弄的下一級（`48衖`） |
| `Number` | `int?` | 門牌號 |
| `SubNumbers` | `IReadOnlyList<int>?` | 門牌的「之幾」，可以有多層：`150之1之1號` 是 `[1, 1]` |
| `IsTemporary` | `bool` | 臨時門牌 |
| `IsBasement` | `bool` | 地下樓層 |
| `Floor` | `string?` | 樓層，含單位字（`5樓`、`地下1樓`） |
| `SubFloor` | `int?` | 樓層的「之幾」：`5樓之3` 是 `3` |
| `Room` | `string?` | 室 |
| `Locality` | `string?` | 沒有路名時的地名（部落、眷村等） |
| `RawAddress` | `string` | 解析前的原始字串 |
| `NormalizedAddress` | `string` | 正規化後的地址：「台」改成「臺」、全形數字轉半形、去掉標點 |

屬性都可以寫入，所以也能自己 `new PostalAddress { ... }` 逐欄填值。

### 方法

| 方法 | 回傳 | 說明 |
|------|------|------|
| `ToAddressString()` | `string` | 正規化的完整地址 |
| `ToString()` | `string` | 同 `ToAddressString()` |
| `GetFullNumber()` | `string` | 完整門牌：`1之2號` |
| `GetBaseAddress()` | `string` | 到路名為止：`臺北市信義區市府路` |
| `ToEnglish()` | `string?` | 中華郵政格式的英文地址 |
| `ValidateComponents()` | `PostalAddressValidation` | 檢查縣市、行政區、路名是否存在 |

```csharp
var addr = PostalAddress.Parse("臺北市中正區忠孝東路一段1號5樓");
string? english = addr.ToEnglish();
// "5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City"
```

`ToEnglish()` 的路名用中華郵政的官方英譯。缺少縣市或行政區，或路名與村里都查不到官方英譯時回傳 `null`；沒有路名的村里地址會輸出官方村里英譯。室、衖、鄰依中華郵政[地址英譯寫法](https://www.post.gov.tw/post/internet/Postal/sz_a_e_ta1.jsp)譯成 `Rm.`、`Sub-Alley`、`Neighborhood`；鄰只在村里地址輸出，有路名時村里與鄰都省略。地下樓層寫成 `B1F.`（「地下2樓之3」為 `B2F.-3`）；「臨」在中華郵政的英譯說明裡沒有寫法，不會輸出。

```csharp
var validation = PostalAddress.Parse("臺北市信義區不存在路1號").ValidateComponents();
// validation.IsValidCity: true
// validation.IsValidDistrict: true
// validation.IsValidRoad: false
// validation.IsValid: false
// validation.Messages[0]: "路街「不存在路」在「臺北市信義區」中不存在"
```

### 序列化

`System.Text.Json` 會把 `PostalAddress` 寫成一個字串（正規化的完整地址），讀回來時重新解析；空地址寫成 `null`。型別也掛了 `TypeConverter`，可以和 `string` 互轉。

## PostalAddressValidation

```csharp
public record PostalAddressValidation
```

| 屬性 | 型別 | 說明 |
|------|------|------|
| `IsValidCity` | `bool` | 縣市存在 |
| `IsValidDistrict` | `bool` | 行政區存在 |
| `IsValidRoad` | `bool` | 路名存在 |
| `IsValidLocality` | `bool` | 地名存在 |
| `IsValidLane` | `bool` | 巷有效 |
| `IsValidAlley` | `bool` | 弄有效 |
| `IsValidNumber` | `bool` | 門牌有效 |
| `Messages` | `IReadOnlyList<string>` | 不通過的項目的說明文字 |
| `IsValid` | `bool` | 整體是否通過 |

## 資料版本

```csharp
PostalDatabaseVersionInfo version = ZipCode.DataVersion;
```

套件內嵌的中華郵政資料是哪一版。CI 每月檢查中華郵政的資料，有變動就更新並隨套件發佈，執行期不會改變；要拿到新資料就升級套件。

| 屬性 | 型別 | 說明 |
|------|------|------|
| `Version` | `string` | 資料產生的日期，`yyyy-MM-dd` |
| `RecordCount` | `int` | 投遞規則的筆數 |

## 執行緒安全

- `ZipCode` 的方法都可以從多個執行緒同時呼叫，背後是唯讀的靜態資料。
- `PostalAddress` 的屬性可以寫入。解析完不再修改的物件可以跨執行緒共用。
- `ZipCodeResult`、`PostalValidationResult` 本身的屬性建立後不會變。但 `ZipCodeResult.Address` 是可以修改的 `PostalAddress`，多個執行緒共用同一個結果時不要改它。
