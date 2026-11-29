# Public API 重構計畫（DX / AX）

分支：`refactor`　基準：`main` @ 69027a6，單元測試 1115 個全過。

來源：2026-11-29 由 Codex 與 Claude 以「第一次使用套件的開發者／只看得到簽章與 XML doc 的 agent」角度審查 public API。
本分支含 breaking change，合併時 `Directory.Build.props` 的 `VersionPrefix` 由 `2.0` 升為 `3.0`。

每項完成後打勾並提交（互相牽連的項目可合併成一個 commit）；每項都要有對應測試。

程式碼規範依 `D:/source/dotnet-project/rules`（`AGENTS.md` 與 `rules/`），套用在本分支新寫與改到的程式碼。

## A. 錯誤結果或非預期例外

- [x] **A1 `RocDateTime` 搭配 `CultureInfo` 格式化丟 `NullReferenceException`**
  `ToString("d", CultureInfo.InvariantCulture)`、`string.Format(culture, "{0}", date)` 都會炸（`RocDateTime.Formatting.cs:34`）。
  做法：provider 不提供自訂格式器時改用內建格式器。
- [x] **A2 中文數字／貨幣的格式字串錯了不報錯**
  `ChineseNumeric.ToString("TW", culture)` 回傳 `"TW"`、`ToString(culture)` 回傳 `"123"`；`ChineseCurrency.ToString("Twd")` 回傳 `"Twd"`；`ChineseCurrency` 摘要寫的 `tw$`／`TW$` 實際不存在。
  做法：外來 provider 一律改用內建格式器；不認得的格式丟 `FormatException`；修正文件。
- [x] **A3 不合法的 JSON 日期悄悄變成民國 1 年 1 月 1 日**
  做法：`RocDateTime` 的 JSON 轉換器遇到無法解析的字串或非字串 token 時丟 `JsonException`。
- [x] **A4 README 手機條碼範例錯誤**（`Validate("2134567")` 實際為 `false`，要有開頭 `/`）。
- [x] **A5 例外型別不一致**
  空字串：`ChineseNumeric`／`ChineseCurrency` 丟 `ArgumentNullException`，`RocDateTime` 丟 `ArgumentException`；`RocDateTime.SetDefaultFormat("")` 的例外參數寫反。
  做法：三個型別統一為 `null` → `ArgumentNullException`，空白或格式錯誤 → `FormatException`。
- [x] **A6 `ZipCodeResult.ZipCode5` 回傳 6 碼**
  做法：移除 `ZipCode5`，新增 `ZipCode6`（3+3 完整碼，沒有則為 `null`）；修正「3 或 5 碼」的文件。
- [x] **A7 民國前年份無法來回轉換**
  `new RocDateTime(-1, 1, 1).Year` 為 `1`。
  做法：`Year` 在民國前回傳負值，與建構子參數一致。
- [x] **A8 `PostalAddress.Parse` 永遠不會失敗**
  `Parse("hello world")` 得到 `City = "helloworld"`，`TryParse` 回傳 `true`；`Parse("")` 回傳空物件但 `TryParse("")` 回傳 `false`。
  做法：`Parse` 與 `TryParse` 共用同一個成功判準；`Parse` 失敗丟 `FormatException`；程式庫內部需要寬鬆切分的地方改用 internal 方法。

## B. 結構性問題

- [x] **B1 啟用 nullable 並補齊 XML doc**
  csproj 加 `<Nullable>enable</Nullable>`，`NoWarn` 移除 `CS8632` 與 `CS1591`，修正 public 簽章的 nullability，補上缺漏的 public 成員文件。
- [x] **B2 Postal 入口整併與用詞統一**
  `ZipCode` 為唯一查詢入口；`PostalRulesEngine.Find` 改 internal；`PostalAddress.Validate(address)` 改為執行個體方法 `address.ValidateComponents()` 以區別 `ZipCode.ValidateAddress`；`PostalRule.Area` → `District`；`StreetNotFound` → `RoadNotFound`。
- [x] **B3 收回外洩的實作細節**
  - `PostalRule`：移除從未填值的 `Id`、`FloorStart`、`FloorEnd`、`Remark` 與原始 DBF 欄位（`RoadNo`、`Road1`、`Lane11`、`Lane22`、`Alley11`、`Alley22`）；`int? EvenOdd` 改為 `PostalNumberParity? NumberParity`。
  - `PostalRulesEngine.GetStats` 改 internal；移除寫死的 `PostalDatabaseVersionInfo.BuilderVersion`。
  - `ZipCodeResult`、`PostalAddressValidation`、`PostalDeliveryRule` 的屬性不再有 public setter；`ZipCodeResult` 的工廠方法改 internal，預設型別改 `NotFound`。
  - 對外回傳的集合改唯讀介面（規則 035）：`ZipCode.GetDeliveryRules`、`ZipCode.GetSuggestions`、`PostalAddressGenerator.Generate`、各結果型別的 `Messages`／`Suggestions`、`PostalAddress.SubNumbers`。
  - `PostalValidationFailureReason` 移除 `None` 佔位（規則 043），`PostalValidationResult.FailureReason` 改為可為 `null`。
  - `PostalAddressGenerator` 維持 public：它有專屬文件 `docs/POSTAL_ADDRESS_GENERATOR_API.md`，是刻意提供的功能。
- [x] **B4 移除有副作用的隱含轉換**
  `string` ↔ `PostalAddress`、`RocHoliday` → `bool`；一併移除已標 `[Obsolete]` 的 `RocDateTime.IsHoliday`（改用 `date.Holiday.IsHoliday`）。
- [x] **B5 全域狀態**
  `RocHolidayDataSet` 改 `static class`；文件標明 `Add`／`Remove`／`Reload`、`SetTimeProvider`、`SetDefaultFormat` 影響整個行程，以及 `EmbeddedMinYear`／`ContainsYear` 用的是西元年。
- [x] **B6 命名**
  `ChineseProfanity.Censor` → `Contains`；`BusinessAdministrationNumber` → `UnifiedBusinessNumber`；`RocDateTime.BeforeEra` → `IsBeforeEra`；`HolidayRole` → `RocHolidayRole`；`ReplacementCharacters` → `ProfanityReplacementCharacters`（成員改為 `const`）；`NationalIdentificationCardNumber` 文件註明也接受居留證號，並說明兩個驗證器的 `applyOldRules`。
- [x] **B7 `ChineseCurrency` 補齊介面**
  `IParsable`／`ISpanParsable`（net7+）、JSON 轉換器、`TypeConverter`，與 `ChineseNumeric` 對齊；文件註明 `Parse` 的 provider 參數不影響結果。兩者的 JSON 一律用 `InvariantCulture`，無法轉換時丟 `JsonException`。
- [x] **B8 `PostalAddress.ToString()` 回傳地址字串**
  目前是除錯傾印 `PostalAddress(City=…)`；改為與 `ToAddressString()` 相同，除錯資訊改由 `DebuggerDisplay` 提供。
- [x] **B9 net472 的 Lib.Harmony 相依**
  README 說明它的用途與影響範圍（不改程式）：組件載入時會修補整個行程內的 `JavaScriptSerializer`。

- [x] **B10 投遞規則不再公開**（2026-11-29 使用者決定）
  投遞規則由 CI 自動處理，使用者不該需要思考它，只用 `PostalAddress` 與 `ZipCode` 即可。
  `PostalRulesEngine`、`PostalRule`、`PostalDeliveryRule`、`PostalRuleType`、`PostalNumberParity`、`ZipCodeDeliveryRule`、`PostalGenerationSource` 改 internal；`ZipCode.GetDeliveryRules` 與各結果型別上的 `MatchedRule`／`Rule`／`Source` 屬性改 internal；資料版本改由 `ZipCode.DataVersion` 取得。
  `PublicApiSurfaceTests` 固定住 public 型別清單，新增或外洩型別時測試會失敗。

## C. Codex 複審後補修（2026-11-29）

Codex 以唯讀方式審查 `main...refactor` 的全部變更，確認 A1、A4、A6–A8、B2–B6、B8–B10 已修好，並指出下列修得不夠徹底的地方。

- [x] **C1 不認得的格式仍可能原樣輸出**（A2）
  原本只擋大小寫打錯；改為凡是純英文字母的多字元格式（如 `twdx`、`TWN`）一律丟 `FormatException`。`N2`、`#,##0.00` 這類 `decimal` 格式照常可用。`RocDateTime` 不認得的格式由 `NotSupportedException` 改為 `FormatException`。
- [x] **C2 空白 span 的日期解析例外不一致**（A5）
  `RocDateTime.Parse(" ".AsSpan())` 原本丟 `ArgumentException`，改為與 string 多載相同的 `FormatException`。
- [x] **C3 日期 JSON 受全域預設格式影響**（A3）
  寫入固定用 `RocDateTimeFormats.LongGeneral`，不再跟著 `SetDefaultFormat` 變動。
- [x] **C4 轉換器字串往返失真**（B7）
  `ChineseCurrency` 與 `ChineseNumeric` 的 `TypeConverter` 轉字串改用 `InvariantCulture` 的十進位字串。
- [x] **C5 超出 `decimal` 範圍的 JSON 數字**（B7）
  改用 `TryGetDecimal`，失敗時丟 `JsonException`。
- [x] **C6 空地址的轉換器行為不一致**
  空的 `PostalAddress` 寫成 JSON `null`；`TypeConverter` 遇到空字串回傳 `null`，與 JSON 讀取一致。
- [x] **C7 殘留的空白 XML 文件與測試盲點**（B1、B10）
  補上 `ChineseNumeric` 建構式、`Parse`、`ToString(format)` 與 `ChineseProfanity.Replace` 的文件；`PublicApiSurfaceTests` 改比對完整型別名稱並補上 `PostalNumberParity`。

已知但未處理：日期 JSON 的精度只到秒（毫秒會遺失），這是既有行為；要保留毫秒就得改變 JSON 的字串格式，需要另外決定。

## 收尾

- [x] `VersionPrefix` 升為 `3.0`
- [x] README 與 `docs/API.md` 同步、列出 breaking change 清單（`docs/MIGRATION_3_0.md`）
- [x] 全部目標框架建置通過（產生的郵遞資料以外零警告）、單元測試 1176 個全過

## D. 原本列為「不在這次範圍」的三項（2026-11-29 使用者要求一併完成）

- [x] **D1 `PostalAddress` 的巷弄數字**
  `Lane`／`Alley` 保留文字（因為有「中一巷」這種具名巷），新增 `LaneNumber`／`AlleyNumber`（`int?`）。
  同時修掉 `ValidateComponents` 對 `96巷` 用 `int.TryParse` 永遠失敗、查規則時沒帶段、以及巷號判準與 `ZipCode.Find` 不一致的問題。
- [x] **D2 支票模式改為捨去**
  `ChineseCurrencyFormats.Check` 元以下一律捨去，與文件「角分不計」一致；`-0.4` 輸出「零元整」。
  央行對支票金額角分的處理方式查不到可引用的官方條文，這裡是照文件的字面意思實作，沒有外部依據。
- [x] **D3 `ZipCodeResult` 改為封閉狀態階層（規則 072）**
  抽象基底 `ZipCodeResult` 加上 `ZipCodeFoundResult`、`ZipCodeNotFoundResult`；移除 `ZipCodeResultType`、`IsValid`、`IsExactMatch`、`Messages`、`Suggestions`，以及從未被產生的 `PartialMatch`。
  資料中 13,013 個郵遞區號全部是 6 碼，所以 `ZipCode6` 併回 `ZipCode`。

## 不在這次範圍

- 既有檔案整體套用 `D:/source/dotnet-project/rules`（例如全面移除 `=>` 成員、using 位置）：本分支只規範新寫與改到的程式碼。
