---
title: C# 3+3 郵遞區號查詢：離線、免申請
description: 用 C# 從地址查中華郵政 3+3 郵遞區號。資料內嵌在 TaiwanUtilities 套件裡，執行期不連網，也不需要申請中華郵政的介接服務；同一份資料還能驗證地址、說明查不到的原因，並替打到一半的地址列出候選路段。
path: /zipcode
order: 10
nav: 郵遞區號
types: ZipCode, ZipCodeResult, ZipCodeFoundResult, ZipCodeNotFoundResult, PostalDatabaseVersionInfo
---
# 3+3 郵遞區號查詢

`ZipCode.Find` 讓 .NET 程式從地址查出中華郵政的 6 碼 3+3 郵遞區號，資料編在套件裡，[執行期不連網](/faq#offline)，也不需要向中華郵政申請介接服務。

## 怎麼用 C# 查 3+3 郵遞區號？ {#quick-start}

從 NuGet 安裝 TaiwanUtilities，再把地址字串傳給 `ZipCode.Find`。查到時回傳 `ZipCodeFoundResult`，它的 `ZipCode` 屬性是 6 碼的 3+3 郵遞區號，`ZipCode3` 是前 3 碼；查不到時回傳 `ZipCodeNotFoundResult`。兩種情況都不會丟例外，也不會回傳 null，用模式比對分辨即可。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 查郵遞區號
using TaiwanUtilities;

ZipCodeResult result = ZipCode.Find("台北市信義區市府路1號");

if (result is ZipCodeFoundResult found)
{
    Console.WriteLine(found.ZipCode);           // 110204
    Console.WriteLine(found.ZipCode3);          // 110
    Console.WriteLine(found.NormalizedAddress); // 臺北市信義區市府路1號
}
```

「台」或「臺」、全形數字、逗號與空白都不影響結果，`NormalizedAddress` 是[正規化](/address#normalization)後的地址。

## 該用哪個型別與方法？ {#api-overview}

郵遞區號的入口是靜態類別 `ZipCode`：`Find` 查郵遞區號，`ValidateAddress` 在查不到時說明原因，`GetSuggestions` 替打到一半的地址列出候選路段，`DataVersion` 回報內嵌資料的版本。這些成員背後是唯讀的靜態資料，可以從多個執行緒同時呼叫。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 從地址查 3+3 郵遞區號 | [`ZipCode.Find(string)`](/api/zip-code#find-string) | `ZipCodeResult` |
| 檢查地址，並說明查不到的原因 | [`ZipCode.ValidateAddress(string)`](/api/zip-code#validate-address-string) | `PostalValidationResult` |
| 替打到一半的地址列出候選路段 | [`ZipCode.GetSuggestions(string, int)`](/api/zip-code#get-suggestions-string-int) | `IReadOnlyList<PostalAddressSuggestion>` |
| 查內嵌資料的版本 | [`ZipCode.DataVersion`](/api/zip-code#data-version) | `PostalDatabaseVersionInfo` |
| 把地址拆成縣市、路、號、樓 | [`PostalAddress.Parse(string)`](/api/postal-address#parse-string) | `PostalAddress` |

`ZipCodeResult` 只有 `ZipCodeFoundResult` 與 `ZipCodeNotFoundResult` 兩種子型別，組件外無法再加第三種。兩種都有 `OriginalAddress`（傳入的字串）、`NormalizedAddress`（正規化後的地址）與 `Address`（拆解後的 [`PostalAddress`](/address)）。`ZipCodeNotFoundResult` 沒有其他屬性，`ZipCodeFoundResult` 另外有：

| 屬性 | 型別 | 說明 |
|---|---|---|
| `ZipCode` | `string` | 3+3 共 6 碼的郵遞區號 |
| `ZipCode3` | `string` | 前 3 碼，是負責投遞的郵局區號，多半和行政區相同 |
| `MatchedScope` | `string` | 比對到的投遞範圍 |
| `Department` | `string?` | 大宗收件單位或大樓名稱，例如市府路1號是 `台北市政府`；一般門牌是 `null` |
| `Office` | `string?` | 負責投遞的郵局與投遞區段 |

## 3+3 郵遞區號怎麼決定？ {#how-it-works}

3+3 郵遞區號共 6 碼，前 3 碼大致對應行政區，後 3 碼由中華郵政依路段、巷弄、門牌的單雙號與號碼範圍細分，少數大樓再依樓層分。所以同一條街的不同門牌，甚至同一棟的不同樓層，郵遞區號都可能不同。`Find` 會用地址的路名、巷弄、門牌與樓層比對中華郵政的投遞規則，找出符合的那一條。

```csharp 同一條街的單雙號與樓層
string? ZipOf(string address)
{
    return ZipCode.Find(address) is ZipCodeFoundResult found ? found.ZipCode : null;
}

string? odd = ZipOf("臺北市信義區富陽街1號");    // "110004"（單號）
string? even = ZipOf("臺北市信義區富陽街2號");   // "110003"（雙號）
string? none = ZipOf("臺北市信義區富陽街200號"); // null（信義區只到 94 號，之後的門牌屬於大安區）

string? firstFloor = ZipOf("臺北市大同區承德路三段83號1樓"); // "103247"（83號 1 樓另有區號）
string? fifthFloor = ZipOf("臺北市大同區承德路三段83號5樓"); // "103045"（其他樓層照門牌）
string? noFloor = ZipOf("臺北市大同區承德路三段83號");      // "103045"（沒寫樓層就照門牌）
```

查詢前地址會先[正規化](/address#normalization)，所以改制前的縣名與郵局資料收錄的錯字路名也查得到：`台北縣板橋市文化路一段1號` 和 `新北市板橋區文化路一段1號` 查到的是同一個郵遞區號。同一條路跨兩個行政區時，各區只收自己那一段的門牌，所以 `富陽街200號` 要寫 `大安區` 才查得到。

投遞規則有時互相重疊，例如一棟大樓的範圍和整段路的單號範圍涵蓋同一個門牌。這時 `Find` 先選起點或迄點就寫著這個門牌的規則，`學成路351號` 用「單 351號以下」，不用大樓的「單 305號至 361號」；都沒寫到時選範圍最窄的規則。同一個門牌有兩個大宗收件單位、郵遞區號不同時，選數字小的。少數門牌的官方答案從公開的投遞規則推不出來，例如同一門牌的大宗收件單位、郵局依門牌另外分段的路，這些門牌依中華郵政官方查詢的答案另外列表，查詢時先比；官方查不到 3+3 的門牌，`Find` 也查不到。向官方查過的 250 個地址，查到的都和官方答案一致；沒查過的門牌仍可能和官方不同。

## 怎麼驗證地址、知道查不到的原因？ {#validate}

`ZipCode.ValidateAddress` 和 `Find` 查的是同一份資料，差別在查不到時會說明原因：縣市、行政區、路名或門牌哪一層出了問題，並附上可以直接顯示給使用者的中文說明。表單送出前用它檢查地址，就能告訴使用者該改哪裡。

```csharp 驗證地址
PostalValidationResult ok = ZipCode.ValidateAddress("台北市信義區市府路1號");
// ok.IsValid: true
// ok.ZipCode: "110204"

PostalValidationResult bad = ZipCode.ValidateAddress("臺北市信義區富陽街200號");
// bad.IsValid: false
// bad.FailureReason: PostalValidationFailureReason.NumberOutOfRange
// bad.Messages[0]: "門牌號碼不在任何投遞規則範圍內"
```

結果 `PostalValidationResult` 的各個屬性、`FailureReason` 的六個值，以及會得到每個值的輸入，列在[台灣地址解析的驗證段落](/address#validate)。

## 怎麼做地址自動完成？ {#suggestions}

`ZipCode.GetSuggestions` 接受打到一半的地址，從縣市名稱開始比對，回傳名稱相符的路段與郵遞區號，最多 `maxResults` 筆，預設 10 筆。「台」與「臺」視為同一個字。輸入是空白、沒有從縣市開始，或找不到相符的路段時，回傳空清單。

```csharp 地址自動完成
IReadOnlyList<PostalAddressSuggestion> suggestions =
    ZipCode.GetSuggestions("台北市中正區中", maxResults: 5);

foreach (PostalAddressSuggestion suggestion in suggestions)
{
    Console.WriteLine($"{suggestion.AddressText} {suggestion.ZipCode}");
}
// 第一行：臺北市中正區中山北路一段 100009
```

每筆候選是 `PostalAddressSuggestion`：`AddressText` 是候選路段，`ZipCode` 是這個路段在資料裡第一條投遞規則的郵遞區號，`Address` 是拆解後的 `PostalAddress`。一個路段常有好幾個郵遞區號，使用者選好路段、補上門牌之後，要再用 `Find` 查確切的郵遞區號。

## 要注意 {#pitfalls}

使用 `ZipCode` 時，問題多半出在把查詢結果當成一定查得到，或地址寫得不夠完整就直接拿結果寄件。自動完成的候選只到路段，不能代替門牌查詢。寄件前要用模式比對處理查不到的情況，並確認地址寫到行政區與門牌。

- **把結果直接轉型成 `ZipCodeFoundResult`**：`(ZipCodeFoundResult)ZipCode.Find(text)` 在查不到時丟出 `InvalidCastException`。改用 `is ZipCodeFoundResult found` 模式比對，查不到的分支另外處理。
- **地址只寫到路名**：整條路只有一個郵遞區號時查得到，例如 `高雄市旗津區東沙` 是 `817001`；路依門牌分成好幾個郵遞區號時查不到，`ZipCode.Find("臺北市信義區市府路")` 會回傳 `ZipCodeNotFoundResult`。寄件前要求填門牌，或先用 `ValidateAddress` 檢查，沒有門牌會得到 `NumberRuleMismatch`。
- **地址沒寫行政區**：`臺北市忠孝東路一段1號` 查不到，`ValidateAddress` 回報的是 `RoadNotFound`，不會指出缺了行政區。地址要寫到鄉鎮市區；表單可以先讓使用者選縣市與行政區。
- **把候選的 `ZipCode` 直接拿來寄件**：`GetSuggestions("台北市信義區富陽")` 回傳的候選 `臺北市信義區富陽街` 帶的是 `110004`，但富陽街雙號的郵遞區號是 `110003`。等使用者補上門牌，再用 `Find` 查一次。
- **從行政區或路名開始自動完成**：`GetSuggestions("信義區市府")` 回傳空清單，因為比對從縣市名稱開始。輸入框先讓使用者選縣市，或要求從縣市開始輸入。
- **以為開頭寫的郵遞區號會被採用**：`Find` 會略過地址開頭的 3 碼或 6 碼郵遞區號與「臺灣」「臺灣省」「中華民國」，只照地址查。寫的郵遞區號和查到的不一致時，`ValidateAddress` 仍然通過，但 `Messages` 多一則說明，例如 `242新北市新莊區五工路1號` 查到的是 `248016`：新莊區的區號是 242，這段路由 248 的郵局投遞。舊的 3+2 五碼目前不處理，開頭寫五碼會查不到。
- **等 `ValidateAddress` 給候選地址**：目前的版本不會填 `PostalValidationResult.Suggestions`，它一律是空清單。候選地址請呼叫 `GetSuggestions`。

## 跟其他做法比較 {#comparison}

在程式裡取得 3+3 郵遞區號，除了本套件，還可以用中華郵政網站的查詢頁、中華郵政的 Web Service 介接，或自己下載中華郵政的資料維護對照表。這幾種做法的差別，在於要不要連網與申請、一次能查幾筆，以及資料由誰負責更新。

- **中華郵政網站的[郵遞區號查詢](https://www.post.gov.tw/post/internet/Postal/index.jsp?ID=208)**：官方結果，不用安裝。要在網頁上逐欄選擇縣市、行政區與路名，適合人工偶爾查幾筆，不適合從程式呼叫。
- **中華郵政的「3+3 郵遞區號查詢 Web Service」**：程式可以呼叫中華郵政的線上服務。要寄送書面申請書並登記 1 組固定 IP，每次只查 1 筆地址，不定期維護時暫停服務；申請書建議大量查詢改用 Windows 版的「3+3郵遞區號應用系統」轉碼軟體。申請書在[中華郵政下載專區](https://www.post.gov.tw/post/internet/Download/all_list.jsp?ID=2201)。
- **自己下載資料、維護對照表**：資料格式與更新時機自己掌握。但單雙號、號碼範圍與巷弄的比對規則要自己寫，中華郵政改版時也要跟著改。
- **TaiwanUtilities 的 `ZipCode`**：離線、免申請，可以在 .NET 程式裡大量查詢，查不到時說明原因。資料隨套件發佈，要[升級套件](/faq#data-freshness)才拿得到新資料；結果是依中華郵政的投遞規則比對出來的（少數門牌用事先記下的官方查詢答案），不是即時查詢中華郵政線上服務的回應。

## 資料從哪裡來？ {#data-source}

郵遞區號資料取自中華郵政官網下載專區的「3+3郵遞區號應用系統」安裝檔，依中華郵政股份有限公司「3+3 郵遞區號」公開授權聲明使用。CI 每月 2 日檢查，資料有變動才編進套件發佈新版。內嵌哪一版以 `ZipCode.DataVersion` 為準，本網站不寫資料日期。

```csharp 查資料版本
PostalDatabaseVersionInfo version = ZipCode.DataVersion;
string date = version.Version;   // 資料產生的日期，格式 yyyy-MM-dd
int rules = version.RecordCount; // 投遞規則的筆數
```

- 安裝檔與授權聲明全文都在[中華郵政下載專區](https://www.post.gov.tw/post/internet/Download/all_list.jsp?ID=2201)。
- 投遞規則推不出官方答案的少數門牌，答案取自中華郵政[全國標準郵遞地址服務平臺](https://nsda.post.gov.tw/Frontend/StandardAddressTransition)的「標準郵遞地址轉換」查詢，列在 GitHub 上的 [tools/postal/Postal.Builder/OfficialAnswers.tsv](https://github.com/orlys/TaiwanUtilities/blob/main/tools/postal/Postal.Builder/OfficialAnswers.tsv)，表頭寫著查詢日期。
- 授權條件：見常見問題的[可以商用嗎](/faq#commercial-use)。
- 更新頻率：見常見問題的[內嵌的資料會不會過時](/faq#data-freshness)。

## 還有哪些相關功能？ {#related}

郵遞區號查詢用到的地址拆解與英文地址各有專頁：`PostalAddress.Parse` 把地址拆成縣市、路、巷、號、樓，`ToEnglish()` 依中華郵政的格式輸出英文地址。地址查不到怎麼辦、資料多久更新、能不能商用，集中在常見問題頁。

:::cards
- [台灣地址解析](/address) 把地址拆成縣市、路、巷、號、樓，並檢查縣市、行政區與路名是否存在。 `PostalAddress`
- [地址中翻英](/address-english) 依中華郵政格式輸出英文地址，路名用官方英譯。 `PostalAddress.ToEnglish()`
- [常見問題](/faq#address-not-found) 地址查不到怎麼辦、資料多久更新、能不能商用。
:::
