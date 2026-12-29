# 郵局 3+3 安裝檔補充表整合 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 把中華郵政 3+3 安裝檔裡的明文村里表與路名錯字表編進函式庫，讓錯字路名、村里別名與舊縣市寫法的地址查得到郵遞區號，並讓沒有路名的村里地址能輸出英文。

**Architecture:** 沿用現有「Builder 讀 DBF → codegen 成 `PostalData.g.cs` 靜態陣列 → `PostalLookup` 零配置比對」的架構。三個補充表各自展開成「字串 blob＋offsets＋依行政區切片的索引」，跟路名 blob 同一種形狀；斷詞器在既有的「行政區 → 路名」之間插入「村里比對」與「路名別名後備」兩步。舊縣市寫法不用新表，改從現有行政區名推導。

**Tech Stack:** C#（net10.0／net8.0／netstandard2.0／net472）、xUnit、Postal.Builder（DbfDataReader，Big5）、PowerShell 下載腳本、GitHub Actions。

**Spec:** 本文件的「調查結果」與「待決事項」兩節（來源是 2026-12-29 拆解安裝檔 `Zip33Usetup_V2604.exe` 的分析）。

---

## 調查結果

安裝檔 V2604（資料日期 2026-09-29）是 Visual FoxPro 9 程式，裝到 `C:\Zip33U`，共 135 個 DBF。和地址有關、值得看的表：

| 表 | 明文？ | 筆數 | 內容 | 和現況重疊 |
|---|---|---:|---|---|
| `rall1.dbf` | 是 | 79,812 | 現在已在用的投遞規則 | — |
| `village1.DBF` | 是 | 7,733 | 全台村里正名＋英譯（`EVILLAGE`） | 行政區 100% 對得上 `rall1` |
| `village.DBF` | 是 | 51,107 | 村里別名 → 正名（`VILLAGE` → `VILLAGE1`） | 篩選後可用 5,396 筆，0 筆一對多 |
| `uroad.dbf` | 是 | 44,885 | 路名錯字 → 正名（`ROAD` → `ROAD1`） | 篩選後可用 41,354 筆，0 筆一對多 |
| `vg.dbf` | 混淆 | 52,274 | 村里別名 | 與 `village.DBF` 重疊 97% |
| `VN.DBF` | 混淆 | 6,150 | 村里主檔 | `village1.DBF` 已涵蓋 |
| `VR1.DBF` | 混淆 | 5,541 | 村里＋地名＋門牌區間 | 94% 的地名已是 `rall1` 路名 |
| `nr.dbf` | 混淆 | 595 | 具名巷弄異寫 | 只有 131 個正名 |
| `ocity.dbf` | 混淆 | 11,386 | 縣市／鄉鎮簡稱與舊名 | 舊縣市可從 `rall1` 行政區名推導 |

混淆表只為了做 D1 的決定而檢視過，repo 不保留任何解碼方法或程式。

以目前 `main` 實測的失敗基準（2026-12-29）：

| 輸入 | 目前結果 | 期望 |
|---|---|---|
| `南投縣草屯鎮嘉與街1號` | NotFound | 542005（嘉興街） |
| `臺中市霧峰區復與二段1號` | NotFound | 413004（復興路二段） |
| `臺東縣臺東市豊里里上海街1號` | Village=`豊里`、Road=`里上海街` | Village=`豐里里`、Road=`上海街`、950008 |
| `屏東縣新埤鄉新埤裡三民路1號` | Road=`新埤裡三民路`、NotFound | Village=`新埤村`、925022 |
| `臺北縣板橋市干城路1號` | NotFound | 220060（新北市板橋區） |
| `臺北市文山區木柵里10鄰5號` 的 `ToEnglish()` | `null` | `No. 5, Muzha Vil., Wenshan Dist., Taipei City` |

安裝檔裡另有含個資的範例表，Builder 與下載腳本一律不讀。

## 待決事項

2026-12-29 使用者決定：D1–D5 全部照建議，以 Subagent-driven（`superpowers:subagent-driven-development`）執行，排在週用量重設前跑。D2 的最終措辭由 subagent 依建議撰寫，在 PR 審查時確認。

| # | 決定 | 建議 | 狀態 |
|---|---|---|---|
| D1 | 混淆表要不要整合 | **不整合**。明文表已涵蓋 `vg`／`VN`；`VR1`、`nr` 邊際價值低；`ocity` 用 Task 5 的推導取代。郵局刻意混淆，而公開授權聲明要求「不得違反本公司相關軟體使用條款」，解碼後散布屬灰色地帶 | 已確認（照建議） |
| D2 | 授權與資料來源文字 | `LICENSING.md`／`NOTICE.md` 寫的是 data.gov.tw 25489＋OGDL，但郵局已停止在開放資料平臺提供 3+3 資料，實際來源是官網安裝檔，依「3+3郵遞區號公開授權聲明」（無償、非專屬、可重製）。Task 6 改寫，措辭需你確認 | 已確認（照建議） |
| D3 | 村里別名是否收「鄉／鎮」結尾的寫法（如 `南和鎮` → `南和里`） | **不收**（18,822 筆）。這類寫法容易和行政區混淆，精確優先 | 已確認（照建議） |
| D4 | 沒有路名的村里地址，英文要不要輸出「鄰」 | **先不輸出**。官方英譯格式還沒查證 | 已確認（照建議） |
| D5 | 路名命中錯字表時，`Parse().Road` 回傳正名還是原字 | **回傳正名**。`NormalizedAddress` 本來就輸出正規化結果 | 已確認（照建議） |

## Global Constraints

- 目標框架 net10.0、net8.0、netstandard2.0、net472 都要能編譯。
- 程式碼規範照 `~/source/dotnet-project/rules`（`AGENTS.md`＋`rules/`）：新成員不用 `=>`（010）、註解只用 `//` 放在內容上方（023）、`var`（009）、預設 `sealed`（027）、XML doc 繁中且精簡（041／056）、台灣用詞（046）。只套用在新寫和被改到的程式碼。
- 測試用 xUnit，放在 `test/TaiwanUtilities.UnitTests/Postal/`，類別 `sealed`，方法命名 `Method_Scenario_ExpectedResult`，以 `// Arrange`／`// Act`／`// Assert` 分段（052）。
- `PostalData.g.cs` 只能由 Builder 產生，不可手改。
- 四個 DBF 必須來自同一版安裝檔（V2604，資料 2026-09-29）；重新產生後 `RecordCount` 仍是 79,812，既有陣列除 `GeneratedDate` 外不得變動。
- Builder 與下載腳本只能讀這四個檔：`rall1.dbf`、`village1.DBF`、`village.DBF`、`uroad.dbf`。
- repo 裡不放任何混淆表的解碼程式（D1 定案前）。
- 熱路徑零配置：比對直接掃 blob 字元，命中前不建立字串。
- net10.0 Release 的 `TaiwanUtilities.dll` 目前是 6,036,992 bytes，整份計畫做完後增加量不超過 1,000,000 bytes（估算約 +0.95 MB：字串約 0.6 MB、陣列約 0.35 MB，餘裕很小）。
- 推上 `main` 就會自動發佈 NuGet，所以這個分支走 PR，合併前全套測試（目前 1,662 個）要綠。
- commit 用 `buddy:commit`。
- 開工前先 rebase 到已含 `e23d61c`（連江縣英文截斷修正，分支 `fix/lienchiang-english-city`）的 `main`；Task 1 Step 7 重產後 `EnglishCityNames` 應已是 `Lienchiang County`。

## Review Focus

1. **個資表被讀進來**：有人把 Builder 改成「讀整個目錄的 DBF」。期望 Builder 只用檔名常數開檔。Task 1 的 Step 8 用 grep 檢查。
2. **正確路名被改寫**：路名本身正確，但後面接的字湊巧組成某個別名。期望只有「別名比對長度嚴格大於正名比對長度」時才採用別名。Task 2 的 `Tokenize_ExactRoad_IsNotRewritten` 覆蓋，並以全套 `ZipCodeLookupEquivalenceTests` 守住。
3. **路名鍵剛好等於村里名**：例如馬祖 `連江縣南竿鄉介壽村`，`rall1` 把村名當路名鍵。期望維持現行的 Locality＋查得到 209001。Task 3 的 `Parse_RoadKeyEqualToVillageName_KeepsLocality` 覆蓋。
4. **單字區名被舊鄉鎮推導誤配**：例如 `臺南市東市場路` 被配成「東區」。期望詞幹至少兩字才推導。Task 5 的 `MatchDistrictByStem_SingleCharStem_ReturnsZero` 覆蓋。
5. **錯字／村里路徑配置記憶體**：新的比對路徑在熱路徑上 new 字串。期望與既有 Find 相同量級。Task 2、3 各加一列 `AllocationBudgetTests`。

---

## 檔案結構

| 檔案 | 動作 | 責任 |
|---|---|---|
| `tools/postal/Download-PostalDatabase.ps1` | 改 | 安裝後多複製三個補充表（白名單） |
| `tools/postal/Postal.Builder/SupplementTables.cs` | 新 | 讀取並篩選三個補充表，輸出記憶體中的清單 |
| `tools/postal/Postal.Builder/Program.cs` | 改 | `CodegenCommand` 呼叫 `SupplementTables`，寫出新陣列 |
| `tools/postal/Postal.Builder/README.md` | 改 | codegen 輸入說明 |
| `src/TaiwanUtilities/Postal/PostalData.g.cs` | 重產 | 新增村里與別名陣列 |
| `src/TaiwanUtilities/Postal/Internals/PostalLookup.cs` | 改 | 村里、路名別名、行政區詞幹的比對 |
| `src/TaiwanUtilities/Postal/Internals/AddressTokenizer.cs` | 改 | 斷詞順序：舊縣市 → 行政區（含詞幹後備）→ 村里 → 路名（含別名後備） |
| `src/TaiwanUtilities/Postal/PostalAddress.Formatting.cs` | 改 | `ToEnglish()` 支援無路名的村里地址 |
| `test/TaiwanUtilities.UnitTests/Postal/PostalSupplementDataTests.cs` | 新 | 產生資料的不變量 |
| `test/TaiwanUtilities.UnitTests/Postal/RoadAliasTests.cs` | 新 | 路名錯字 |
| `test/TaiwanUtilities.UnitTests/Postal/VillageMatchingTests.cs` | 新 | 村里切分與正名 |
| `test/TaiwanUtilities.UnitTests/Postal/LegacyCountyTests.cs` | 新 | 舊縣市與舊鄉鎮 |
| `test/TaiwanUtilities.UnitTests/Postal/EnglishAddressTests.cs` | 改 | 村里英文 |
| `test/TaiwanUtilities.UnitTests/AllocationBudgetTests.cs` | 改 | 新路徑的配置量預算 |
| `docs/API.md`、`README.md`、`docs/LICENSING.md`、`NOTICE.md` | 改 | 行為與資料來源說明 |

---

### Task 1: 取得並產生補充表資料

**Files:**
- Modify: `tools/postal/Download-PostalDatabase.ps1`（步驟 6）
- Create: `tools/postal/Postal.Builder/SupplementTables.cs`
- Modify: `tools/postal/Postal.Builder/Program.cs`（`CodegenCommand`，約 444–725 行）
- Modify: `tools/postal/Postal.Builder/README.md`
- Regenerate: `src/TaiwanUtilities/Postal/PostalData.g.cs`
- Test: `test/TaiwanUtilities.UnitTests/Postal/PostalSupplementDataTests.cs`

**Interfaces:**
- Produces（`PostalData` 新成員，皆 `internal static readonly`）：
  - `string VillageBlob`、`int[] VillageOffsets`（長度＝村里數＋1）、`int[] DistrictVillageOffsets`（長度＝`DistrictNames.Length`＋1）
  - `string EnglishVillageBlob`、`int[] EnglishVillageOffsets`（與村里索引對齊）
  - `string VillageAliasBlob`、`int[] VillageAliasOffsets`、`VillageAliasTargets`（全域村里索引，型別由 `PickType` 決定，目前會是 `ushort`）、`int[] DistrictVillageAliasOffsets`
  - `string RoadAliasBlob`、`int[] RoadAliasOffsets`、`RoadAliasTargets`（全域群組索引，型別由 `PickType` 決定）、`int[] DistrictRoadAliasOffsets`
  - 各行政區內的村里與別名都依 ordinal 排序，全域順序跟 `DistrictNames` 一致。

- [ ] **Step 1: 準備本機輸入**

從 V2604 安裝目錄的 `DBF/` 複製 `rall1.dbf`、`village1.DBF`、`village.DBF`、`uroad.dbf` 到 `temp/`。`temp/` 現有的 `rall1.dbf` 是 2026-06-29 的舊版，一定要一起換掉。

確認：`python3 -c "import struct;h=open('temp/rall1.dbf','rb').read(8);print(struct.unpack('<I',h[4:8])[0])"` 輸出 `79812`。

- [ ] **Step 2: 寫失敗的資料測試**

```csharp
[Fact]
public void VillageOffsets_CoverWholeBlob_InOrdinalOrderPerDistrict()
// VillageOffsets[0] == 0；最後一個 == VillageBlob.Length；遞增
// DistrictVillageOffsets.Length == PostalData.DistrictNames.Length + 1
// 每個行政區切片內，村里名 string.CompareOrdinal 嚴格遞增

[Fact]
public void AliasTargets_PointIntoTheirOwnDistrict()
// 對每個行政區 d 的每筆 RoadAlias，目標群組落在 [DistrictGroupOffsets[d], DistrictGroupOffsets[d + 1])
// 對每筆 VillageAlias，目標村里落在 [DistrictVillageOffsets[d], DistrictVillageOffsets[d + 1])

[Fact]
public void SupplementData_ContainsKnownEntries()
// 臺北市中正區的路名別名「湳陽街」→ 群組路名「南陽街」
// 臺東縣臺東市的村里別名「豊里里」→ 村里「豐里里」
// 臺北市文山區有村里「木柵里」，英文切片以「Muzha」開頭（Step 8 若縮減掉 " Vil." 也成立）

[Fact]
public void SupplementData_HasPlausibleCounts()
// 村里數 >= 7000；路名別名 >= 30000；村里別名 >= 3000（季更容忍）

[Fact]
public void Aliases_ContainNoUnusableCharacters()
// 所有別名都不含 '？'、'?'、U+FFFD、U+3000、U+E000–U+F8FF
```

- [ ] **Step 3: 確認測試失敗**

Run: `dotnet test test/TaiwanUtilities.UnitTests/ --filter "FullyQualifiedName~PostalSupplementDataTests"`
Expected: 編譯失敗，訊息是 `PostalData` 不含 `VillageBlob` 等成員。

- [ ] **Step 4: 實作 `SupplementTables`**

`internal static class SupplementTables`：
- 檔名常數 `VillageFile = "village1.DBF"`、`VillageAliasFile = "village.DBF"`、`RoadAliasFile = "uroad.dbf"`。
- `string ResolveSibling(string rall1Path, string fileName)`：在 `rall1Path` 同目錄以不分大小寫比對**這個檔名**（Linux 檔名有大小寫）；找不到就丟 `FileNotFoundException`，訊息寫出期望檔名。
- `List<VillageEntry> ReadVillages(string path, ISet<(string City, string District)> districts)`：欄位 `CITY`、`AREA`、`VILLAGE`、`EVILLAGE`；行政區不在 `districts` 的列略過並計數。
- `List<AliasEntry> ReadVillageAliases(string path, IReadOnlyDictionary<(string City, string District), HashSet<string>> villages)`：別名 `VILLAGE`、正名 `VILLAGE1`。依序剔除：相同；含不可用字元；別名結尾不是村／里／裡（D3，也排除鄉／鎮）；兩者 `台`→`臺` 後只差最後一個村／里／裡字（交給程式規則處理）；正名不在該行政區村里清單；別名本身是該區正名；同一別名對到多個正名。
- `List<AliasEntry> ReadRoadAliases(string path, IReadOnlyDictionary<(string City, string District), HashSet<string>> roads)`：別名 `ROAD`、正名 `ROAD1`。保留條件：兩者不同、別名無不可用字元、正名是該區現有路名鍵、別名不是該區現有路名鍵、別名只對到一個正名。
- `sealed record VillageEntry(string City, string District, string Name, string EnglishName)`、`sealed record AliasEntry(string City, string District, string Alias, string Canonical)`。
- 讀檔沿用 `ReadDbfFileStructured` 的 `DbfDataReader`＋`Encoding.GetEncoding("big5")`。

- [ ] **Step 5: 在 `CodegenCommand` 寫出新陣列**

在 `flatGroups` 迴圈中記錄 `(city, district, road) → 群組索引` 與 `(city, district)` 依序清單；迴圈後呼叫 `SupplementTables`，依 `DistrictNames` 順序產生上面 Produces 的陣列，放在 `EnglishRoadOffsets` 之後。字串用 `WriteRoadBlob`，offsets 用 `WriteNumericArray(sw, "int", ...)`，targets 用 `PickType`。主控台多印三行：`村里: N`、`村里別名: N`、`路名別名: N`。

- [ ] **Step 6: 下載腳本複製白名單**

在 `Download-PostalDatabase.ps1` 步驟 6 複製 `rall1.dbf` 之後，從 `C:\Zip33U\DBF\` 複製 `village1.DBF`、`village.DBF`、`uroad.dbf` 到 `Split-Path $OutputPath` 目錄；任一缺檔就 `Write-Error` 並 `exit 1`。Builder `README.md` 補上「codegen 會讀 `rall1.dbf` 同目錄的三個補充表」。

- [ ] **Step 7: 重新產生並跑測試**

Run: `dotnet run --project tools/postal/Postal.Builder --framework net10.0 -- codegen temp/rall1.dbf src/TaiwanUtilities/Postal/PostalData.g.cs`
Expected: 印出 `村里: 7,733`、`村里別名: 5,396`、`路名別名: 41,354`。

Run: `git diff --stat src/TaiwanUtilities/Postal/PostalData.g.cs`，再用 `git diff` 確認既有陣列只有 `GeneratedDate` 那行變動，`RecordCount = 79812` 不變。

Run: `dotnet test test/TaiwanUtilities.UnitTests/`
Expected: 全部通過（含新的 5 個）。

- [ ] **Step 8: 檢查白名單與體積**

Run: `grep -nE "EnumerateFiles|GetFiles|\*\.dbf" tools/postal/Postal.Builder/SupplementTables.cs`
Expected: 只出現在 `ResolveSibling`，且比對的是傳入的單一檔名。

Run: `dotnet build src/TaiwanUtilities/ -c Release -f net10.0`，看 `TaiwanUtilities.dll` 大小。
Expected: 比 6,036,992 bytes 多不到 1,000,000 bytes；把實際數字寫進 commit message。
超標時先做一項縮減：`EnglishVillageBlob` 不存每筆結尾固定的 ` Vil.`，改由 `GetEnglishVillage`（Task 3）補上，約省 77 KB。縮減後仍超標就停下來回報，不要自行放寬上限。

- [ ] **Step 9: Commit**（`buddy:commit`，訊息例：`feat(postal): generate village and road alias tables from Zip33 installer`）

---

### Task 2: 路名錯字別名

**Files:**
- Modify: `src/TaiwanUtilities/Postal/Internals/PostalLookup.cs`
- Modify: `src/TaiwanUtilities/Postal/Internals/AddressTokenizer.cs`（`Tokenize`，約 288–321 行）
- Create: `test/TaiwanUtilities.UnitTests/Postal/RoadAliasTests.cs`
- Modify: `test/TaiwanUtilities.UnitTests/AllocationBudgetTests.cs`

**Interfaces:**
- Consumes: Task 1 的 `RoadAliasBlob`、`RoadAliasOffsets`、`RoadAliasTargets`、`DistrictRoadAliasOffsets`。
- Produces: `internal static int PostalLookup.MatchLongestRoadAlias(string? city, string? district, string text, int index, out int group)`，回傳消耗的輸入字元數（0＝無），`group` 是正名的群組索引。

- [ ] **Step 1: 寫失敗的測試**

```csharp
[Theory]
[InlineData("南投縣草屯鎮嘉與街1號", "542005")]
[InlineData("新竹市北區興港三路1號", "300055")]
[InlineData("臺中市霧峰區復與二段1號", "413004")]
[InlineData("臺中市霧峰區復與2段1號", "413004")]
[InlineData("桃園市龜山區萬壽一段項好巷1號", "333026")]
public void Find_MisspelledRoad_ResolvesThroughAlias(string address, string zip)

[Fact]
public void Parse_MisspelledRoad_ReturnsCanonicalRoad()
// Parse("臺中市霧峰區復與二段1號")：Road == "復興路"、Section == "二段"
// NormalizedAddress == "臺中市霧峰區復興路二段1號"

[Fact]
public void ToEnglish_MisspelledRoad_UsesCanonicalEnglishName()
// Parse("南投縣草屯鎮嘉與街1號").ToEnglish() == "No. 1, Jiaxing St., Caotun Township, Nantou County"

[Fact]
public void Tokenize_ExactRoad_IsNotRewritten()
// Parse("南投縣草屯鎮嘉興街1號").Road == "嘉興街"
// Parse("臺中市霧峰區復興路二段1號").Road == "復興路"
```

`AllocationBudgetTests.Budgets()` 加一列 `{ "ZipCode.Find 路名錯字", ?, delegate { ZipCode.Find("南投縣草屯鎮嘉與街1號"); } }`：先實作，量到實際值後填入約四倍、取 KB 整數。

- [ ] **Step 2: 確認失敗**

Run: `dotnet test test/TaiwanUtilities.UnitTests/ --filter "FullyQualifiedName~RoadAliasTests"`
Expected: `Find_MisspelledRoad_*` 回傳 `ZipCodeNotFoundResult`；`Parse_MisspelledRoad_*` 的 Road 不是 `復興路`。

- [ ] **Step 3: 實作 `MatchLongestRoadAlias`**

先把 `TryMatchBlobRoadPrefix` 的本體抽成 `private static bool TryMatchBlobPrefix(string text, int index, string blob, int start, int end, out int consumed)`（保留臺／台與阿拉伯數字序號的等價），原方法改成呼叫它。`MatchLongestRoadAlias` 掃該區 `DistrictRoadAliasOffsets` 切片，取最長命中，`group = RoadAliasTargets[i]`。

- [ ] **Step 4: 斷詞器加別名後備**

在 `Tokenize` 算出正名路名的 `roadLen` 之後（村里處理完、`AddRoadTokens` 之前），呼叫 `MatchLongestRoadAlias`。**只有別名消耗長度嚴格大於 `roadLen`** 時才改用別名：`matchedRoad = PostalLookup.GetRoad(group)`，`roadLen` 改成別名長度。之後照常 `AddRoadTokens(tokens, cityName, district, matchedRoad)`，所以輸出 token 是正名。

- [ ] **Step 5: 跑測試**

Run: `dotnet test test/TaiwanUtilities.UnitTests/`
Expected: 全部通過；填好 allocation 預算後該列也通過。

- [ ] **Step 6: Commit**（`feat(postal): resolve misspelled road names through the postal alias table`）

---

### Task 3: 村里切分與正名

**Files:**
- Modify: `src/TaiwanUtilities/Postal/Internals/PostalLookup.cs`
- Modify: `src/TaiwanUtilities/Postal/Internals/AddressTokenizer.cs`（`Tokenize` 的村里段、`MatchVillagePrefix`）
- Create: `test/TaiwanUtilities.UnitTests/Postal/VillageMatchingTests.cs`
- Modify: `test/TaiwanUtilities.UnitTests/AllocationBudgetTests.cs`

**Interfaces:**
- Consumes: Task 1 的村里與村里別名陣列；Task 2 的 `TryMatchBlobPrefix`。
- Produces:
  - `internal static int PostalLookup.MatchLongestVillage(string? city, string? district, string text, int index, out int village)`：回傳消耗字元數，`village` 是全域村里索引。
  - `internal static string PostalLookup.GetVillage(int village)`、`internal static string PostalLookup.GetEnglishVillage(int village)`。

比對語意：正名比對時，所有字元臺／台等價，**最後一字**在村／里／裡之間等價；別名比對時只有臺／台等價；取最長；同長時正名優先。

- [ ] **Step 1: 寫失敗的測試**

```csharp
[Theory]
[InlineData("臺東縣臺東市豊里里上海街1號", "豐里里", "上海街", "950008")]
[InlineData("屏東縣新埤鄉新埤裡三民路1號", "新埤村", "三民路", "925022")]
[InlineData("苗栗縣通霄鎮烏湄裡中興路1號", "烏眉里", "中興路", "357006")]
[InlineData("臺北市大安區敦煌裡舟山路1號", "敦煌里", "舟山路", "106032")]
[InlineData("臺南市新化區護國村大同街1號", "護國里", "大同街", "712001")]
public void Parse_VillageVariant_ReturnsCanonicalVillageAndFindsZip(string address, string village, string road, string zip)
// Parse(address).Village == village；.Road == road；ZipCode.Find(address) 的 ZipCode == zip

[Fact]
public void Parse_RoadKeyEqualToVillageName_KeepsLocality()
// Parse("連江縣南竿鄉介壽村1號")：Locality == "介壽村"、Village 為 null
// ZipCode.Find 同一地址 == "209001"

[Fact]
public void Parse_UnknownVillage_FallsBackToUnitSplit()
// Parse("臺北市大安區火星里舟山路1號")：Village == "火星里"、Road == "舟山路"
```

`AllocationBudgetTests` 加一列 `{ "ZipCode.Find 村里別名", ?, delegate { ZipCode.Find("屏東縣新埤鄉新埤裡三民路1號"); } }`，預算填法同 Task 2。

- [ ] **Step 2: 確認失敗**

Run: `dotnet test test/TaiwanUtilities.UnitTests/ --filter "FullyQualifiedName~VillageMatchingTests"`
Expected: 前四列與第五列的 Village 不符；`Parse_RoadKeyEqualToVillageName_KeepsLocality` 與 `Parse_UnknownVillage_*` 目前就會過（守住現況）。

- [ ] **Step 3: 實作 `MatchLongestVillage`、`GetVillage`、`GetEnglishVillage`**

掃該區 `DistrictVillageOffsets` 與 `DistrictVillageAliasOffsets` 兩個切片；別名命中時 `village = VillageAliasTargets[i]`。

- [ ] **Step 4: 斷詞器改成村里優先（有條件）**

在行政區之後、現有路名比對之後：`villageLen = MatchLongestVillage(...)`。**只有 `villageLen > roadLen`** 時，加入村里 token（用 `GetVillage(village)` 的正名，name＝去掉最後一字、unit＝最後一字），`remainingAddress` 前移，再重新算路名（含 Task 2 的別名後備）。否則維持現行流程（含「路名後面緊接村／里就作廢」與 `MatchVillagePrefix` 後備）。

- [ ] **Step 5: 跑全套測試**

Run: `dotnet test test/TaiwanUtilities.UnitTests/`
Expected: 全部通過。`LocalityTests`（永嘉新村）、`RoadSegmentationTests`（樹德里鐵路街）、`MultiSubNumberTests`（光復里第30鄰）、`ForestRoadBranchTests`（太平村）都不能改預期值。

- [ ] **Step 6: Commit**（`feat(postal): segment and canonicalize villages from postal village data`）

---

### Task 4: 無路名村里地址的英文

**Files:**
- Modify: `src/TaiwanUtilities/Postal/PostalAddress.Formatting.cs`（`ToEnglish`，約 193–245 行）
- Modify: `src/TaiwanUtilities/Postal/Internals/PostalLookup.cs`
- Modify: `test/TaiwanUtilities.UnitTests/Postal/EnglishAddressTests.cs`
- Modify: `docs/API.md`（第 237 行）、`README.md`（第 95 行）

**Interfaces:**
- Consumes: Task 3 的 `MatchLongestVillage`、`GetEnglishVillage`。
- Produces: `internal static bool PostalLookup.TryFindDistrictIndexed(string? city, string? district, out int cityIdx, out int districtIdx)`。

- [ ] **Step 1: 寫失敗的測試**

```csharp
[Fact]
public void ToEnglish_VillageAddressWithoutRoad_UsesOfficialVillageName()
// Parse("臺北市文山區木柵里10鄰5號").ToEnglish() == "No. 5, Muzha Vil., Wenshan Dist., Taipei City"

[Fact]
public void ToEnglish_UnknownVillageWithoutRoad_ReturnsNull()
// Parse("臺北市文山區火星里5號").ToEnglish() 為 null

[Fact]
public void ToEnglish_AddressWithRoad_OmitsVillage()
// Parse("高雄市鼓山區樹德里鐵路街3號").ToEnglish() 不含 "Vil."
```

- [ ] **Step 2: 確認失敗**

Run: `dotnet test test/TaiwanUtilities.UnitTests/ --filter "FullyQualifiedName~EnglishAddressTests"`
Expected: 第一個測試拿到 `null`。

- [ ] **Step 3: 實作**

`ToEnglish()` 開頭的「沒有路名就回傳 null」改成：沒有路名但有 `Village`，且 `TryFindDistrictIndexed` 成功、`MatchLongestVillage(City, District, Village, 0, out var v) == Village.Length` 時，輸出 `樓層, 門牌, 弄, 巷, EnglishVillage, EnglishDistrict, EnglishCity`（`Neighborhood` 不輸出，見 D4）。有路名時行為不變。

- [ ] **Step 4: 更新文件**

`docs/API.md` 第 237 行與 `README.md` 第 95 行改成：「缺少縣市或行政區，或路名與村里都查不到官方英譯時回傳 `null`；沒有路名的村里地址會輸出官方村里英譯」。

- [ ] **Step 5: 跑測試**

Run: `dotnet test test/TaiwanUtilities.UnitTests/`
Expected: 全部通過（`ReadmeSampleTests` 會比對 README 範例，要一起綠）。

- [ ] **Step 6: Commit**（`feat(postal): format road-less village addresses in English`）

---

### Task 5: 舊縣市與舊鄉鎮寫法（取代 `ocity`）

**Files:**
- Modify: `src/TaiwanUtilities/Postal/Internals/AddressTokenizer.cs`（`s_allCities` 附近、`Tokenize` 的縣市與行政區段）
- Modify: `src/TaiwanUtilities/Postal/Internals/PostalLookup.cs`
- Create: `test/TaiwanUtilities.UnitTests/Postal/LegacyCountyTests.cs`

**Interfaces:**
- Produces: `internal static int PostalLookup.MatchDistrictByStem(string? city, string text, int index, out int district)`：行政區名去掉最後一字為詞幹，詞幹長度至少 2，且輸入中詞幹後緊接市／鎮／鄉／區之一；回傳消耗字元數（詞幹＋1），`district` 為行政區索引；取最長詞幹。

舊縣市對照（固定五組，臺／台等價）：`臺北縣→新北市`、`桃園縣→桃園市`、`臺中縣→臺中市`、`臺南縣→臺南市`、`高雄縣→高雄市`。

- [ ] **Step 1: 寫失敗的測試**

```csharp
[Theory]
[InlineData("臺北縣板橋市干城路1號", "新北市板橋區干城路1號")]
[InlineData("台北縣瑞芳鎮東和路1號", "新北市瑞芳區東和路1號")]
[InlineData("桃園縣桃園市中正路1號", "桃園市桃園區中正路1號")]
[InlineData("臺南縣新營市南新街1號", "臺南市新營區南新街1號")]
[InlineData("高雄縣岡山鎮大德三路1號", "高雄市岡山區大德三路1號")]
[InlineData("新北市板橋市干城路1號", "新北市板橋區干城路1號")]
public void Find_LegacyCountyOrTownship_MatchesModernAddress(string legacy, string modern)
// 兩者都是 ZipCodeFoundResult，且 ZipCode 相同

[Fact]
public void Parse_LegacyCounty_ReturnsCurrentCityAndDistrict()
// Parse("臺北縣板橋市干城路1號")：City == "新北市"、District == "板橋區"

[Fact]
public void MatchDistrictByStem_SingleCharStem_ReturnsZero()
// PostalLookup.MatchDistrictByStem("臺南市", "東市場路1號", 0, out _) == 0
```

- [ ] **Step 2: 確認失敗**

Run: `dotnet test test/TaiwanUtilities.UnitTests/ --filter "FullyQualifiedName~LegacyCountyTests"`
Expected: 舊寫法那一側回傳 `ZipCodeNotFoundResult`；編譯失敗於 `MatchDistrictByStem` 不存在。

- [ ] **Step 3: 實作**

`s_allCities` 都沒命中時，再比對舊縣市表，命中就用**現行**縣市名產生 city token。行政區：`MatchLongestDistrict` 回傳 0 時才呼叫 `MatchDistrictByStem`（對所有縣市生效），命中就用正式區名產生 district token。

- [ ] **Step 4: 跑全套測試**

Run: `dotnet test test/TaiwanUtilities.UnitTests/`
Expected: 全部通過；`DistrictSegmentationTests` 預期值不變。

- [ ] **Step 5: Commit**（`feat(postal): accept pre-2010 county and township names`）

---

### Task 6: 文件與資料來源（D2 定案後）

**Files:**
- Modify: `docs/LICENSING.md`（郵遞區號資料一節，約 55–75 行）、`NOTICE.md`（第 7–14 行）
- Modify: `docs/API.md`（Postal 章節：`Village` 回傳正名、路名錯字會被更正、接受舊縣市寫法）

- [ ] **Step 1: 依 D2 的措辭改寫資料來源**：來源改為「中華郵政官網 3+3 郵遞區號應用系統安裝檔」，授權依「中華郵政股份有限公司 3+3 郵遞區號公開授權聲明」，列出使用的四個表；保留中華郵政署名。
- [ ] **Step 2: 更新 `docs/API.md`** 的 `PostalAddress` 屬性表與 `Parse` 說明（D3、D5 的行為）。
- [ ] **Step 3: 驗證**：`dotnet test test/TaiwanUtilities.UnitTests/ --filter "FullyQualifiedName~ReadmeSampleTests"` 通過。
- [ ] **Step 4: Commit**（`docs(postal): document Zip33 supplementary tables and data source`）

---

## 不在這次範圍

- 混淆表（`vg`、`VN`、`VR1`、`nr`、`ocity`）的解碼與整合（D1）。
- `errword.dbf`（152 筆錯字）、`userroad.dbf`（720 筆改名對照）、`UWORD.DBF`（造字）：量小，之後要做再另開計畫。
