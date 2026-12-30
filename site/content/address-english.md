---
title: C# 地址中翻英：中華郵政格式的英文地址
description: 用 C# 把台灣中文地址轉成中華郵政格式的英文地址，路名用中華郵政的官方英譯，例如「臺北市中正區忠孝東路一段1號5樓」轉成「5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City」；離線執行，查不到官方英譯時回傳 null。
path: /address-english
order: 21
---
# 地址中翻英

`PostalAddress.ToEnglish()` 把台灣的中文地址轉成中華郵政格式的英文地址，路名、村里、行政區與縣市都用中華郵政的官方英譯，離線就能批次產生國際郵件或寄件標籤上的英文地址。

## 怎麼用 C# 把中文地址翻成英文？ {#quick-start}

先用 `PostalAddress.Parse` 或 `TryParse` 解析中文地址，再呼叫 `ToEnglish()`。結果由小到大排列：室、樓、號、衖、弄、巷、段與路名、行政區、縣市，路名用中華郵政的官方英譯。查不到官方英譯時回傳 `null`，不會丟例外，也不會自己拼音。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 轉成英文地址
using TaiwanUtilities;

PostalAddress address = PostalAddress.Parse("臺北市中正區忠孝東路一段1號5樓");
string? english = address.ToEnglish();
// "5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City"
```

## 該用哪個方法？ {#api-overview}

地址中翻英只有一個方法：在解析好的 `PostalAddress` 上呼叫 `ToEnglish()`，回傳 `string?`。輸入不一定是地址時，先用 `TryParse` 解析；要在英文地址後面附上郵遞區號，另外呼叫 `ZipCode.Find`，兩者吃的是同一個中文地址字串。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 解析中文地址，不是地址就丟例外 | [`PostalAddress.Parse(string)`](/api/postal-address#parse-string) | `PostalAddress` |
| 解析使用者輸入，失敗回傳 false | [`PostalAddress.TryParse(string?, out PostalAddress?)`](/api/postal-address#try-parse-string-postal-address) | `bool` |
| 轉成英文地址 | [`PostalAddress.ToEnglish()`](/api/postal-address#to-english) | `string?` |
| 取得 6 碼郵遞區號 | [`ZipCode.Find(string)`](/api/zip-code#find-string) | `ZipCodeResult` |

解析見[台灣地址解析](/address)，郵遞區號見[3+3 郵遞區號查詢](/zipcode)。2.x 的 `ZipCode.ToEnglishAddress` 在 3.0 已經移除，改法見[從 2.x 升級要改什麼](/faq#upgrade-from-2x)。

## 英文地址的格式是什麼？ {#format}

`ToEnglish()` 把地址各層由小到大排列，用逗號加空白分隔：室、樓、號、衖、弄、巷、段與路名、行政區、縣市。室、樓、號用 `Rm. 502`、`5F.`、`No. 1` 這類縮寫，「之幾」寫成連字號；段、路名、行政區與縣市用中華郵政資料裡的官方英譯，套件不自己翻譯或拼音。

```csharp 巷弄與附號
string? english = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號5樓之3").ToEnglish();
// "5F.-3, No. 1-2, Aly. 3, Ln. 217, Sec. 3, Zhongxiao E. Rd., Da'an Dist., Taipei City"
```

| 中文 | 英文輸出 | 例子 |
|---|---|---|
| 室 | `Rm.` | `502室` → `Rm. 502` |
| 樓、樓之幾 | `F.`，之幾寫成連字號 | `5樓之3` → `5F.-3` |
| 地下樓層 | 樓層前加 `B` | `地下1樓之3` → `B1F.-3` |
| 號、之幾號 | `No.`，之幾寫成連字號 | `1之2號` → `No. 1-2` |
| 衖 | `Sub-Alley` | `48衖` → `Sub-Alley 48` |
| 弄 | `Aly.` | `3弄` → `Aly. 3` |
| 巷 | `Ln.` | `217巷` → `Ln. 217` |
| 段與路名 | 官方英譯 | `忠孝東路三段` → `Sec. 3, Zhongxiao E. Rd.` |
| 行政區與縣市 | 官方英譯 | `大安區` → `Da'an Dist.` |
| 村里 | 官方英譯，只在沒有路名時輸出 | `木柵里` → `Muzha Vil.` |
| 鄰 | `Neighborhood`，跟村里一起輸出，有路名時省略 | `10鄰` → `Neighborhood 10` |
| 地名（沒有路名時） | 郵局資料有收錄時用官方英譯 | `再興` → `Zaixing` |
| 臨時門牌 | 只輸出號碼，不標出「臨」 | `臨1號` → `No. 1` |

室、衖、鄰的英文照中華郵政的[地址英譯寫法](https://www.post.gov.tw/post/internet/Postal/sz_a_e_ta1.jsp)；地下樓層在那份說明裡沒有寫法，套件寫成 `B1F.` 這種格式。

```csharp 室、衖與地下樓層
string? room = PostalAddress.Parse("臺北市信義區市府路1號5樓502室").ToEnglish();
// "Rm. 502, 5F., No. 1, Shifu Rd., Xinyi Dist., Taipei City"

string? subAlley = PostalAddress.Parse("桃園市中壢區龍岡路三段243巷53弄48衖15號").ToEnglish();
// "No. 15, Sub-Alley 48, Aly. 53, Ln. 243, Sec. 3, Longgang Rd., Zhongli Dist., Taoyuan City"

string? basement = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號地下1樓之3").ToEnglish();
// "B1F.-3, No. 1-2, Aly. 3, Ln. 217, Sec. 3, Zhongxiao E. Rd., Da'an Dist., Taipei City"
```

`ToEnglish()` 用[正規化](/address#normalization)之後的欄位查官方英譯，所以舊縣名與郵局資料收錄的錯字路名，輸出的是現行名稱與正確路名的英譯。

```csharp 舊縣名與錯字路名
string? legacy = PostalAddress.Parse("台北縣板橋市文化路一段1號").ToEnglish();
// "No. 1, Sec. 1, Wenhua Rd., Banqiao Dist., New Taipei City"

string? typo = PostalAddress.Parse("臺北市信義區嘉與街1號").ToEnglish();
// "No. 1, Jiaxing St., Xinyi Dist., Taipei City"
```

## 沒有路名的地址怎麼翻？ {#village}

地址沒有路名時，`ToEnglish()` 先找郵局資料收錄的地名，例如高雄市阿蓮區的 `再興` 輸出 `Zaixing`；找不到才改用官方村里英譯放在路名的位置，例如 `木柵里` 輸出 `Muzha Vil.`，鄰接在村里前面，村里必須完整對上該行政區的資料。地址寫了路名就只用路名，村里與鄰都不輸出。

```csharp 沒有路名的地址
string? village = PostalAddress.Parse("臺北市文山區木柵里10鄰5號").ToEnglish();
// "No. 5, Neighborhood 10, Muzha Vil., Wenshan Dist., Taipei City"

string? place = PostalAddress.Parse("高雄市阿蓮區再興23號").ToEnglish();
// "No. 23, Zaixing, Alian Dist., Kaohsiung City"
```

## 什麼時候回傳 null？ {#null}

`ToEnglish()` 找不到官方英譯時回傳 `null`，有三種情況：缺少縣市或行政區；地址有路名，但該行政區的資料裡查不到這條路，或這條路沒有官方英譯；地址沒有路名，地名不在郵局資料裡，村里也對不上。有路名卻查不到時，不會改用村里的英譯。

```csharp 回傳 null 的情況
// 沒寫行政區
string? noDistrict = PostalAddress.Parse("臺北市忠孝東路一段1號").ToEnglish(); // null

// 查不到路名
string? unknownRoad = PostalAddress.Parse("臺北市信義區不存在路1號").ToEnglish(); // null

// 有路名但查不到，不會改用木柵里的英譯
string? roadFirst = PostalAddress.Parse("臺北市文山區木柵里不存在路5號").ToEnglish(); // null

// 沒有路名，也沒有收錄的地名，村里也對不上
string? unknownVillage = PostalAddress.Parse("臺北市文山區火星里5號").ToEnglish(); // null
```

字串根本不是地址時，`Parse` 會先丟出 `FormatException`，輪不到 `ToEnglish()`；輸入來自使用者時用 `TryParse`。

## 怎麼加上郵遞區號？ {#zip-code}

`ToEnglish()` 的結果只到縣市，不含郵遞區號與國名。中華郵政的[國際郵件橫式信封書寫方式](https://www.post.gov.tw/post/internet/Postal/index.jsp?ID=21003)把郵遞區號寫在縣市之後，國名另起一行；6 碼郵遞區號可以用 `ZipCode.Find` 查出來，接在英文地址後面。

```csharp 英文地址加上郵遞區號
string text = "臺北市中正區忠孝東路一段1號5樓";

if (PostalAddress.TryParse(text, out PostalAddress? address)
    && address.ToEnglish() is string english
    && ZipCode.Find(text) is ZipCodeFoundResult found)
{
    Console.WriteLine($"{english} {found.ZipCode}");
    // 5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City 100231
}
```

## 要注意 {#pitfalls}

英文地址最常出問題的地方，是直接使用可能為 `null` 的結果，以及以為每個中文欄位都會翻出來。`ToEnglish()` 不標出臨時門牌，有路名時也不輸出鄰，結果不含郵遞區號，也不檢查門牌是否存在。使用前先判斷 `null`，缺的部分再對照中華郵政的英譯網頁補上。

- **不檢查 `null` 就使用結果**：查不到官方英譯時 `ToEnglish()` 回傳 `null`，直接串接字串會少掉整段地址，呼叫它的方法會丟出 `NullReferenceException`。先判斷 `null`，再請使用者確認行政區與路名，或改到中華郵政的英譯網頁查詢。
- **地址有臨時門牌，或有路名又寫了鄰**：這些部分不會出現在結果裡，例如 `市府路臨1號` 只輸出 `No. 1`，看不出是臨時門牌；`留侯里3鄰文化路一段1號5樓之3` 輸出 `5F.-3, No. 1, Sec. 1, Wenhua Rd., Banqiao Dist., New Taipei City`，村里與鄰都省略。需要標出臨時門牌時，用中華郵政的中文地址英譯網頁查完整寫法。
- **期待結果含郵遞區號或國名**：結果只到縣市。用 `ZipCode.Find` 補上郵遞區號（見[怎麼加上郵遞區號](/address-english#zip-code)），國際郵件另起一行寫國名。
- **以為 `ToEnglish()` 會驗證地址**：它只查路名的英譯，不檢查門牌是否在投遞範圍內，例如 `臺北市信義區富陽街200號` 的門牌其實在大安區，照樣輸出 `No. 200, Fuyang St., Xinyi Dist., Taipei City`。要確認地址存在，先用 `ZipCode.ValidateAddress`。

## 跟其他做法比較 {#comparison}

把台灣地址翻成英文，常見的做法有中華郵政的中文地址英譯網頁、中華郵政的英譯 Web Service、一般翻譯工具，以及自己維護中英對照表。這幾種做法的差別，在於結果是否照中華郵政的官方英譯、能不能從程式批次處理，以及要不要連網與申請。

- **中華郵政的[中文地址英譯](https://www.post.gov.tw/post/internet/Postal/index.jsp?ID=207)網頁**：官方結果，可以填巷、弄、號、樓、室，鄰與衖也有英譯。要逐欄選擇並輸入驗證碼，一次查一筆，適合人工查詢；中華郵政說明這項查詢著重在信件能送達。
- **中華郵政的「中文地址英譯 Web Service」**：程式可以呼叫官方服務。要寄送書面申請書並登記 1 組固定 IP，每次查 1 筆，不定期維護時暫停服務；申請書註明結果供交寄郵件英文書寫參考，勿作其他用途書寫依據。申請書在[中華郵政下載專區](https://www.post.gov.tw/post/internet/Download/all_list.jsp?ID=2201)。
- **一般翻譯工具（線上翻譯、生成式 AI）**：什麼文字都能丟，不用申請。但它們不是照中華郵政的路名英譯翻譯，路名可能被意譯或拼成別的拼音，順序與縮寫也不一定照郵局的寫法，同一個地址每次的結果也可能不同。
- **自己維護中英對照表**：中華郵政下載專區也有路街與村里的中英對照檔，可以自己做查表。段、巷弄、門牌的格式，以及每次資料更新，都要自己處理。
- **TaiwanUtilities 的 `ToEnglish()`**：離線、可以批次處理，路名、村里、行政區與縣市用官方英譯，查不到就回傳 `null`，不會自己拼音。室、衖與地下樓層都會輸出，鄰只在沒有路名的村里地址輸出；不標出臨時門牌，結果不含郵遞區號與國名。

## 資料從哪裡來？ {#data-source}

英文的路名、村里、行政區與縣市名稱，跟郵遞區號一樣取自中華郵政官網下載專區的「3+3郵遞區號應用系統」安裝檔，依中華郵政股份有限公司「3+3 郵遞區號」公開授權聲明使用，資料有變動時隨套件更新。室、樓、號、衖、弄、巷的英文寫法由套件依固定格式組成，用語照中華郵政的地址英譯寫法。

- 資料的下載位置、授權與版本：見[郵遞區號資料從哪裡來](/zipcode#data-source)。
- 授權條件：見常見問題的[可以商用嗎](/faq#commercial-use)。

## 還有哪些相關功能？ {#related}

英文地址建立在地址解析上，郵遞區號另有查詢功能：`PostalAddress.Parse` 把中文地址拆成縣市、路、巷、號、樓，`ZipCode.Find` 查 6 碼的 3+3 郵遞區號。查不到地址、資料多久更新、能不能商用等問題，集中在常見問題頁。

:::cards
- [台灣地址解析](/address) 把地址拆成縣市、路、巷、號、樓，並檢查縣市、行政區與路名是否存在。 `PostalAddress`
- [3+3 郵遞區號查詢](/zipcode) 用地址查 6 碼的 3+3 郵遞區號，打到一半的地址也能列出候選。 `ZipCode`
- [常見問題](/faq#address-not-found) 地址查不到怎麼辦、資料多久更新、能不能商用。
:::
