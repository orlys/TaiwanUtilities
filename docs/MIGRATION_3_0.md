# 從 2.x 升級到 3.0

3.0 重新整理了 public API，目標是讓第一次使用的開發者與只看得到簽章、XML doc 的 AI agent 都不容易用錯。
完整的動機與逐項說明見 [PUBLIC_API_REFACTOR_PLAN.md](PUBLIC_API_REFACTOR_PLAN.md)。

## 改名與移除

| 2.x | 3.0 |
|---|---|
| `ChineseProfanity.Censor(text)` | `ChineseProfanity.Contains(text)` |
| `ZipCode.ToEnglishAddress(text)` | `PostalAddress.TryParse(text, out var a) ? a.ToEnglish() : null`（3.0.2026120108 起移除） |
| `ReplacementCharacters.WhiteCircle` | `ProfanityReplacementCharacters.WhiteCircle`（改為 `const`） |
| `BusinessAdministrationNumber.Validate(...)` | `TaiwanIdentifiers.UnifiedBusinessNumber.Validate(...)` |
| `NationalIdentificationCardNumber.Validate(...)` 等五個靜態類別 | `TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(...)`：五種證號改由 `TaiwanIdentifiers` 取得，型別名稱不變（3.0.2026120906 之後的版本） |
| `HolidayRole` | `RocHolidayRole` |
| `date.BeforeEra` | `date.IsBeforeEra` |
| `date.IsHoliday` | `date.Holiday.IsHoliday` |
| `if (date.Holiday)`（隱含轉 `bool`） | `if (date.Holiday.IsHoliday)` |
| `new RocHolidayDataSet()` | 不能再建立執行個體，成員本來就全是 static |
| `result.ZipCode5` | `found.ZipCode`（一律 6 碼），見下方「查詢結果改為兩種狀態」 |
| `PostalAddress.Validate(address)` | `address.ValidateComponents()` |
| `PostalAddress? a = "臺北市…";`（隱含轉換） | `PostalAddress.Parse("臺北市…")` 或 `TryParse` |
| `string s = address;`（隱含轉換） | `address.ToString()` 或 `address.ToAddressString()` |
| `PostalRulesEngine.Find(address)` | `ZipCode.Find(text)` |
| `PostalRulesEngine.CurrentVersion` | `ZipCode.DataVersion`（`BuilderVersion` 屬性已移除） |
| `PostalRulesEngine.GetStats()` | 已移除（除錯用途） |
| `ZipCode.GetDeliveryRules(text)` | 已移除，見下方「投遞規則不再公開」 |
| `PostalValidationFailureReason.StreetNotFound` | `PostalValidationFailureReason.RoadNotFound` |
| `PostalValidationFailureReason.None` | 已移除；`FailureReason` 改為可為 `null`，通過時為 `null` |

## 投遞規則不再公開

投遞規則是中華郵政的原始資料，由 CI 每月檢查、有變動就自動更新並編進套件，使用者不需要理解它。
3.0 起只需要 `PostalAddress` 與 `ZipCode` 兩個入口，下列型別與成員改為內部實作：

- 型別：`PostalRulesEngine`、`PostalRule`、`PostalDeliveryRule`、`PostalRuleType`、`ZipCodeDeliveryRule`、`PostalGenerationSource`
- 成員：`ZipCode.GetDeliveryRules`、`ZipCodeResult.MatchedRule`、`PostalAddressValidation.MatchedRule`、`GeneratedPostalAddress.Rule`、`GeneratedPostalAddress.Source`

原本靠規則物件判斷的事，改用結果型別上的欄位：郵遞區號看 `ZipCodeFoundResult.ZipCode`，比對範圍看 `ZipCodeFoundResult.MatchedScope`，驗證失敗的原因看 `PostalValidationResult.FailureReason` 與 `Messages`。

## 查詢結果改為兩種狀態

`ZipCode.Find` 原本回傳帶 `ResultType` 列舉與一組可空欄位的 `ZipCodeResult`，型別沒辦法表達「查不到時沒有郵遞區號」。
3.0 改為封閉的狀態階層：`ZipCodeResult` 是抽象基底，實際結果只有 `ZipCodeFoundResult` 與 `ZipCodeNotFoundResult`。

```csharp
// 2.x
ZipCodeResult result = ZipCode.Find(text);
if (result.IsValid)
{
    Use(result.ZipCode);
}

// 3.0
if (ZipCode.Find(text) is ZipCodeFoundResult found)
{
    Use(found.ZipCode);
}
```

| 2.x | 3.0 |
|---|---|
| `result.ResultType == ZipCodeResultType.ExactMatch`、`result.IsValid`、`result.IsExactMatch` | `result is ZipCodeFoundResult` |
| `result.ResultType == ZipCodeResultType.NotFound` | `result is ZipCodeNotFoundResult` |
| `ZipCodeResultType.PartialMatch` | 已移除（程式庫從未產生過這個結果） |
| `result.ZipCode`、`ZipCode3`、`MatchedScope`、`Department`、`Office` | 只存在於 `ZipCodeFoundResult` |
| `result.ZipCode6` | `found.ZipCode`（查到時一律是 6 碼） |
| `result.Messages`、`result.Suggestions` | 已移除（內容是固定字串，`Suggestions` 從未填值）；候選地址用 `ZipCode.GetSuggestions` |
| `result.OriginalAddress` | 現在是呼叫端傳入的原字串（2.x 查到時會是正規化後的字串） |

## 行為改變

| 情境 | 2.x | 3.0 |
|---|---|---|
| `RocDateTime.Year`（民國前） | 正數，要另外看 `BeforeEra` | 負數，民國前 1 年為 `-1`，可直接傳回建構式 |
| `date.ToString("d", CultureInfo.InvariantCulture)` | 丟 `NullReferenceException` | 正常輸出，結果不受文化設定影響 |
| `number.ToString("TW", culture)` | 回傳字串 `"TW"` | 輸出中文數字 |
| `ChineseNumeric` 格式 `"Tw"`、`ChineseCurrency` 格式 `"Twd"` 等大小寫打錯 | 原樣輸出格式字串 | 丟 `FormatException` |
| `Parse("")`、`Parse("   ")` | `ArgumentNullException`（數字、貨幣）或 `ArgumentException`（日期） | 一律 `FormatException`；只有 `Parse(null)` 丟 `ArgumentNullException` |
| JSON 反序列化到 `RocDateTime`、`ChineseNumeric` 失敗 | 悄悄得到民國 1 年 1 月 1 日或 0 | 丟 `JsonException` |
| `ChineseNumeric` 的 JSON 字串 | 隨執行環境的文化設定（小數點可能是逗號） | 固定用 `InvariantCulture` |
| `ChineseNumeric`、`ChineseCurrency` 遇到純英文字母的多字元格式（如 `twdx`） | 原樣輸出格式字串 | 丟 `FormatException` |
| `RocDateTime.ToString` 遇到不認得的格式 | `NotSupportedException` | `FormatException` |
| `RocDateTime` 的 JSON 字串 | 跟著 `SetDefaultFormat` 變動 | 固定為 `RocDateTimeFormats.LongGeneral` |
| JSON 數字超出 `decimal` 範圍（如 `1e100`） | `FormatException` | `JsonException` |
| `ChineseNumeric` 的 `TypeConverter` 轉成字串 | 隨執行環境的文化設定 | 固定用 `InvariantCulture` 的十進位字串 |
| 空的 `PostalAddress` 序列化為 JSON | 空字串 `""` | `null` |
| `ChineseCurrency` 支票格式（`TWD`）遇到小數 | 四捨五入（`1234.5` → 壹仟貳佰參拾伍元整） | 元以下捨去（壹仟貳佰參拾肆元整）；`-0.4` 是「零元整」 |
| `ChineseNumeric` 中文格式遇到小數 | 小數直接消失（`1234.5` → 一千二百三十四） | 保留小數（一千二百三十四點五），可由 `Parse` 讀回 |
| `ChineseNumeric` 全形格式遇到小數 | 丟 `IndexOutOfRangeException` | 正常輸出（１２３４．５）；全形、半形格式不再受文化設定影響 |
| `ChineseNumeric.Parse("三負五")`、`"一千千"`、`"一萬萬"` | 得到 35、2000、20000 | 丟 `FormatException` |
| `ChineseNumeric.Parse("八穰")`（超出範圍） | `OverflowException`，`TryParse` 也會丟 | `FormatException`；`TryParse` 回傳 `false` |
| `ChineseCurrency.Parse("元")`、`"一百點五元"`、`"一百元整五角"` | 得到 0、150、100.5 | 丟 `FormatException` |
| `DateTime` 的 `Kind` 為 `Unspecified` 轉成 `RocDateTime` | 視為執行機器的本地時間 | 一律視為臺北時間，結果不隨機器時區改變 |
| `RocDateTime.MinValue`、`MaxValue` | 兩者都等於民國元年 1 月 1 日 | 民國前 999 年 1 月 1 日、民國 999 年的最後一刻 |
| `RocDateTime.ToString("Q")` 等沒有任何可辨識片段的格式 | 原樣輸出 `"Q"` | 丟 `FormatException` |
| 識別碼結尾多一個換行（`"12345675\n"`） | 統一編號等回傳 `true`，身分證字號丟 `IndexOutOfRangeException` | 一律回傳 `false` |
| 身分證字號混入全形數字 | 回傳 `true` | 回傳 `false` |
| `ZipCode.GetSuggestions("台北市…")`（用「台」） | 回傳空清單 | 「台」「臺」視為同字，與「臺北市…」結果相同 |
| `address.ValidateComponents()` 遇到含巷弄或含段的地址 | 巷弄從未被檢查，有段的路查不到規則 | 與 `ZipCode.ValidateAddress` 使用相同的判準 |
| `PostalAddress.Parse("hello world")` | 回傳 `City = "helloworld"` 的物件 | 丟 `FormatException`；`TryParse` 回傳 `false` |
| `PostalAddress.Parse("")` | 回傳空物件 | 丟 `FormatException` |
| `address.ToString()`、`$"{address}"` | 除錯傾印 `PostalAddress(City=…)` | 地址字串，與 `ToAddressString()` 相同 |
| `PostalAddress.Parse` 遇到舊縣市、舊鄉鎮、村里異寫或路名錯字（如 `臺北縣板橋市`、`新埤裡`、`嘉與街`） | `City`、`District`、`Village`、`Road` 照原字回傳，或切錯 | `City`、`District` 回傳現行名稱（新北市、板橋區）；郵局資料有收錄的村里與路名錯字，`Village`、`Road` 回傳正名（新埤村、嘉興街）。原始輸入仍在 `RawAddress` |
| `ChineseProfanity.Contains` 遇到日常語句（老師的話、USB、1987年、一隻鳥、士林北投、路口交通） | 回傳 `true` | 回傳 `false`；詞庫與句型規則收緊，明細見 `PROFANITY_FALSE_POSITIVE_REVIEW.md`。罵人的話與成人內容仍在偵測範圍內 |

## 型別改變

- 回傳集合一律是唯讀介面：`ZipCode.GetSuggestions`、`PostalAddressGenerator.Generate` 回傳 `IReadOnlyList<T>`；各結果型別的 `Messages`、`Suggestions` 與 `PostalAddress.SubNumbers` 也是。原本對回傳值呼叫 `Add` 的程式要先複製成自己的 `List<T>`。
- `ZipCodeResult`、`PostalValidationResult`、`PostalAddressValidation` 的屬性不再能從外部設定，也不能再呼叫 `ZipCodeResult.NotFound(...)` 等工廠方法自行建立結果。
- 套件啟用了 nullable reference types。簽章現在會如實標示可為 `null` 的參數與回傳值，啟用 nullable 的專案可能出現新的編譯警告。

## 新增

- `ChineseCurrency` 實作 `IParsable<T>`／`ISpanParsable<T>`（.NET 7 以上），並支援 `System.Text.Json` 與 `TypeConverter`。
- `ZipCode.DataVersion`。
- `PostalAddress.LaneNumber`、`AlleyNumber`：巷弄的號碼（`int?`），具名巷弄或沒有巷弄時為 `null`。
- `PostalAddressGenerator(int seed)`：固定種子，產生可重現的地址序列。
- `RocDateTime.Parse` 可以讀全形數字與中文數字寫成的日期（含自己用「日期」「民國日期」格式輸出的字串），也接受「點」「號」。
- `ChineseCurrency.Parse` 認得微、纖、沙、塵，`ToString` 輸出的任何金額都能讀回。
