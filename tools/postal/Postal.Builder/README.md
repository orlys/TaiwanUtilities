# Postal.Builder - 郵遞區號資料工具

將中華郵政 3+3 郵遞區號資料（DBF）展開為靜態 C# 資料，並提供檢查與驗證工具。

## 功能

### 1. 生成靜態資料 (codegen) — 主要用途

將 `rall1.dbf` 展開為 `PostalData.g.cs`（全域 SoA 陣列 + 路名 blob + 階層索引），
編譯進 `TaiwanUtilities.dll`，執行期零讀檔、零反射。
規則所在的巷弄有附號時（SCOOP 寫「439之 17巷全」，DBF 的 LANE 欄只存得下 439），附號另存在依規則索引排序的稀疏表 `SubstreetSubRules`／`LaneSubs`／`AlleySubs`。

```bash
dotnet run -- codegen <input.dbf> <output.g.cs>

# 範例（於 repo 根目錄）
dotnet run --project tools/postal/Postal.Builder -- codegen temp/rall1.dbf src/TaiwanUtilities/Postal/PostalData.g.cs
```

寫檔前會逐筆比對 rall1 的 SCOOP 和結構化欄位（LANE、NO_BGN、NO_END、EVEN、FLOOR 等）：SCOOP 不符已知文法，或 SCOOP 明寫的值（門牌、附號、巷弄、單雙號、樓層）和欄位對不上，就列出這些資料列並以結束碼 1 結束，不寫入輸出檔。郵局填的佔位值（以上的迄 9999、以下的起 1、含附號的 9999、樓層以上的 99）不比，換了寫法不影響更新。出現這種情況代表郵局資料有產生器不懂的新寫法，要先更新 `ScopeText`／`ScopeRuleEncoder` 再產生。

排序後會做一次自我檢查並印出摘要（不擋產生）：用執行期的比對邏輯查每一列 SCOOP 明寫的端點，算出查回本列郵遞區號、讓給較窄或限定樓層的列、同一 SCOOP 重複列（同一門牌多個大宗戶）與可疑的數量，可疑的列出前 20 筆。可疑代表端點被同寬或較寬的列搶走或查不到，要檢查排序或編碼。

自我檢查之後讀官方答案表 `OfficialAnswers.tsv`（內嵌在產生器裡）：rall1 對同一個門牌列了不只一個郵遞區號時，記下中華郵政答案的門牌。表目前是空的；列只能來自中華郵政網站的 3+3 郵遞區號查詢（資料就是 rall1）或中華郵政人員的答覆，來源與查詢日期寫在表裡。每一列是一條路上的一段門牌（rall1 SCOOP 的寫法）和答案，附上查過的門牌，以及查詢當時 rall1 在這些門牌上的候選郵遞區號（查到的列、同一個 SCOOP 的列與範圍也收下這些門牌的列）。產生器檢查答案是候選之一、路名在 rall1、範圍合文法、查過的門牌都在範圍內、同一條路的範圍不重複也不重疊、範圍裡沒有 rall1 另列、比它窄、郵遞區號不同的列，候選郵遞區號和現在的 rall1 相同，以及範圍裡每個門牌（查過的門牌、範圍裡的主號、rall1 列明寫的端點；「各巷全」是每一條巷的 1號）rall1 都給了這個郵遞區號；不符就列出問題並以結束碼 1 結束，不寫入輸出檔。候選不同代表 rall1 改版了（例如大宗收件單位少了一個、同一個範圍換了郵遞區號），要重新查證那一列，查完再更新答案與候選。查過的門牌只靠 rall1 就查得到同樣答案的列，會印出警告（不擋產生），代表這一列可以刪掉。在 GitHub Actions 下，錯誤與警告另外印成 workflow 註記並寫進步驟摘要。

這些列接在所有路段的規則之後，不算進任何一條路；`OfficialAnswerRuleSets` 記有官方答案的路（以該路第一條規則的全域索引為鍵，遞增），`OfficialAnswerRuleOffsets` 記它們的列在哪。查詢時 `PostalRuleSet.TryMatch` 先比這些列，完全符合、明寫這個門牌，或沒寫樓層時涵蓋 1 樓就用它。表裡寫「全」的列（單全、雙全、「5巷全」）收的和 rall1 同一個 SCOOP 一樣，連同其中的巷弄；有端點的範圍只收地址就在那一層的門牌，範圍裡的巷弄照 rall1，查過的巷要跟表走就另列（「5巷全」）。「各巷全」是表自己的寫法（rall1 SCOOP 沒有）：一條路的每一條巷（含 N之k巷）連同巷裡的弄，路上的門牌和直接在路上的弄不收，編成巷號 1 至 65535 的規則（執行期對一段巷號不比巷的附號）；那條路上 rall1 除了不分單雙號的「全」以外，收得到巷的列都算被它蓋掉，產生器會回報。要加列時，先查分界兩側的門牌，把查過的門牌一起寫進去，候選欄先只寫答案跑一次 codegen，照錯誤訊息裡現在的候選填上；答案不在現在的候選裡就不能列。

CI（`update-postal-database.yml`）每月 2 日自動執行此命令；生成物只差產生日期時視為資料沒有變動，不 commit。有實質變動時先用產生的資料跑函式庫與 Postal.Builder 的單元測試，通過才 commit 到 main 並觸發發佈；codegen 拒寫或測試失敗時 main 不動，產生的檔案推到 `postal-update/review` 分支，開（或更新）PR／issue 給人看，完整 log 在那次執行的 artifact。流程見 [.github/workflows/README.md](../../../.github/workflows/README.md#update-postal-databaseyml)。

### 2. 檢查 DBF 結構 (inspect)

```bash
dotnet run -- inspect <file.dbf>
```

輸出 DBF 欄位結構與前 5 筆記錄範例。

### 3. 驗證資料集 (validate)

```bash
dotnet run -- validate <file> [--verbose]
```

檢查郵遞區號格式（3/5/6 碼）、必要欄位、重複地址等。

### 4. 統計資訊 (stats)

```bash
dotnet run -- stats <file>
```

### 5. 欄位分析 (analyze-department / analyze-roads)

```bash
dotnet run -- dept    # 分析 DEPARTMENT 欄位
dotnet run -- roads   # 分析路名分佈
```

## 輸入格式

來源：中華郵政「3+3 郵遞區號應用系統」`rall1.dbf`
（可用 `tools/postal/Download-PostalDatabase.ps1` 自動下載）

codegen 還會讀 `rall1.dbf` 同目錄的三個補充表（只開這三個固定檔名）：
`village1.DBF`（村里與英文名）、`village.DBF`（村里別名）、`uroad.dbf`（路名別名）。
官方答案表 `OfficialAnswers.tsv`（目前是空的）在產生器專案裡、編譯時內嵌，不從輸入目錄讀。

**使用欄位：**
- `CITY`, `AREA`, `ROAD`: 縣市、區域、道路
- `ZIPCODE`: 郵遞區號（6 碼）
- `SCOOP`: 投遞範圍
- `LANE`, `ALLEY`, `NO_BGN`, `NO_END`, `EVEN` 等結構化欄位

**特點：**
- 官方資料，最準確
- BIG5 編碼，自動處理
- 約 80,000 筆記錄

## 輸出

**位置：** `src/TaiwanUtilities/Postal/PostalData.g.cs`

- 純靜態 C# 資料（primitive array initializer → PE RVA blob）
- 約 45,000 個路名群組、80,000 筆規則
- 由手寫的 `PostalLookup`（三層二分搜尋）查詢

## 技術細節

### 依賴套件

- **DbfDataReader** (0.8.0): 讀取 .dbf 檔案
- **CsvHelper**: 讀取 CSV 資料來源
- **System.Text.Encoding.CodePages**: BIG5 編碼支援

### 編碼處理

```csharp
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
Encoding big5 = Encoding.GetEncoding("big5");
```

## 授權

本工具為 TaiwanUtilities 專案的一部分，遵循 MIT 授權條款。
