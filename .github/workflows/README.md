# GitHub Actions Workflows

此目錄包含 TaiwanUtilities 專案的自動化工作流程。

## ci.yml

持續整合與持續部署流程。

### 觸發方式
- **Pull Request** → 建置和測試
- **推送到 master** → 建置、測試、發布預覽版本
- **推送標籤 (v*)** → 建置、測試、發布正式版本

### 建置矩陣
- **平台**: Ubuntu、Windows、macOS
- **步驟**: 還原 → 下載郵遞區號 DB → 建置 → 測試 → 打包 → 發布

---

## update-holidays.yml

每日同步辦公日曆表資料。

### 觸發方式
- **定期執行**: 每天 UTC 02:00（台灣時間 10:00）
- **手動觸發**: workflow_dispatch

### 執行步驟
1. 從行政院人事行政總處 API 取得最新辦公日曆表
2. 解析 CSV 資料，分類假日類型（一般、勞動節、軍人節）
3. 寫入 `data/holidays/<年份>.csv`
4. 如有變更，合併所有年份並建立 GitHub Release

---

## update-postal-database.yml

每月檢查並更新郵遞區號資料庫。

### 觸發方式
- **定期執行**: 每月 2 日 UTC 00:00（台灣時間 08:00）
- **手動觸發**: workflow_dispatch

### 執行步驟
1. 下載中華郵政最新安裝檔，取出 rall1.dbf 與三個補充表（village1.DBF、village.DBF、uroad.dbf）
2. 使用 Postal.Builder codegen 產生 `PostalData.g.cs`（同時讀取 rall1.dbf 同目錄的三個補充表）
3. 用產生的資料建置函式庫驗證
4. 資料有變動（不只產生日期）才 commit 並推送 `PostalData.g.cs`，再觸發 CI 發佈

### 系統需求
- **Runner**: `windows-latest`（安裝檔僅支援 Windows）
- **.NET SDK**: 依根目錄的 `global.json`（最新的 .NET LTS）
- **7-Zip**: Windows runner 已預裝

---

## update-dotnet-versions.yml

每月檢查微軟仍受支援的 .NET LTS 版本，讓目標框架跟著支援週期走。

### 觸發方式
- **定期執行**: 每月 15 日 UTC 00:00（台灣時間 08:00）。
  微軟在每月第二個星期二發布更新，新 LTS 正式發行與結束支援也在這天，15 日一定已經反映
- **手動觸發**: workflow_dispatch

### 執行步驟
1. 用目前 `global.json` 的 SDK 跑 `tools/dotnet-versions/DotNetVersionUpdater.Tests`
2. 執行 `tools/dotnet-versions/DotNetVersionUpdater`：讀微軟的 [releases-index.json](https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json)，release-type 為 `lts` 且 support-phase 為 `active` 或 `maintenance` 的版本算仍受支援
3. 改寫 `Directory.Build.props` 的 `SupportedNetTargetFrameworks`（程式庫，另加 netstandard2.0 與 net472）、`LatestNetTargetFramework`（單一目標的測試與工具專案），以及 `global.json` 的 SDK 版本
4. 沒有變動就結束；有變動就依改寫後的 `global.json` 重新安裝 SDK，建置程式庫、跑單元測試，通過才 commit 並推送，再觸發 CI 發佈。
   建置或測試失敗時 job 失敗，不推送

所有 workflow 的 .NET SDK 都由 `global.json` 決定（`actions/setup-dotnet` 的 `global-json-file`），這個 workflow 不必改 workflow 檔（`GITHUB_TOKEN` 不能推送 `.github/workflows` 的變更）。

---

## 故障排除

### 下載失敗
- 中華郵政或政府資料平台暫時無法訪問
- 檢查 workflow 日誌確認錯誤

### 測試失敗
- 資料變更導致測試案例失效
- 檢查測試日誌，更新測試案例

### 權限需求
- `contents: write` - 建立分支和提交
- `pull-requests: write` - 建立 Pull Request

這些權限由 `GITHUB_TOKEN` 自動提供。

---

## 相關資源

- [工具腳本文件](../../tools/postal/README.md)
- [Postal.Builder 文件](../../tools/postal/Postal.Builder/README.md)
- [專案 README](../../README.md)
