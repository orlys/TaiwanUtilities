---
title: C# 台灣地址解析：拆解縣市、路段、巷弄與門牌
description: 用 C# 把台灣地址字串拆成縣市、行政區、村里、路、段、巷、弄、號、樓。解析時把「台」改成「臺」、全形數字轉半形，舊縣市名與郵局資料收錄的路名錯字也會換成現行名稱，原始輸入保留在 RawAddress。
path: /address
order: 20
nav: 地址
types: PostalAddress, PostalAddressValidation, PostalValidationResult, PostalValidationFailureReason, PostalAddressSuggestion, PostalAddressGenerator, GeneratedPostalAddress
---
# 台灣地址解析

`PostalAddress.Parse` 依中華郵政的資料，把台灣地址字串拆成縣市、行政區、路、段、巷、弄、號、樓等欄位，並統一「台」「臺」、全形數字與舊縣名的寫法。

## 怎麼用 C# 拆解台灣地址？ {#quick-start}

安裝 TaiwanUtilities 後，把地址字串傳給 `PostalAddress.Parse`，就能從 `City`、`District`、`Road`、`Number`、`Floor` 等屬性讀出地址的各個部分，不需要連網。字串裡找不到任何地址單位時，`Parse` 會丟出 `FormatException`；輸入來自使用者時改用 `TryParse`，失敗只會回傳 false。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 拆解地址
using TaiwanUtilities;

PostalAddress address = PostalAddress.Parse("台北市信義區市府路1號5樓之3");
// address.City: "臺北市"
// address.District: "信義區"
// address.Road: "市府路"
// address.Number: 1
// address.Floor: "5樓"
// address.SubFloor: 3
// address.NormalizedAddress: "臺北市信義區市府路1號5樓之3"
```

```csharp 輸入不一定是地址
string input = "Hello World";

bool ok = PostalAddress.TryParse(input, out PostalAddress? parsed); // false，parsed 是 null
PostalAddress failed = PostalAddress.Parse(input);                  // 丟出 FormatException
```

字串裡要至少有一個地址單位（縣市、鄉鎮市區、路街、巷弄、號、樓等）才算地址。

## 該用哪個型別與方法？ {#api-overview}

地址的主要型別是 `PostalAddress`：`Parse`、`TryParse` 負責解析，屬性存放各個欄位，`ValidateComponents` 逐層檢查縣市、行政區、路名與門牌，`ToEnglish` 輸出英文地址。要產生測試資料用 `PostalAddressGenerator`；要查郵遞區號、取得驗證失敗的原因或做自動完成，用 [`ZipCode`](/zipcode) 的靜態方法。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 解析地址，不是地址就丟例外 | [`PostalAddress.Parse(string)`](/api/postal-address#parse-string) | `PostalAddress` |
| 解析使用者輸入，失敗回傳 false | [`PostalAddress.TryParse(string?, out PostalAddress?)`](/api/postal-address#try-parse-string-postal-address) | `bool` |
| 逐層檢查縣市、行政區、路名與門牌 | [`PostalAddress.ValidateComponents()`](/api/postal-address#validate-components) | `PostalAddressValidation` |
| 驗證地址，取得失敗原因與郵遞區號 | [`ZipCode.ValidateAddress(string)`](/api/zip-code#validate-address-string) | `PostalValidationResult` |
| 替打到一半的地址列出候選路段 | [`ZipCode.GetSuggestions(string, int)`](/api/zip-code#get-suggestions-string-int) | `IReadOnlyList<PostalAddressSuggestion>` |
| 轉成中華郵政格式的英文地址 | [`PostalAddress.ToEnglish()`](/api/postal-address#to-english) | `string?` |
| 產生測試用的地址 | [`PostalAddressGenerator.Generate(int)`](/api/postal-address-generator#generate-int-action-int-int) | `IReadOnlyList<GeneratedPostalAddress>` |

自動完成的用法見[郵遞區號頁的自動完成](/zipcode#suggestions)，英文地址見[地址中翻英](/address-english)。

## PostalAddress 有哪些欄位？ {#properties}

`PostalAddress` 的屬性對應地址的各層：縣市、鄉鎮市區、村里、鄰、路街、段、巷、弄、衖、號、樓、室，沒有路名時另有地名 `Locality`。巷、弄、樓保留單位字；巷與弄的號碼另外放在 `LaneNumber`、`AlleyNumber`，樓層沒有號碼屬性。原始字串在 `RawAddress`，正規化後的地址在 `NormalizedAddress`。

```csharp 巷弄與附號
PostalAddress address = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號地下1樓之3");
// address.Section: "三段"
// address.Lane: "217巷"，address.LaneNumber: 217
// address.Alley: "3弄"，address.AlleyNumber: 3
// address.Number: 1
// address.SubNumbers: [2]
// address.GetFullNumber(): "1之2號"
// address.IsBasement: true
// address.Floor: "地下1樓"
// address.SubFloor: 3
```

| 屬性 | 型別 | 說明 |
|---|---|---|
| `City` | `string?` | 縣市；改制前的縣名回傳現行名稱 |
| `District` | `string?` | 鄉鎮市區；舊寫法回傳現行名稱 |
| `Village` | `string?` | 村里；郵局資料收錄的別名回傳正名 |
| `Neighborhood` | `string?` | 鄰，例如 `3鄰` |
| `Road` | `string?` | 路、街；郵局資料收錄的錯字回傳正名 |
| `Section` | `string?` | 段，含單位字，例如 `三段` |
| `Lane` | `string?` | 巷，含單位字，例如 `217巷`；有附號時含附號，例如 `439之17巷`；也可能是有名字的巷，例如 `中一巷` |
| `LaneNumber` | `int?` | 巷的號碼，由 `Lane` 算出，`439之17巷` 是 `439`；沒有巷或巷有名字時是 `null` |
| `Alley` | `string?` | 弄，含單位字，例如 `3弄`；有附號時含附號，例如 `22之12弄` |
| `AlleyNumber` | `int?` | 弄的號碼，由 `Alley` 算出；沒有弄或弄有名字時是 `null` |
| `SubAlley` | `string?` | 衖，弄的下一層，例如 `48衖` |
| `Number` | `int?` | 門牌號 |
| `SubNumbers` | `IReadOnlyList<int>?` | 門牌的「之幾」，可以有多層：`150之1之1之1號` 是 `[1, 1, 1]` |
| `IsTemporary` | `bool` | 臨時門牌，例如 `臨1號` |
| `IsBasement` | `bool` | 地下樓層 |
| `Floor` | `string?` | 樓層，含單位字，例如 `5樓`、`地下1樓` |
| `SubFloor` | `int?` | 樓層的「之幾」：`5樓之3` 是 `3` |
| `Room` | `string?` | 室，例如 `502室` |
| `Locality` | `string?` | 沒有路名時的地名，例如部落、眷村 |
| `RawAddress` | `string` | 解析前的原始字串 |
| `NormalizedAddress` | `string` | 正規化後的地址 |

除了 `LaneNumber`、`AlleyNumber`，屬性都可以寫入，也能自己用 `new PostalAddress { ... }` 逐欄填值；但改了欄位，`NormalizedAddress` 不會跟著變，見[要注意](/address#pitfalls)。常用的方法還有 `GetFullNumber()`（完整門牌，例如 `1之2號`）與 `ToAddressString()`（有 `NormalizedAddress` 時回傳它，沒有時用各欄位組出地址；`ToString()` 的結果相同）。`System.Text.Json` 會把 `PostalAddress` 寫成一個地址字串，讀回來時重新解析。

## 解析時會怎麼正規化？ {#normalization}

解析時會先統一寫法：「台」改成「臺」，全形數字轉半形，門牌的中文數字轉成阿拉伯數字，段號統一寫成中文，去掉標點與空白。接著把改制前的縣名與舊的鄉鎮市名換成現行名稱，再對照中華郵政的資料，把村里別名與路名錯字換成正名。原始字串保留在 `RawAddress`。

```csharp 統一寫法
PostalAddress messy = PostalAddress.Parse("台北市，信義區，市府路１號");
// messy.NormalizedAddress: "臺北市信義區市府路1號"
// messy.RawAddress: "台北市，信義區，市府路１號"

int? number = PostalAddress.Parse("臺北市信義區市府路一號").Number;        // 1
string? section = PostalAddress.Parse("臺北市中正區忠孝東路1段1號").Section; // "一段"
string? floor = PostalAddress.Parse("臺北市大同區承德路三段83號B1F").Floor;  // "地下1樓"
```

門牌、巷弄與樓層的中文數字整串轉換，`一百二十二之一號` 會變成 `122之1號`，`廿二號` 是 `22號`；門牌後面寫成 `1F`、`B1F` 的樓層改成 `1樓`、`地下1樓`，中間隔著棟別（`1號B棟5F`）也一樣。附號寫在「號」後面又接著樓層時（`1號之1 2F`），會先改成 `1之1號`，附號和樓層的數字不會黏在一起。大寫的段號（`參段`）改成 `三段`，常被誤打的「巿」改成「市」，簡體的「号」「楼」「层」改成「號」「樓」「層」。地址開頭的 3 碼或 6 碼郵遞區號與「臺灣」「臺灣省」「中華民國」，後面接縣市時會拿掉，`110 臺北市信義區市府路1號` 解析出來的 `City` 是 `臺北市`。

```csharp 舊縣名、錯字與村里別名
PostalAddress legacy = PostalAddress.Parse("臺北縣板橋市文化路一段1號");
// legacy.City: "新北市"
// legacy.District: "板橋區"

PostalAddress typo = PostalAddress.Parse("臺中市霧峰區復與二段1號");
// typo.Road: "復興路"
// typo.Section: "二段"

PostalAddress village = PostalAddress.Parse("臺東縣臺東市豊里里上海街1號");
// village.Village: "豐里里"
```

- 改制前的縣名（`臺北縣`、`桃園縣`、`臺中縣`、`臺南縣`、`高雄縣`，寫「台」或「臺」都可以）與舊的鄉鎮市寫法（`板橋市`、`頭份鎮`）回傳現行名稱，例如 `苗栗縣頭份鎮` 的 `District` 是 `頭份市`。
- 路名錯字只換郵局資料收錄的對照，路名本身正確時不會被改寫。換過的路名照樣查得到郵遞區號。
- 村里別名也只換郵局資料收錄的寫法；不認得的村里維持原本的切法，例如 `火星里` 還是 `火星里`。

## 怎麼檢查地址是否存在？ {#validate}

`Parse` 只看字面，不檢查地址是否存在，`火星市某區某路1號` 也解析得出來。要確認地址存在有兩個方法：`ValidateComponents()` 逐層回報縣市、行政區、路名是否存在，以及有寫門牌時門牌與巷弄是否在投遞範圍內；`ZipCode.ValidateAddress` 另外給失敗原因 `FailureReason` 與郵遞區號，而且地址沒寫門牌就不通過。

```csharp 檢查地址是否存在
PostalAddress mars = PostalAddress.Parse("火星市某區某路1號");
// 解析得出來：mars.City 是 "火星市"

PostalAddressValidation components = mars.ValidateComponents();
// components.IsValidCity: false
// components.IsValid: false

PostalValidationResult result = ZipCode.ValidateAddress("火星市某區某路1號");
// result.FailureReason: PostalValidationFailureReason.AddressNotFound

// 沒寫門牌：ValidateComponents 通過，ValidateAddress 不通過
bool noNumber = PostalAddress.Parse("臺北市信義區市府路").ValidateComponents().IsValid; // true
PostalValidationResult strict = ZipCode.ValidateAddress("臺北市信義區市府路");
// strict.FailureReason: PostalValidationFailureReason.NumberRuleMismatch
```

`PostalAddressValidation` 用 `IsValidCity`、`IsValidDistrict`、`IsValidRoad`、`IsValidNumber` 等屬性分別回報每一層，`IsValid` 是整體結果，`Messages` 是說明文字。`PostalValidationResult` 有 `IsValid`、`ZipCode`（沒通過時是空字串）、`NormalizedAddress`、`FailureReason`（通過時是 `null`）與 `Messages`。`FailureReason` 是 `PostalValidationFailureReason` 列舉：

| 值 | 意思 | 會得到這個結果的輸入 |
|---|---|---|
| `InvalidFormat` | 空字串，或地址沒寫縣市 | `市府路1號` |
| `AddressNotFound` | 資料裡沒有這個縣市 | `火星市某區某路1號` |
| `DistrictNotFound` | 縣市裡沒有這個行政區 | `臺北市不存在區市府路1號` |
| `RoadNotFound` | 行政區裡沒有這條路，或地址沒寫行政區、路名 | `臺北市信義區不存在路1號` |
| `NumberOutOfRange` | 門牌不在這條路的任何投遞範圍內 | `臺北市信義區富陽街200號` |
| `NumberRuleMismatch` | 地址沒寫門牌號碼 | `臺北市信義區富陽街` |

## 怎麼產生測試用的地址？ {#generator}

`PostalAddressGenerator` 從套件內嵌的投遞規則隨機產生地址，門牌落在規則允許的範圍內並遵守單雙號，每筆附上郵遞區號，不讀檔也不連網。用固定的種子就能重現同一串地址，適合壓力測試、匯入流程的假資料，以及檢查自己的地址處理程式。

```csharp 產生測試地址
var generator = new PostalAddressGenerator(seed: 42);
IReadOnlyList<GeneratedPostalAddress> addresses = generator.Generate(100);

foreach (GeneratedPostalAddress generated in addresses)
{
    Console.WriteLine(generated); // 完整地址 (郵遞區號)
}

// 同一個種子、同一版套件，產生的地址與順序都相同
IReadOnlyList<GeneratedPostalAddress> again = new PostalAddressGenerator(seed: 42).Generate(100);

// 每一筆都查得回自己的郵遞區號
bool allValid = addresses.All(a => a.Validate()); // true
```

`GeneratedPostalAddress` 有 `FullAddress`（完整地址）、`ZipCode`（3+3 碼）、`Address`（拆解後的 `PostalAddress`）、`Validate()`（用 `ZipCode.Find` 重查一次，郵遞區號相同才是 true）與 `GetValidation()`（等於 `Address.ValidateComponents()`）。不帶種子的建構式每次產生不同的地址；`Generate` 的第二個參數可以傳進度回呼，每產生一萬筆呼叫一次。完整說明見 GitHub 上的 [docs/POSTAL_ADDRESS_GENERATOR_API.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/POSTAL_ADDRESS_GENERATOR_API.md)。

## 要注意 {#pitfalls}

解析地址時，常見的問題是把 `Parse` 用在不可信的輸入、把「解析得出來」當成「地址存在」，以及拿正規化後的字串當成使用者的原文。產生器產生的地址也只能當測試資料。使用者輸入用 `TryParse` 解析，確認存在要另外驗證，顯示原文就讀 `RawAddress`。

- **用 `Parse` 處理使用者輸入**：字串裡沒有地址單位時丟出 `FormatException`，傳入 `null` 時丟出 `ArgumentNullException`。輸入來自使用者時用 `TryParse`，失敗回傳 false，`out` 參數是 `null`。
- **把解析成功當成地址存在**：`火星市某區某路1號` 也解析得出來。要確認地址存在，用 `ValidateComponents()` 或 `ZipCode.ValidateAddress`。
- **拿 `NormalizedAddress` 當使用者的原文**：正規化會改字，「台」變「臺」、錯字路名變正名、舊縣名變現行名稱，跟使用者打的不一樣。要保留或顯示原文，用 `RawAddress`。
- **拿 `Lane`、`Alley`、`Floor` 做數字運算**：這些屬性含單位字（`217巷`、`地下1樓`），巷弄還可能有名字（`中一巷`），直接轉數字會失敗。巷弄的號碼用 `LaneNumber`、`AlleyNumber`，有名字時它們是 `null`；樓層沒有號碼屬性，需要數字時自己從 `Floor` 取出，地下樓層另外看 `IsBasement`。
- **改了欄位，又拿 `ToString()` 輸出**：解析 `臺北市信義區市府路1號` 後把 `Number` 改成 5，`ToString()` 仍然回傳解析時存下的 `臺北市信義區市府路1號`，`ToEnglish()` 卻讀目前的欄位，輸出 `No. 5, Shifu Rd., Xinyi Dist., Taipei City`，兩者對不上。要改地址，組出新的地址字串再 `Parse` 一次。
- **把產生的地址當成真實地址**：`PostalAddressGenerator` 產生的是投遞規則上成立的地址，不保證那個門牌真的有建築物。只能當測試資料，不要拿來寄件或展示成真實客戶資料。
- **把種子產生的地址寫死在測試的預期值**：同一個種子只保證在同一版套件內結果相同，郵遞區號資料有變動就會發新版，升級後序列可能不同。測試裡檢查性質，例如 `Validate()` 為 true，不要比對固定的地址字串。

## 跟其他做法比較 {#comparison}

在 .NET 裡拆解台灣地址，另外常見的做法是自己寫正規表示式，或交給地圖服務的地理編碼 API。正規表示式簡單、不需要套件，但台灣地址的例外很多；地理編碼 API 能給經緯度，但要連網與金鑰。下面列出各自適合的情況與限制。

- **自己寫正規表示式**：不用相依套件，格式固定的資料（例如自家表單）可能就夠用。但行政區名稱裡可能有「鎮」「市」：用「遇到鄉、鎮、市、區就切」的規則，`高雄市前鎮區` 會被切成「前鎮」，`臺南市新市區` 會被切成「新市」；改制前的縣名、錯字路名、全形數字與中文數字也都要自己處理。`PostalAddress.Parse` 用郵局資料裡的行政區名稱比對，這兩個例子都切得對。
- **地圖服務的地理編碼 API**：除了拆解，還能給經緯度。要連網、需要 API 金鑰，多半依用量計費；拆出來的欄位依各服務自己的格式，不一定對應台灣的巷、弄、衖。
- **TaiwanUtilities 的 `PostalAddress`**：離線，依中華郵政的資料正規化與驗證，認得巷、弄、衖、之幾號、樓之幾與地下樓層。不提供經緯度；解析只看字面，地址是否存在要另外驗證。

## 資料從哪裡來？ {#data-source}

解析與驗證時用來比對的縣市、行政區、路名與村里名稱，以及路名錯字和村里別名的對照，都來自中華郵政的 3+3 郵遞區號資料。這份資料跟郵遞區號查詢用的是同一份，依中華郵政股份有限公司「3+3 郵遞區號」公開授權聲明使用，資料有變動時隨套件更新。

- 資料的下載位置、授權與版本：見[郵遞區號資料從哪裡來](/zipcode#data-source)。
- 授權條件：見常見問題的[可以商用嗎](/faq#commercial-use)。

## 還有哪些相關功能？ {#related}

拆解好的 `PostalAddress` 可以直接拿去查郵遞區號或轉成英文地址：`ZipCode.Find` 查 6 碼的 3+3 郵遞區號，`ToEnglish()` 依中華郵政的格式輸出英文地址，路名用官方英譯。地址查不到、資料多久更新等問題，集中在常見問題頁。

:::cards
- [3+3 郵遞區號查詢](/zipcode) 用地址查 6 碼的 3+3 郵遞區號，打到一半的地址也能列出候選。 `ZipCode`
- [地址中翻英](/address-english) 依中華郵政格式輸出英文地址，路名用官方英譯。 `PostalAddress.ToEnglish()`
- [常見問題](/faq#address-not-found) 地址查不到怎麼辦、資料多久更新、能不能商用。
:::
