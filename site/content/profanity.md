---
title: C# 中文髒話過濾：偵測與遮蔽不雅字詞
description: 用 C# 偵測並遮蔽中文髒話與性相關的粗話，認得國語與閩南語用字，也抓得到同音字、全形字與中間穿插符號的寫法。判斷時看字在句子裡怎麼用，「操場」「幹部」這類一般用字不會被遮；全靠規則，會漏抓也會誤判。
path: /profanity
order: 60
nav: 髒話過濾
types: ChineseProfanity, ChineseProfanityMode, ProfanityReplacementCharacters
---
# 中文髒話過濾

`ChineseProfanity.Contains` 判斷文字裡有沒有髒話，`ChineseProfanity.Replace` 把髒話換成同樣長度的「○」，其餘文字原樣保留。

## 怎麼用 C# 偵測與遮蔽中文髒話？ {#quick-start}

從 NuGet 安裝 TaiwanUtilities，用 `ChineseProfanity.Contains` 判斷有沒有髒話，用 `ChineseProfanity.Replace` 遮蔽。遮蔽後的字串長度不變，預設換成「○」，也可以指定其他字元。詞庫與規則都編在套件裡，判斷時不連網；`null` 或空白的輸入不算有髒話。

```shell 安裝指令
dotnet add package TaiwanUtilities
```

```csharp 偵測與遮蔽
using TaiwanUtilities;

bool hit = ChineseProfanity.Contains("靠北，又塞車了");          // true
string? masked = ChineseProfanity.Replace("靠北，又塞車了");     // "○○，又塞車了"
string? stars = ChineseProfanity.Replace("靠北，又塞車了", '*'); // "**，又塞車了"

bool road = ChineseProfanity.Contains("車子靠北邊走");           // false（「靠北邊」是方向）
bool field = ChineseProfanity.Contains("今天在操場跑步三圈");    // false
```

## 該用哪個型別與方法？ {#api-overview}

入口是靜態類別 `ChineseProfanity`，只有 `Contains` 與 `Replace` 兩組方法，各自可以多傳一個 `ChineseProfanityMode` 指定有歧義的用語怎麼處理，預設是 `Strict`。`Contains` 只判斷、不修改文字，要遮蔽就呼叫 `Replace`；遮蔽字元可以用 `ProfanityReplacementCharacters` 的常數，也可以傳任何 `char`。

| 需求 | 呼叫 | 回傳 |
|---|---|---|
| 判斷有沒有髒話 | [`ChineseProfanity.Contains(string?)`](/api/chinese-profanity#contains-string) | `bool` |
| 指定模式判斷 | [`ChineseProfanity.Contains(string?, ChineseProfanityMode)`](/api/chinese-profanity#contains-string-chinese-profanity-mode) | `bool` |
| 用「○」遮蔽 | [`ChineseProfanity.Replace(string?)`](/api/chinese-profanity#replace-string) | `string?` |
| 用指定字元遮蔽 | [`ChineseProfanity.Replace(string?, char)`](/api/chinese-profanity#replace-string-char) | `string?` |
| 指定模式遮蔽 | [`ChineseProfanity.Replace(string?, ChineseProfanityMode)`](/api/chinese-profanity#replace-string-chinese-profanity-mode)、[`ChineseProfanity.Replace(string?, char, ChineseProfanityMode)`](/api/chinese-profanity#replace-string-char-chinese-profanity-mode) | `string?` |
| 現成的遮蔽字元 | [`ProfanityReplacementCharacters.WhiteCircle`](/api/profanity-replacement-characters#white-circle)（○）、[`ProfanityReplacementCharacters.HalfWidthAsterisk`](/api/profanity-replacement-characters#half-width-asterisk)（*）、[`ProfanityReplacementCharacters.FullWidthAsterisk`](/api/profanity-replacement-characters#full-width-asterisk)（＊） | `char` |

`Replace` 收到 `null` 回傳 `null`，沒有髒話時回傳原字串。傳入未定義的 `ChineseProfanityMode` 值會丟 `ArgumentOutOfRangeException`。

## 會偵測哪些詞與寫法？ {#coverage}

偵測範圍是 18 禁等級的過濾：罵人的話與性相關的粗話都算，國語與閩南語用字都有，也收了英文的常見髒話。判斷前會先把全形字換成半形、英文字母統一大小寫、常見的簡體字換成繁體，並跳過夾在中間的符號與空白，所以同音字與刻意穿插符號的寫法也抓得到。

```csharp 規避的寫法
bool homophone = ChineseProfanity.Contains("靠杯喔");    // true（同音字）
bool dotted = ChineseProfanity.Contains("靠.北");        // true（中間穿插符號）
string? masked = ChineseProfanity.Replace("靠 北啦");    // "○○○啦"（夾在中間的空白一起遮掉）
bool cadre = ChineseProfanity.Contains("幹部開會");      // false（一般用字）
```

同一個字是不是髒話，要看它在句子裡怎麼用：「幹部」「操場」是一般用字，套件用一份安全詞清單排除這類詞。指控或評價類的詞只在當面罵人的句型裡命中，例如「瘋子」要寫成「你這個瘋子」才算。注音寫法大多抓不到，例如「靠ㄅㄟ」不會命中。

## Strict 和 Lenient 怎麼選？ {#modes}

有些用語可以是髒話，也可以是一般用法，例如「幹」也有「做」的意思。看不出是哪一種時，`Strict`（預設）寧可錯殺，漏掉的少，但會遮到一些正常句子；`Lenient` 有證據才遮，誤遮的機會低，但會漏掉沒有明顯標記的罵法。明確的髒話與明確的一般用法，兩種模式結果相同。

```csharp 兩種模式
bool strict = ChineseProfanity.Contains("這件事誰來幹");                                // true
bool lenient = ChineseProfanity.Contains("這件事誰來幹", ChineseProfanityMode.Lenient); // false

// 明確的髒話，兩種模式都會命中
bool both = ChineseProfanity.Contains("幹，好煩", ChineseProfanityMode.Lenient);        // true
```

| 模式 | 看不出來的時候 | 適合 |
|---|---|---|
| `Strict`（預設） | 當成髒話遮掉 | 不能漏的場合，例如公開顯示的留言、暱稱 |
| `Lenient` | 放過，有證據才遮 | 誤遮的代價比漏掉高的場合，例如會提到「母狗」「母豬」這類動物的寵物、畜牧內容 |

`Strict` 命中的範圍一定包含 `Lenient` 命中的範圍。以單獨的「幹」為例，在另外請語言模型撰寫的驗收句子上（該遮與不該遮的各約 200 句），`Strict` 抓到 100% 該遮的句子，但誤判 41% 不該遮的句子；`Lenient` 抓到 88%，誤判 0%。

## 準確度怎麼樣？ {#accuracy}

過濾全靠規則，會漏抓，也會誤判。2026 年 11 月 29 日以 `Strict` 模式在公開的論壇語料上量測：含不雅用語的句子抓到 99.2%；標為「非侮辱」的留言有 2.98% 被命中，其中一部分確實帶有粗話，只是沒有在罵人。之後幾次調整規則，數字有小幅變動。

- 語料是國立臺灣海洋大學自然語言處理實驗室整理的兩份 PTT 與 Twitch 留言：TOCP 逐詞標註不雅用語，TOCAB 標註是否為侮辱性言論。
- 標為「侮辱」的留言只命中 53.0%：不帶髒字的人身攻擊不在偵測範圍內。
- 論壇留言罵人的比例遠高於一般文字，換到客服或商品評論，誤判與漏判的比例不一定相同。
- 量測方式、各詞的取捨與已知的限制，寫在 GitHub 上的 [docs/PROFANITY_FALSE_POSITIVE_REVIEW.md](https://github.com/orlys/TaiwanUtilities/blob/main/docs/PROFANITY_FALSE_POSITIVE_REVIEW.md)。

## 要注意 {#pitfalls}

髒話過濾的問題多半出在把結果當成絕對正確：`Strict` 會遮到正常句子，沒有髒字的人身攻擊也抓不到。遮蔽後的文字只適合顯示，不要拿來取代原文；模式值從設定檔讀進來時，也要先確認是定義過的值。

- **用 `Contains` 直接擋下整則留言**：`Strict` 模式下「這件事誰來幹」也會命中，整則擋掉會誤傷正常的留言。改用 `Replace` 只遮蔽命中的字，或改用 `Lenient`；要拒絕整則內容時，加上人工複審。
- **把遮蔽後的文字存回資料庫**：原文就找不回來了，新版套件調整詞庫後也無法重新判斷。資料庫存原文，顯示時再呼叫 `Replace`。
- **拿它判斷有沒有人身攻擊**：它只看髒話與粗話，「你很沒用」這類不帶髒字的攻擊不會命中。需要判斷惡意言論時，搭配檢舉或人工審核。
- **從設定檔讀模式後直接轉型**：`(ChineseProfanityMode)2` 不是定義過的值，`Contains` 與 `Replace` 會丟 `ArgumentOutOfRangeException`。讀進來後一律用 `Enum.IsDefined` 檢查；`Enum.TryParse` 遇到 `"2"` 這類數字字串也會回傳 `true`，解析之後同樣要檢查。

## 跟其他做法比較 {#comparison}

過濾中文髒話，常見的做法還有自己維護關鍵字清單、使用雲端的內容審核服務，以及人工審核。差別在於誤判多少、要不要把使用者的文字送到外部，以及台灣的國語、閩南語用字與規避寫法認不認得。

```csharp 關鍵字比對的誤判
bool naive = "今天在操場跑步三圈".Contains('操');                // true
bool library = ChineseProfanity.Contains("今天在操場跑步三圈");  // false
```

- **自己維護關鍵字清單**：最簡單，但子字串比對會把「操場」「幹部」也當成髒話。同音字、全形字與穿插符號都要另外處理，清單越長，誤判越多。
- **雲端的內容審核服務**：能看上下文，也支援多種語言。要連網、要付費，使用者的文字會送到外部；對台灣用語與閩南語的效果依服務而定，採用前要用自己的資料驗證。
- **人工審核**：最準確，但成本高，也趕不上即時顯示。適合處理檢舉或過濾器拿不準的內容。
- **TaiwanUtilities 的 `ChineseProfanity`**：離線、免費，認得國語與閩南語用字和常見的規避寫法，結果可以從規則解釋。不帶髒字的人身攻擊抓不到，`Strict` 模式也會遮到少數正常句子。

## 還有哪些相關功能？ {#related}

TaiwanUtilities 的其他功能同樣處理台灣在地的文字與資料：中文數字與大寫金額的轉換、民國日期的解析與格式化。執行期會不會連網、能不能商用、從 2.x 升級要改什麼，集中在常見問題頁。

:::cards
- [中文數字與大寫金額](/chinese-numerals) 中文數字、大寫金額與 decimal 互轉，支票寫法到元整。 `ChineseNumeric` `ChineseCurrency`
- [民國日期](/roc-date) 民國日期的解析與格式化，和 DateTime 互轉，民前的日期也能用。 `RocDateTime`
- [常見問題](/faq#offline) 執行期會不會讀檔或連網、能不能商用、資料從哪裡來。
:::
