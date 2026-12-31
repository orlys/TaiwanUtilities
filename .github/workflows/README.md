# GitHub Actions Workflows

此目錄包含 TaiwanUtilities 專案的自動化工作流程。

## ci.yml

持續整合與持續部署流程。

### 觸發方式
- **Pull Request（目標 main）** → 建置和測試
- **推送到 main 或 dev** → 建置和測試；推送到 main 且有影響套件內容的變動時，再發佈 NuGet
- **手動觸發（workflow_dispatch）** → 建置、測試，並強制發佈（跳過路徑過濾）。
  排程 workflow 用 `GITHUB_TOKEN` 推送後，以這個方式啟動發佈

### 建置與測試（build-and-test）
- **平台**: Ubuntu、Windows、macOS
- **步驟**: 依 `global.json` 安裝 SDK → 安裝 dotnet-t4 → 還原 → 以 T4 產生假日資料 → 建置（Release）→ 測試 → 在 Linux 上跑 `tools/holidays/` 與 `tools/postal/` 的 Python 單元測試 → 上傳測試結果
- 測試跑方案裡所有的測試專案：`TaiwanUtilities.UnitTests`、`DotNetVersionUpdater.Tests` 與 `ReleaseVersion.Tests`（版號計算）

### 發佈（changes、pack-and-publish）
- **發佈條件**: `src/`、`data/`、`Directory.Build.props`、`README.md`、`LICENSE` 有變動，或推送前的 commit 無法解析（首次推送、強制推送）；手動觸發一律發佈。
  只改 `docs/`、`test/`、`tools/`、`.github/`、`global.json` 不發佈
- **版號**: `<VersionPrefix>.<yyyyMMdd><NN>`，`VersionPrefix` 取自 `Directory.Build.props`，日期為台北日期，NN 為當日合併或推送到 main 的次數減 1（只數 first-parent，合併 PR 算一次；00–99）。超過 99 時發佈失敗，不會截斷成重複版號。計算在 `tools/release-version`，有單元測試
- **步驟**: 打包 → 以 Trusted Publishing（OIDC）取得臨時 API 金鑰 → 推送到 nuget.org → 取消列出所有舊版本 → 更新滾動式的 `package-latest` GitHub Release

### 程式碼掃描（codeql）
- 以 CodeQL 分析 C# 程式碼，推送標籤以外的事件都會執行

---

## update-holidays.yml

每日同步辦公日曆表資料。

### 觸發方式
- **定期執行**: 每天 UTC 02:00（台灣時間 10:00）
- **手動觸發**: workflow_dispatch

### 執行步驟
1. 跑 `tools/holidays/` 的單元測試，再執行 `tools/holidays/sync_holidays.py`
2. 從行政院人事行政總處 API 取得最新辦公日曆表；同一年有多個檔案時取檔名日期最新的版本，不取 Google 行事曆專用檔
3. 解析 CSV 資料，分類假日類型（一般、勞動節、軍人節）
4. 寫入 `data/holidays/<年份>.csv`
5. 如有變更，合併所有年份並建立 GitHub Release

另有一個 keepalive job 每天重新啟用 `update-holidays.yml`、`update-postal-database.yml` 與 `update-dotnet-versions.yml`：
公開 repo 60 天沒有活動時，GitHub 會停用排程。

---

## update-postal-database.yml

每月檢查並更新郵遞區號資料庫。

### 觸發方式
- **定期執行**: 每月 2 日 UTC 00:00（台灣時間 08:00）
- **手動觸發**: workflow_dispatch

### 執行步驟
1. 跑 `tools/postal/` 的 Python 單元測試（`postal_update.py` 的判斷）
2. 下載中華郵政最新安裝檔，取出 rall1.dbf 與三個補充表（village1.DBF、village.DBF、uroad.dbf）
3. 使用 Postal.Builder codegen 產生 `PostalData.g.cs`（同時讀取 rall1.dbf 同目錄的三個補充表，並對照內嵌的官方答案表），輸出存進 `postal-update.log`
4. 資料只差產生日期時捨棄，不測試也不提交
5. 資料有變動時，先用產生的資料跑 `TaiwanUtilities.UnitTests` 與 `Postal.Builder.UnitTests`（輸出附加到同一份 log）
6. 由 `tools/postal/postal_update.py decide` 決定下一步：
   - **測試通過** → commit 並推送 `PostalData.g.cs`，再觸發 CI 發佈
   - **codegen 拒寫或測試失敗** → 交給人看，main 不動，假日資料照常發佈；job 以失敗結束：
     - 完整 log 上傳成這次執行的 artifact `postal-update-log`，不進任何 commit（上傳失敗不擋後面的步驟）；
     - 測試失敗時，產生的 `PostalData.g.cs` 強制推到固定的分支 `postal-update/review`（codegen 拒寫時沒有新檔案，分支不動）。推之前用 compare API 看分支上比 main 多出的 commit：作者或提交者有不是 `github-actions[bot]` 的（有人在分支上修正），或查不到分支狀態，而且 workflow 為這個分支開的 PR 或 issue 還開著，就不推，只留言；都關了代表之前的修正已經合併或放棄，照樣強制推送並開新的（`postal_update.py branch` 決定）；
     - codegen 拒寫時，說明請人看 log 找原因（官方答案表和新的 rall1 對不上，或 SCOOP 有新寫法），從 main 開新分支修正並在本機跑 codegen，合併後再手動觸發這個 workflow；
     - 說明由 `postal_update.py body` 產生，附 log 尾巴。已經有從 `postal-update/review` 開著的 PR，或標題相同、還開著的 issue，就在那裡留言（`postal_update.py target` 決定）；都沒有才開新的：測試失敗時開 PR，codegen 拒寫時開 issue。
     codegen 拒寫可能是官方答案表（`tools/postal/Postal.Builder/OfficialAnswers.tsv`，目前是空的；列只能來自中華郵政網站的 3+3 郵遞區號查詢或中華郵政人員的答覆）和新的 rall1 對不上，要重新查證那幾列；
     也可能是 SCOOP 有產生器不懂的新寫法，原因看 log
   - **資料沒有變動** → 結束

開 PR 需要 repo 設定的「Allow GitHub Actions to create and approve pull requests」；沒開時 `GITHUB_TOKEN` 不能開 PR，改開一個內容相同的 issue。
用 `GITHUB_TOKEN` 開的 PR 不會觸發 `ci.yml` 的 `pull_request`，PR 上沒有檢查；要有人推一個 commit，或關閉再重開 PR，CI 才會跑。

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
3. 改寫 `Directory.Build.props` 的 `SupportedNetTargetFrameworks`（程式庫，另加 netstandard2.0 與 net472）、
   `LatestNetTargetFramework`（單一目標的測試與工具專案），以及 `global.json` 的 SDK 版本
4. 沒有變動就結束；有變動就依改寫後的 `global.json` 重新安裝 SDK，跟 ci.yml 一樣建置整個方案、跑所有測試，通過才 commit 並推送，再觸發 CI 發佈。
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
- `issues: write` - 不能開 PR 時改開 issue（update-postal-database.yml）

這些權限由 `GITHUB_TOKEN` 自動提供。

---

## 相關資源

- [工具腳本文件](../../tools/postal/README.md)
- [Postal.Builder 文件](../../tools/postal/Postal.Builder/README.md)
- [專案 README](../../README.md)
