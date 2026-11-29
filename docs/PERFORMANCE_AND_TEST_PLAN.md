# 效能改善與測試重新評估計畫

分支：`refactor`（接續 [PUBLIC_API_REFACTOR_PLAN.md](PUBLIC_API_REFACTOR_PLAN.md)）。
每項完成後打勾並提交；程式碼規範依 `D:/source/dotnet-project/rules`。

## 一、效能

### 量測方式與基準

net10.0、Release，同一支量測程式分別連結 `main` 與 `refactor`，每項預熱後跑五輪取最佳值，並記錄每次呼叫的配置量。
這是簡易量測，數字看量級；P7 會把它換成可重複執行的效能測試專案。
量測機器的 `DateTimeOffset.UtcNow` 本身就要約 3.3 µs，所以 `RocDateTime.Now` 的 3.1 µs 不是程式庫的問題，不列入改善項目。

重構（public API 整理）本身沒有造成退步，38 個項目都在 ±10% 內。下表是原本就存在的問題：

| API | 耗時 | 每次配置 | 評估 |
|---|---|---|---|
| `ZipCode.GetSuggestions` | 1.3 ms | 3.4 MB | 不合理：自動完成每打一個字就配置 3.4 MB |
| `ZipCode.Find`（查不到、只到行政區、門牌不在規則內） | 1.2 ms | 3.4 MB | 不合理：後備路徑掃過全部路名 |
| `ZipCode.Find`（查得到） | 22 µs | 8 KB | 偏慢：同一筆查詢 `ValidateAddress` 只要 1.9 µs |
| `ChineseNumeric.Parse`（17 字／5 字） | 20 µs／8.7 µs | 1.3 KB | 偏慢：斷詞只佔 0.4 µs，其餘耗在解析演算法 |
| `ZipCode` 第一次使用 | 約 300 ms | — | 冷啟動偏高：其中 278 ms 是 `PostalData` 的靜態建構式 |

其餘合理：地址解析約 2–3 µs、日期解析約 1.2 µs、驗證器 0.1–0.25 µs、髒話偵測 35 字長句約 12 µs。

### 目前進度（2026-11-29）

| API | 改善前 | 改善後 |
|---|---|---|
| `ZipCode.GetSuggestions` | 1.3 ms／3.4 MB | 0.6 µs／64 B（無結果時） |
| `ZipCode.Find`（查不到、只到行政區、門牌不在規則內） | 1.2 ms／3.4 MB | 1–9 µs／1–5 KB |
| `ZipCode.Find`（查得到） | 22 µs／8 KB | 7 µs／2.3 KB |
| `ZipCode` 第一次使用 | 約 300 ms | 110–160 ms |

- P1、P2 以「與暴力列舉結果完全相同」的對照測試驗證（`ZipCodeLookupEquivalenceTests`），並走訪全部 44,691 個路名群組確認後備查詢都找得到。
- P1 順帶修掉一個既有 bug：`GetSuggestions("台北市…")` 因「台／臺」不同字而回傳空結果，README 的範例其實一直查不到東西。
- P4 重新產生的 `PostalData.g.cs` 與原本逐欄位 SHA-256 相同（30 個欄位）。冷啟動沒有達到原訂的 30 ms：剩下的時間來自斷詞器的正規表示式建構與第一次呼叫的 JIT，要再降需要另外剖析。
- 整套單元測試的執行時間從約 16 秒降到約 5 秒。

### 項目

- [x] **P1 `GetSuggestions` 與 `Find` 後備路徑不再逐筆建立字串**
  原因：兩者都走 `PostalLookup.EnumerateGroups()`，對約 4.5 萬個路名群組逐一 `Substring` 再串接「縣市＋行政區＋路名」來比對。
  做法：
  - `FindByExactTextMatch`：輸入必須以某個縣市名開頭、接著某個行政區名，剩下的部分直接用既有的二分搜尋 `PostalLookup.TryFind` 查路名；不需要列舉路名。
  - `GetSuggestions`：先用縣市名、行政區名剪枝（輸入與名稱互為前綴才往下），路名以 `ReadOnlySpan<char>` 直接對 `RoadBlob` 比對，命中才建立字串。
  目標：兩者都降到 10 µs、10 KB 以下（命中的建議項目仍需配置結果物件）。
- [x] **P2 `ZipCode.Find` 不重複解析同一個地址**
  原因：`ZipCodeResult.ExactMatch`／`NotFound` 會把已經解析過的地址再斷詞一次、再 `ParseLenient` 一次，`ExactMatch` 還會用正規表示式解析規則文字來填 internal 的 `MatchedRule`。
  做法：工廠方法改收已解析的 `PostalAddress`；`MatchedRule` 改為用到才解析。
  目標：查得到的 `Find` 降到 5 µs 以下。
- [ ] **P3 `ChineseNumeric.Parse` 找出熱點再修**
  原因未明：需要先剖析 `ParseIntegerTokens` 與前後處理各佔多少。
  做法：先量測拆解，再針對熱點修；不做沒有量測依據的改寫。
  目標：17 字的輸入降到 3 µs 以下；若熱點在演算法本身而修改風險高，就記錄原因、維持現狀。
- [x] **P4 冷啟動：`PostalData` 的字串陣列改為單一字串加切分**
  原因：`ZipCodePool`、`Departments`、`Offices`、`Scopes` 四個陣列共約 4.9 萬個字串常值，全部寫在靜態建構式裡，JIT 這個巨大方法就要兩百多毫秒。
  做法：`Postal.Builder` 改為輸出以換行分隔的單一字串常值，執行期 `Split` 一次；用現有的 2026-09-29 `rall1.dbf` 重新產生 `PostalData.g.cs`，並確認產生結果與現有資料逐項相同。
  目標：`PostalData` 靜態建構式降到 30 ms 以下。
- [ ] **P5 `RocDateTime.Parse` 的配置量**（低優先）
  每次約 2.7 KB，來自正規表示式的 `Match` 物件。先評估能否在不改寫解析器的前提下減少；改動大就不做。
- [ ] **P6 效能預算測試**
  在單元測試中以 `GC.GetAllocatedBytesForCurrentThread` 驗證幾個關鍵 API 的配置量上限（例如 `GetSuggestions`、`Find` 各種路徑），預算抓寬鬆的量級（目標值的數倍），用來擋住「又回到每次配置數 MB」這類退步，不做耗時斷言以免不穩定。
- [ ] **P7 效能測試專案**
  新增 `test/TaiwanUtilities.Benchmarks`（BenchmarkDotNet），涵蓋上表與各模組的主要 API，取代這次用的臨時量測程式；不進 CI，手動執行。
- [ ] **P8 改善前後對照**
  全部完成後重新量測，把前後數字填回本文件。

## 二、測試重新評估

### 現況

- 46 個測試檔、8,848 行、459 個測試方法（展開後 1,193 個案例），只跑 `net10.0`。
- 覆蓋率：行 88.6%、分支 69.7%（不含產生的資料）。
- 覆蓋率最低的檔案：`RocDateTime.Arithmetic.cs` 0%、`GitHubReleaseClient.cs` 0%、`RocDateTime.Conversion.cs` 14%、`Trie.cs` 31%、`RocDateTime.ImplicitOperators.cs` 33%、`ProfanityNormalizer.cs` 35%、`PostalAddress.Conversion.cs` 40%、`ChineseNumeric.Conversion.cs` 47%、`PostalAddress.Formatting.cs` 47%、`PostalAddressGenerator.cs` 49%、`RocHolidayDataSet.cs` 55%。
- 機械掃描：4 個測試沒有任何斷言、5 個用比例門檻當斷言、151 處用輸出代替斷言。

### 評估方式

分三組逐檔稽核（Postal；中文數字與髒話偵測；民國日期、驗證器與跨模組測試），每組都回報：逐檔判定（保留／小修／重寫／合併／刪除）、具體問題、缺漏的測試、讀程式時發現的疑似 bug。
稽核結果彙整後，處理項目列在下方。

### 項目

三組稽核的完整結論彙整如下。標「已重現」的 bug 是我在 netstandard2.0 建置上實際執行確認過的；標「未重現」的只有稽核時的程式碼推論。

#### 整體判斷

測試全綠，但擋不住實際存在的缺陷。主要原因有四個：

1. **測得最細的是沒在用的程式**：約 60 個案例在驗證 `DeliveryRuleMatcher.Match` 與 `PostalDeliveryRule.Matches`，但 `ZipCode.Find` 實際走的是 `PostalRuleSet.TryMatch`，後者沒有任何直接測試。
2. **測試資料與被測資料同源**：髒話偵測的負向案例是照安全詞表造句，10k 語料由詞庫的複製品產生，詞庫收錯詞時測試反而要求它命中。
3. **斷言沒有在驗證**：4 個測試完全沒有斷言、約 15 個是「結果不是 null 才斷言」、9 列 Theory 的旗標全是 `true` 所以斷言分支永不執行、數個比例門檻掩蓋個別失敗。
4. **只測單向與單一情境**：格式化只測 `tw` 整數、解析幾乎沒有「輸出能讀回來」的來回測試、JSON 只測整秒、多目標框架只跑 net10.0。

#### T1　先修已重現的 bug（每項都要先寫會失敗的測試）

- [ ] **T1-1 `ChineseNumeric` 全形格式遇到小數會崩潰**：`new ChineseNumeric(1234.5m).ToString("FW")` 丟 `IndexOutOfRangeException`（已重現）。`FW`／`HW` 用目前文化輸出，小數點與負號會跟著文化設定變（未重現）。
- [ ] **T1-2 中文格式靜默丟掉小數**：`1234.5` 的 `tw` 輸出 `一千二百三十四`、`0.5` 輸出 `〇`（已重現）。要先決定規格：輸出小數，或丟例外。
- [ ] **T1-3 `ChineseNumeric.Parse` 接受不合理的輸入**：`三負五` → 35、`一千千` → 2000、`十十` → 20（已重現）。`八穰` 丟 `OverflowException`，連 `TryParse` 也丟（已重現）。
- [ ] **T1-4 `ChineseCurrency` 的輸出自己讀不回來**：`0.0000001` 輸出 `零元壹微`，再 `Parse` 丟 `FormatException`；格式化會輸出微、纖、沙、塵，解析器不認得（已重現）。`一百點五元` → 150、`元` → 0 都被接受（已重現）。`-0.4` 的支票格式是 `負零元整`（已重現）。
- [ ] **T1-5 支票模式是四捨五入**：`2.5` → `參元整`（已重現），文件寫「角分不計」。需要確認央行規範後決定改程式或改文件。
- [ ] **T1-6 `RocDateTime.MinValue`、`MaxValue` 都等於 `Era`**：靜態屬性的初始化順序錯誤（已重現）。實際可表示的下限也比文件多兩天，`new RocDateTime(-999, 1, 1).AddDays(-1).Year` 是 `-1000`（已重現）。
- [ ] **T1-7 `RocDateTime` 讀不回自己的輸出**：`ToString("日期")`、`ToString("民國日期")` 輸出的中文數字日期 `TryParse` 都是 `false`（已重現）。`114年1月1號` 是 `false` 而簡體的 `号` 是 `true`（已重現）。
- [ ] **T1-8 `RocDateTime.ToString("Q")` 回傳 `"Q"`**：不認得的單字元格式原樣輸出（已重現）；上一輪加的 `FormatException` 只有空白格式才走得到。
- [ ] **T1-9 驗證器的結尾換行與全形數字**：`NationalIdentificationCardNumber.Validate("A123456789\n")` 丟 `IndexOutOfRangeException`；統一編號加結尾換行仍回傳 `true`；身分證字號混入全形數字回傳 `true`（皆已重現）。正規表示式的 `$` 改 `\z`、`\d` 改 `[0-9]`。
- [ ] **T1-10 `DateTime` 的 `Kind` 為 `Unspecified` 時被當成機器本地時間**（未重現：本機就是 UTC+8）。若屬實，`ReadmeSampleTests` 與 README 的日期範例在 UTC 的 CI 上會失敗。要先決定語意：一律視為臺北時間，或維持現狀並修文件。
- [ ] **T1-11 其他未重現的推論**：`ValidateComponents` 對帶單位的巷弄字串（`96巷`）用 `int.TryParse` 永遠失敗；假日資料的 Release 更新不會覆蓋已快取的年份；取消權杖被吞掉；非 NET7 的解析正規表示式逾時寫成 1000 分鐘。逐項先寫測試確認。

#### T2　髒話偵測的誤判（需要使用者決定詞庫）

已重現的誤判（`Contains` 回傳 `true`）：士林北投、路口交通管制、老師的話要聽、奶奶的手很溫暖、我爸的車、USB隨身碟、1987年出生、考了87分、一隻鳥飛過、菜鳥工程師、母貓生了小貓、賽後他表示很滿意、破格錄取、靠北側車道。稽核列出的 54 句我重現了其中 14 句，其餘尚未逐句確認。

根因分類：

- 親屬詞（含「老師」「奶奶」「阿公」「全家」）後面接「的／啊」就命中。
- 動詞與代詞之間容許兩個任意字（「賽後他…」）。
- 單一身體詞獨立命中（鳥、逼、鮑），字母 `B` 也算，而且小寫會先轉大寫。
- `87` 是貶義詞，所以任何含 87 的數字都命中。
- 複合詞與貶義詞不看詞界（「口交」在「路口交通」裡、「林北」在「士林北投」裡、「破格」「母貓」本身被收為詞）。

- [ ] **T2-1 建立與詞庫無關的負向語料**（新聞、地名、醫療、科技、含英數字的句子），先把上述句子當成已知失敗納入。
- [ ] **T2-2 逐一裁決根因**：哪些詞該移出詞庫、哪些需要詞界或上下文條件。這一步牽涉語感與「寧可漏判不要誤判」的取捨，由使用者決定方向後再改。
- [ ] **T2-3 刪除 10k 語料與產生器**，改成數十句人工挑選的正向句寫在測試碼裡；`ChineseProfanityTest` 與 `ChineseProfanityV2Test` 依行為合併。

#### T3　補上缺少的測試層

- [ ] **T3-1 `PostalRuleSet.TryMatch` 的邊界表**（單雙號、範圍端點、巷弄、附號）。
- [ ] **T3-2 決定 `DeliveryRuleMatcher`／`PostalDeliveryRule.Matches` 的去留**：產品流程沒有呼叫者。不留就連同約 60 個案例一起刪。
- [ ] **T3-3 來回測試**：`RocDateTime`、`ChineseNumeric`、`ChineseCurrency` 的每一種格式輸出都要能解析回原值；JSON 與 `TypeConverter` 含毫秒、高精度、負值。
- [ ] **T3-4 覆蓋率為 0 或偏低的公開行為**：`RocDateTime` 的 `+`／`-` 運算子、`TypeConverter`、`IConvertible`、`SqlDateTime`、`Deconstruct`；`PostalAddress.ToAddressString` 逐欄位組字串（目前所有測試都只走「直接回傳正規化字串」那條路）、`ToEnglish` 的地下樓層與無門牌；`ValidateComponents` 的各種失敗訊息；`ZipCode.ValidateAddress` 的 `AddressNotFound`、`DistrictNotFound`、`NumberOutOfRange`。
- [ ] **T3-5 假日資料的純函式測試**：`ParseCsv`／`ParseGovCsv` 的壞資料列、三層查詢優先順序。把 `GitHubReleaseClient` 的 JSON 解析抽成不打網路就能測的函式。
- [ ] **T3-6 效能預算測試**（即 P6）。

#### T4　清掉沒有在驗證的測試

- [ ] **T4-1 無斷言與恆真**：`DuplicateNameTests` 兩個、`PostalRulesEngineTests.TestPreloadedEngine_NullWhenNoMatchingRule`、`StructuredValidationIntegrationTests.TestPostalRuleQuery_Performance`、`RocDateTimeTest.初始化`、`RocHoliday隱含布林轉換`，以及只有 `NotNull` 的數個測試。有明確預期就補精確斷言，沒有就刪。
- [ ] **T4-2 條件式斷言**：`if (result != null)`、`if (Count > 0)` 才斷言的約 15 處改成無條件斷言；旗標恆為 `true` 的 Theory 修正或刪除。
- [ ] **T4-3 比例門檻與無種子隨機**：`PostalAddressGenerator` 加入可注入的種子，測試固定種子；`PostalAddressDataDrivenTests` 與大規模測試重寫或刪除（後者 CI 本來就排除）。
- [ ] **T4-4 過時概念**：`PostalDatabase`、SQLite、`postal_rules` 資料表、`FindDetailed`、「預載入引擎」等命名與註解；19 個類別掛著沒有定義的 `[Collection("DatabaseSingleton")]`；整檔註解掉的 `TaiwanIdGenerator.cs`；`ChineseDecimal.cs` 的單一重複測試。
- [ ] **T4-5 重複**：`AddressTests` 與 `AddressTokenizationTests`／`AddressNormalizationTests`／`RuleMatchingTests`；市府路 1 號的查詢在四個檔重複十次以上；`ZipCodeResultTests`、`PostalDeliveryRuleTests` 內的重複。

#### T5　穩定性

- [ ] **T5-1 全域狀態隔離**：會呼叫 `RocHolidayDataSet.Add`／`Remove`／`Reload`／`UpdateFrom*`、`SetTimeProvider`、`SetDefaultFormat` 的測試放進停用平行化的集合，並用 `try`／`finally` 還原。
- [ ] **T5-2 不碰真實時間**：`確保轉換為台北時間_2` 用真實時鐘、容忍一秒，跨午夜必定失敗；改用 `FakeTimeProvider`。移除效能門檻斷言與 `DateTime.Now` 計時。
- [ ] **T5-3 文化設定**：測試裡的 `decimal.Parse`、`DateTime.Parse` 一律指定 `InvariantCulture`。
- [ ] **T5-4 寫死的 6 碼郵遞區號**：資料每季更新，自動更新的 commit 可能讓 CI 變紅。改斷言「完整比對加 3 碼前綴」，真的要釘 6 碼就集中成一張具名表。

#### T6　結構與規範

- [ ] **T6-1 測試跟著被測型別走**：`PublicApiContractTests`（以計畫編號命名、五個模組塞一個類別）拆回各模組；只留反射類檢查在 `PublicApiSurfaceTests`。檔名與類別名對齊被測型別（`ChineseDecimalTest.*` 實際測的是 `ChineseNumeric`、`TaiwanIdValidatorTest` 測的是五個驗證器）。
- [ ] **T6-2 規範 052／010／023**：Postal 292 個測試方法中 128 個是 `Test*` 前綴、28 檔中 16 檔沒有 AAA 分段、83 處行尾註解、10 處無參數 lambda；日期與驗證器的測試全是中文方法名。隨著 T3–T5 改到哪個檔就一併修正。
- [ ] **T6-3 多目標框架**：加 `net8.0` 對現有程式沒有價值（`#if` 門檻都在 NET7 以下）；加 `net472`（限 Windows）才驗得到 Harmony 修補與舊框架分支。先評估測試碼用到多少新框架才有的 API 再決定。
- [ ] **T6-4 公開 API 逐框架檢查**：考慮改用 `Microsoft.CodeAnalysis.PublicApiAnalyzers`，取代目前只比對型別名稱的 `PublicApiSurfaceTests`。

#### 沒有採納或需要再確認的稽核意見

- 稽核建議刪除未使用的 `Trie` 成員（覆蓋率 31% 是因為整包引入、只用到少數成員）：屬於死碼清理，不在這次範圍。
- 測試專案放在 `test/` 而規範是 `tests/`：屬於專案層級的搬移，另外決定。
- 稽核用的建置與行號在稽核期間因為同時進行的效能修改而位移，各項動手前要重新對照目前的程式碼。
