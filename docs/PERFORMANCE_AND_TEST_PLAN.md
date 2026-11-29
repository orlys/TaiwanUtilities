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

（稽核完成後填入）
