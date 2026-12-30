# TaiwanUtilities 文件網站設計

- 日期：2026-12-30
- 狀態：已核可（2026-12-30）
- 版面草圖：<https://claude.ai/artifact/DaVENEoKVZJoFdoTCXETwU>（首頁與「證號驗證」功能頁，手機寬度 390px；特殊區塊的樣子在「視覺」有文字描述）
- 標「（判斷）」的項目是設計者代為決定的，核可時請一併確認。

## 目的與動機

TaiwanUtilities 目前只有 GitHub README 和 NuGet 頁面，Google 搜「C# 3+3 郵遞區號」「C# 身分證驗證」「民國年轉換」這類中文長尾查詢時找不到它。這個網站要：

1. **讓 Google 收錄**：每個功能一頁，標題和內文對準台灣開發者會打的中文查詢。
2. **符合 AX（Agent Experience）**：ChatGPT、Claude、Copilot、Cursor 這類 AI 寫程式助手讀得懂、引用得對、寫得出正確的程式碼。
3. **在手機上好看**：維護者主要用手機看。Google 也是以行動版內容建立索引。

讀者有三種：用中文搜尋的台灣 .NET 開發者、用英文搜尋的其他開發者，以及替開發者讀文件的 AI 助手。

## 目標

- 靜態說明頁（使用者選 A）。
- 頁面：首頁、11 個功能頁（含證號總覽）、常見問題，共 13 頁（見「頁面與內容」），另有 API 參考與英文版（見「API 參考」「英文版」）。
- 站內搜尋、深色模式、社群預覽圖（見同名段落）。
- 每頁同時輸出 HTML 和內容相同的 Markdown 副本。
- 網站根目錄輸出 `llms.txt`、`llms-full.txt`、`sitemap.xml`。
- 每頁有 JSON-LD 結構化資料。
- 符合 WCAG 2.2 AA。
- 視覺沿用 homelab 圖表的黑白編輯風格（見「視覺」）。
- 範例程式碼的結果有測試把關，不會跟套件行為脫節。
- 部署在 GitHub Pages：<https://orlys.github.io/TaiwanUtilities/>，由 GitHub Actions 建置與部署。

## 反目標（做出來也算失敗的情況）

- 內容要靠 JavaScript 才看得到。
- 把 `docs/` 裡的內部規劃文件公開到網站上。
- HTML、Markdown 副本、`llms-full.txt` 各自維護，內容不同步。
- 範例程式碼編譯不過，或註解寫的結果跟實際行為不同。
- 引入 Node.js 等第二套工具鏈，或大型網站框架。
- 網站內容出現 3+3 安裝檔裡含個資或混淆過的表格（ZIP33 計畫 D1）。

## 限制

- **產生器只在 repo 裡用**：產生器放在 `site/Site.Builder`，跟網站內容同一個資料夾（使用者決定，見「建置與部署」的目錄結構），加進 `TaiwanUtilities.slnx`。.NET 10，唯一的外部套件是 Markdig，不進 NuGet 套件。
- **遵守程式碼規範**：產生器遵守 `~/source/dotnet-project/rules`，例如 var、不用 `=>` 成員、註解寫在程式碼上方、sealed、繁中 XML 文件註解。
- **不觸發 NuGet 發佈**：網站的變動不能觸發 NuGet 發佈。`ci.yml` 只在 `src/`、`data/`、`Directory.Build.props`、`README.md`、`LICENSE` 變動時發佈，`site/` 本來就不在其中，保持如此。網站不能放在 `src/` 底下，否則每次改內容都會發一次 NuGet。
- **網址有子路徑**：GitHub Pages 專案網站的網址有子路徑 `/TaiwanUtilities/`。頁面內的連結與資源路徑都要在這個子路徑下正確運作。
- **管不到根目錄的 `robots.txt`**：根網域 `orlys.github.io` 屬於另一個 repo，目前沒有開 Pages，`/robots.txt` 回 404。爬蟲把 404 當作全部允許，所以不需要 `robots.txt`。sitemap 改由維護者在 Google Search Console 提交。放在子路徑的 `robots.txt` 會被忽略，不要產生。
- **內容以最新版為準**：網站描述 NuGet 上的最新版。NuGet 只保留最新版，舊版會 unlist。內容會提到 PR #6（ZIP33 補充表，已合併）帶來的行為，例如錯字路名改回傳正名。
- **用語**：中文頁用繁體中文、台灣用語。英文頁的地名拼法與套件 `ToEnglish()` 的輸出一致，例如 `Taipei City`、`Zhongzheng Dist.`。

## 做法（已選定：做法 2）

| 做法 | 內容 | 取捨 |
|---|---|---|
| 1. 手寫 HTML 加共用 CSS | 每頁直接寫 HTML | 最簡單。但 AX 要求每頁都有 Markdown 副本與 `llms-full.txt`，同一份內容得維護兩、三次，一定會不同步。**AX 需求出現後放棄。** |
| **2. Markdown 加小型 .NET 產生器** | 內容只寫一份 Markdown，產生器套模板輸出 HTML、`.md` 副本、`llms.txt`、`llms-full.txt`、sitemap | 單一來源，跟專案同為 .NET。需要自己寫一支約數百行的產生器。**使用者選這個。** |
| 3. 現成網站產生器（DocFX、Jekyll、Hugo、Astro、VitePress） | 用現成主題改樣式 | 要改到 homelab 風格得跟主題對抗。Markdown 副本和 `llms.txt` 得靠外掛或額外設定，Pages 內建的 Jekyll 又限制外掛。Hugo、Astro、VitePress 會多一套工具鏈。放棄。 |

## 頁面與內容

**網址規則**（SEO 檢查後補上）：
- 網站根網址只在一個常數裡定義：`https://orlys.github.io/TaiwanUtilities`。canonical、sitemap、hreflang、`og:url`、JSON-LD 的 `@id` 與 `url`、`llms.txt` 的連結，全部由這個常數產生，一律是絕對網址。頁內連結用含子路徑的根相對路徑（`/TaiwanUtilities/...`）。
- 首頁、英文首頁、API 總覽以斜線結尾：`/TaiwanUtilities/`、`/TaiwanUtilities/en/`、`/TaiwanUtilities/api/`，輸出成該資料夾的 `index.html`。其他頁不加副檔名、不加斜線，例如 `/TaiwanUtilities/identifiers`，輸出成 `identifiers.html`。
- 路徑一律用 kebab-case（全小寫、單字之間用連字號），API 頁也是（`/api/taiwan-identifiers`）。GitHub Pages 的路徑分大小寫，混用大小寫會有人連到 404。
- 子頁一律平鋪，不做「同名檔案加同名資料夾」（例如同時有 `identifiers.html` 和 `identifiers/`），避免 GitHub Pages 對 `/identifiers` 與 `/identifiers/` 的處理不一致。
- Markdown 副本是同一路徑加 `.md`；以斜線結尾的頁面用 `index.md`（例 `/TaiwanUtilities/api/index.md`）。
- 產生器檢查：所有輸出的絕對網址都以根網址常數開頭，否則讓 CI 失敗。部署後用 smoke test 實際打一輪網址（見「建置與部署」）。

**一個查詢主題一頁**（使用者決定，SEO 檢查後）：搜尋單一主題時，專門講那件事的頁面會贏過什麼都講的頁面，所以證號、地址英譯、國定假日各自拆頁。

| 路徑 | 頁面 | 主要對準的查詢 | 內容來源 |
|---|---|---|---|
| `/` | 首頁 | TaiwanUtilities、台灣 .NET 套件 | README 開頭 |
| `/zipcode` | 3+3 郵遞區號 | C# 3+3 郵遞區號查詢、郵遞區號 API、離線免申請 | README「郵遞區號」、`docs/API.md` |
| `/address` | 台灣地址解析 | C# 台灣地址解析、地址拆解 | README「地址」、`docs/API.md`、`docs/POSTAL_ADDRESS_GENERATOR_API.md` |
| `/address-english` | 地址中翻英 | 地址中翻英、英文地址 API、中華郵政英文地址格式 | README「地址」的 `ToEnglish()` 段 |
| `/identifiers` | 證號驗證總覽 | 台灣證號驗證、C# 證號驗證、自然人憑證號碼驗證 | README「證號」 |
| `/national-id` | 身分證字號與居留證號 | C# 身分證字號驗證、居留證號（統一證號）驗證、身分證檢查碼 | README「證號」、`NationalIdentificationCardNumber` 的 XML 註解 |
| `/business-number` | 統一編號 | 統一編號驗證規則、2023 年新制（可被 5 整除）、統編檢查碼 | README「證號」、財政部公告 |
| `/einvoice` | 手機條碼與捐贈碼 | 電子發票手機條碼驗證、捐贈碼驗證 | README「證號」 |
| `/roc-date` | 民國日期 | C# 民國年轉西元、民國日期解析與格式化 | README「民國日期」 |
| `/holidays` | 國定假日 | 國定假日 API、辦公日曆表、補班日、工作日判斷 | README「假日資料」 |
| `/chinese-numerals` | 中文數字與大寫金額 | C# 中文數字轉換、國字大寫金額、支票金額 | README「中文數字」 |
| `/profanity` | 中文髒話過濾 | C# 中文髒話過濾、不雅字詞偵測 | README「中文髒話」、`docs/PROFANITY_FALSE_POSITIVE_REVIEW.md` 的量測摘要 |
| `/faq` | 常見問題 | TaiwanUtilities 資料更新、版本、授權 | README「常見問題」「相容性」「授權」、`docs/LICENSING.md` |

- **證號總覽頁**：一張表列出五種證號各自的用途、`TaiwanIdentifiers` 上的屬性名稱、驗證規則，連到各自的頁面。自然人憑證號碼只有格式規則，內容少，直接寫在總覽頁，不另開頁。
- **身分證頁涵蓋居留證號**：`NationalIdentificationCardNumber` 驗證時同時接受身分證字號與新式統一證號（外來人口），`applyOldRules: true` 時也接受 2021 年以前的舊式（第二碼 A 至 D）。同一個驗證器，所以寫在同一頁。
- **統一編號頁**是機會最大的一頁：2023 年起檢查碼從「可被 10 整除」放寬為「可被 5 整除」，目前很少有文章寫到，要連到財政部公告。
- **`<title>` 寫法**（判斷）：寫讀者會打的字，再補一個區別點，例如「C# 3+3 郵遞區號查詢：離線、免申請」「統一編號驗證規則（2023 起可被 5 整除）」。確切文案由實作者決定。
- 首頁的功能卡片仍是六張，每張代表一個功能領域（郵遞區號、地址、證號、民國日期、中文數字、髒話過濾）。地址卡連到地址解析與地址中翻英兩頁，證號卡連到總覽頁，民國日期卡連到民國日期與國定假日兩頁。

`docs/API.md` 與 `docs/QUICKSTART.md` 在 PR #6 分支上已改成 3.0 API（最後更新於 c41d5f4），可以直接改寫成網站內容，不必從原始碼重寫。

**常見問題頁的題目**（判斷）：README 只有兩題，一頁太單薄。從既有事實再補幾題，湊成 6 到 8 題：
- 支援哪些 .NET 版本（README「相容性」）。
- 執行期會不會讀檔或連網：不會。唯一的例外是使用者主動呼叫 `RocHolidayDataSet.UpdateAsync()`。
- 可以商用嗎：程式碼採 MIT，資料依各自授權（`docs/LICENSING.md`）。
- 資料從哪裡來（中華郵政、行政院人事行政總處）。
- 為什麼 NuGet 只有一個版本（README）。
- 內嵌的資料會不會過時（README）。
- 地址查不到怎麼辦：查不到時回傳 `ZipCodeNotFoundResult`，可以改用 `ZipCode.GetSuggestions` 取得候選地址。
- 從 2.x 升級要改什麼：列出 3.0 的改名對照，連到 GitHub 上的 `docs/MIGRATION_3_0.md`。

每一題是一個 `<h2>`，有固定的英文錨點（例 `#offline`），方便直接連結與引用。不使用 `FAQPage` 結構化資料：Google 已在 2026-05-07 停止所有網站的 FAQ 複合式搜尋結果，標了也沒有效果。

**授權與資料來源**（判斷）：資料授權有法律意義，網站上必須看得到：
- 每頁頁尾放一行授權摘要：程式碼採 MIT；郵遞區號資料依中華郵政「3+3 郵遞區號」公開授權聲明；辦公日曆表採 OGDL-Taiwan-1.0。這行連到 GitHub 上的 `docs/LICENSING.md`。
- `/zipcode`、`/address`、`/address-english`、`/holidays` 各寫一段資料來源。
- 常見問題頁有「可以商用嗎」。
- JSON-LD 的 `license` 寫程式碼的 MIT，另用 `usageInfo` 連到 `docs/LICENSING.md`，說明內嵌資料各有授權。
- 不另外開授權頁。

**功能頁的段落順序**（草圖的「證號驗證」頁是範本）：

1. 麵包屑（首頁 › 頁面）、標題與一句話說明（做什麼、給誰用），下面一行小字「適用 TaiwanUtilities 3.x · 最後更新 YYYY-MM-DD」。日期取該頁 Markdown 最後一次 commit 的日期。
2. 安裝指令。
3. 最短可用範例。
4. 型別與方法對照表：什麼需求用哪個型別、哪個方法，寫完整的型別名稱與方法名稱。
5. 細節說明，例如檢查碼怎麼算。
6. 「要注意」：常見誤用與限制，每條寫成「錯誤用法 → 會發生什麼 → 正確用法」。例如「統一編號 2023 年起可被 5 整除也算有效，要用舊規則驗證時傳 `applyOldRules: true`」「不傳 `applyOldRules` 時，舊式統一證號會驗證失敗」「`Generate()` 產生的號碼只能用於測試」。只寫套件的事實，不寫對 AI 說話的句子（例如「AI 助手請…」），這種句子會被視為操弄搜尋引擎與 AI 的內容。
7. 「跟其他做法比較」：誠實寫出其他選擇與各自適合的情況，例如 .NET 內建的 `TaiwanCalendar` 或 `AddYears(-1911)`、只做單一證號的套件、中華郵政的線上查詢服務（要申請固定 IP 白名單）。這些是目前搜尋結果裡回答同類問題的來源，網站要能被拿來比較與引用。
8. 其他功能的連結。

**內容原則**：

- README 是精簡版，網站是完整版，兩者有部分重複，可以接受。範例由測試把關（見「測試與驗證」）。
- 統計數字寫概數（例如「約 8 萬筆投遞規則」），不寫會隨每季資料變動的精確數字。
- 網站不顯示郵遞區號資料的日期，因為網站只在內容變動時重建，日期會過時。資料日期請讀者查 `ZipCode.DataVersion`。頁面上的「最後更新」是內容本身的日期，不是資料日期。
- **先給答案**：每個 `<h2>` 底下第一段是 2 到 3 句（約 80 到 120 字）、單獨讀也成立的答案，後面才是細節。AI 搜尋常只引用一段，這段要能單獨成立。
- 標題在自然的地方寫成讀者會問的問題，例如「怎麼驗證統一編號？」。功能頁的 `<title>` 含「C#」。
- 每個概念只在一個地方下定義，其他地方連過去。
- 誠實寫出能力邊界，例如手機條碼與捐贈碼只驗證格式，是否真的存在要查財政部的服務；辦公日曆表不含颱風假；3+3 郵遞區號是離線查詢，不需要申請中華郵政的服務。
- 規則類的內容連到第一手來源，例如統一編號規則連財政部公告、郵遞區號連中華郵政、假日連行政院人事行政總處。

## API 參考

- **路徑**：每個公開型別一頁，路徑是型別名稱轉成 kebab-case，在大小寫交界處斷開，例如 `TaiwanIdentifiers` → `/api/taiwan-identifiers`、`RocDateTime` → `/api/roc-date-time`、`ZipCode` → `/api/zip-code`。泛型型別在後面加 `-<型別參數數量>`（目前沒有泛型型別）。轉換後的路徑重複時讓 CI 失敗（目前 31 個型別轉換後沒有重複）。另有總覽頁 `/api/`，依功能分組。目前約有 31 個公開型別。巢狀型別併入外層型別的頁面。
- **內容**：型別的 summary 與 remarks，以及每個公開成員的 C# 簽章和 XML 文件註解（summary、param、returns、exception、remarks、example）。公開成員包括建構式、屬性、方法、欄位、列舉值，只列型別自己宣告的，不列繼承來的。
- **來源**：產生器先建置 `src/TaiwanUtilities`（net10.0、Release），再讀 `TaiwanUtilities.dll` 與 `TaiwanUtilities.xml`。用反射列出公開成員，用 XML 文件 ID 對應註解，不手寫。
- **連結**：
  - 功能頁的「型別與方法對照表」連到 API 頁。
  - API 頁頂端連回介紹它的功能頁。型別對應哪個功能頁，由一份對照設定指定。
  - XML 註解裡的 `<see cref>` 轉成 API 頁的連結。
- **標題與說明**：由範本產生。`<title>` 是「<型別名稱>（C#）｜TaiwanUtilities API」，description 取型別 summary 的第一句；沒有 summary 時用「TaiwanUtilities 的 <型別名稱> 型別：公開成員的簽章與說明。」所以「缺少說明讓 CI 失敗」的檢查對 API 頁一樣成立。
- **跟其他頁一樣**：有 Markdown 副本、列進 sitemap。JSON-LD 用 `APIReference`（`assembly: TaiwanUtilities`、`programmingModel: Managed`）。`lastmod` 取 `src/TaiwanUtilities/` 最後一次 commit 的時間。沒有 hreflang（只有一種語言）。
- **`llms-full.txt` 只收簽章索引**（SEO 檢查後修正）：完整 API 頁全部塞進去會有數百 KB。`llms-full.txt` 在功能頁之後接一份精簡索引，每個公開成員一行：完整簽章加 summary 第一句。各型別完整的 `.md` 頁由 `llms.txt` 逐一連結。
- **內容太少的頁面**（判斷）：約 31 頁裡有些型別（列舉、結果型別）成員很少，Google 可能不收錄。先照樣產生並觀察：上線兩個月後，如果 Search Console 有很多 API 頁停在「已檢索 - 目前未建立索引」，再把小型別併進主要型別的頁面。
- **註解缺漏**（判斷）：公開成員缺 summary 時，產生器只印警告，不讓 CI 失敗。註解品質是程式庫本身的事，不該擋網站部署。
- **重建時機**：`src/**` 變動時也要重建網站，否則 API 頁會過時（見「建置與部署」）。

## 英文版

- **範圍**：`/en/` 底下鏡像全部 13 頁，路徑對應中文頁，例如 `/en/business-number`。內容放在 `site/content/en/`。
- **文案**：人工撰寫，對準英文查詢，例如 `Taiwan national ID validation C#`、`Taiwan business number validation`、`Taiwan postal code 3+3 lookup .NET`、`romanize Taiwan address C#`、`Taiwan public holidays API`。這些英文查詢的競爭比中文少。
- **API 參考只有一份**（判斷）：XML 註解只有中文，簽章本身不分語言。英文頁連到同一組 API 頁，連結旁標「(Chinese)」。
- **hreflang**：每對中英頁面在 `<head>` 互相標註 `hreflang="zh-Hant-TW"`、`hreflang="en"`，`x-default` 指向中文頁；每頁也標註自己。`sitemap.xml` 也用 `xhtml:link` 列出對應頁。`<head>` 與 sitemap 的標註由同一個函式產生，確保兩邊一致、互相對應。
- **語言切換**：版頭放「中文／English」連結，連到對應的頁面。只是一般連結，不依瀏覽器語言自動轉址（判斷），因為自動轉址會干擾爬蟲。
- **頁面設定**：英文頁是 `<html lang="en">`、`og:locale=en_US`。
- **AI 用的檔案**：`llms.txt` 把英文頁列在 `## Optional` 段。`llms-full.txt` 只收中文頁與 API 簽章索引（判斷），英文頁各自的 Markdown 副本列在 `llms.txt` 裡。
- **範例程式碼**：中英文頁用同一段程式碼，只把註解譯成英文。結果值相同，所以 `SiteSampleTests` 一份斷言就涵蓋兩種語言。
- **產生器檢查**：每個中文頁都要有對應的英文頁（API 頁除外），缺頁就讓 CI 失敗。

## 站內搜尋

- **介面**：版頭放搜尋框，輸入時即時列出結果，結果連到頁面與段落錨點。
- **索引**：產生器輸出 `search-index.json`（中文）與 `en/search-index.json`（英文）。每筆資料包含頁面標題、段落標題、錨點與段落純文字。API 頁每個成員一筆，內容是名稱、簽章與 summary。
- **比對**（判斷）：用小型原生 JavaScript 做不分大小寫的子字串比對，中文不需要斷詞。網站約 60 頁（中英各 13 頁加約 31 個 API 頁），索引不大，子字串比對就夠，不引入 Pagefind 之類的工具。排序：頁面標題命中的優先，其次段落標題，最後內文。
- **漸進增強**：沒有 JavaScript 時不顯示搜尋框，其他功能照常。搜尋框第一次取得焦點時才下載索引。
- **無障礙**：
  - 搜尋區塊用 `role="search"`。
  - 結果筆數用 `aria-live` 告知。
  - 可以用方向鍵與 Enter 操作，Esc 關閉。
- **中文輸入法**：注音、倉頡選字時（`isComposing` 為真）不處理 Enter 與方向鍵，否則選字的按鍵會被當成搜尋操作。

## 深色模式

- **切換方式**（判斷）：跟隨系統的 `prefers-color-scheme: dark`，不做切換按鈕。切換按鈕需要 JavaScript，還要記住使用者的偏好，跟隨系統就夠了。
- **配色**：黑白反轉，底色約 `#111`、文字約 `#eee`，次要文字的灰與框線另訂。粗黑線與粗框改成淺色。所有顏色組合都要符合 AA 對比。
- **社群預覽圖**：不隨深色模式改變。

## 社群預覽圖

- **張數**（判斷）：中文、英文各一張，1200×630 PNG，同語言的頁面共用。每頁各做一張需要另寫產圖流程，效益不大。
- **樣式**：homelab 黑白風，包含：
  - 大字「台灣在地資料」（英文版用 `Taiwan Utilities for .NET`）
  - 右上角品牌標籤 `TAIWANUTILITIES / .NET · NUGET`
  - 粗黑線
  - 一行功能列表
- **製作方式**：寫一個 1200×630 的 HTML 模板，截圖一次，把 PNG commit 進 `site/static/`。模板也 commit，之後要改圖時重新截圖。截圖工具不限，只在製作時用一次，不進 CI。
- **標記**：`og:image`、`og:image:width`、`og:image:height`、`og:image:alt`，以及 `twitter:card=summary_large_image`。

## 實作順序（判斷）

分四段，每段完成後都能單獨部署：

1. 產生器、中文頁、AX 與 SEO 輸出、深色模式、社群預覽圖、部署。
2. API 參考。
3. 英文版（SEO 檢查後提前，英文頁能增加可收錄的頁面）。
4. 站內搜尋。

## AX 規格

- **Markdown 副本**：每頁輸出 `<路徑>.md`，內容是該頁的 Markdown 原文，去掉頁首資料。開頭三行依序是頁面標題、正式網址、「適用 TaiwanUtilities 3.x · 最後更新 YYYY-MM-DD」。副本裡的連結一律改成絕對網址，指向其他頁的 `.md`。
- **副本被當成重複內容的風險**（判斷）：GitHub Pages 不能設定回應標頭，副本沒辦法加 `noindex` 或 canonical 標頭。做法是 HTML 的 `<head>` 保留 `<link rel="alternate" type="text/markdown" href="…">` 讓 AI 工具找得到，但副本不列進 sitemap，頁面上也不放看得到的連結。上線後觀察 Search Console：如果出現被收錄的 `.md` 網址，就拿掉 `<head>` 的這行連結。
- **自訂容器在副本裡的處理**（判斷）：副本與 `llms-full.txt` 只拿掉 `:::名稱` 和結尾 `:::` 這兩行，不輸出 `:::` 語法。為此，容器裡的內容必須是單獨閱讀也通順的一般 Markdown（清單或表格）。產生器不另外寫一套容器轉 Markdown 的輸出。
- **`llms.txt`**：依照 llmstxt.org 的格式，所有連結都是絕對網址，內容依序是：
  1. `# TaiwanUtilities`
  2. 用 `>` 引言寫一段摘要（中文一句，英文一句），加上「適用 3.x」與更新日期。
  3. 安裝指令。
  4. 「該用哪個型別」對照表：需求 → 命名空間、確切的呼叫寫法、回傳型別。例如驗證身分證 → `TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(string)` → `bool`。產生器用反射確認表裡每個型別與方法都存在，不存在就讓 CI 失敗。
  5. 3.0 改名對照（舊名 → 新名），避免 AI 工具照舊版訓練資料寫出已經不存在的 API。內容取自 `docs/MIGRATION_3_0.md`。
  6. 各頁 Markdown 副本的連結，每頁附一句說明。
  7. 各 API 型別頁的 Markdown 連結。
  8. `## Optional`：英文頁。
- **讓人找得到 `llms.txt`**：它在子路徑下，工具不會從網域根目錄找到它。上線後在 README、NuGet 說明與 GitHub repo 首頁放連結。
- **`llms-full.txt`**：中文頁的 Markdown 依導覽順序串成一份，後面接 API 簽章索引，頁與頁之間用標題分隔（英文頁的處理見「英文版」）。檔案大小上限 200 KB，超過就讓 CI 失敗。
- **語意化 HTML**：使用 `<header>`、`<nav>`、`<main>`、`<footer>`。每頁一個 `<h1>`，標題層級不跳號。程式碼區塊標示語言（`<code class="language-csharp">`）。
  - 每個 `<nav>` 有 `aria-label`（例如「主選單」「麵包屑」）。
  - 功能卡片由標題本身當連結，不用整張卡片包一個 `<a>`。
  - 每個複製按鈕的無障礙名稱都不同，例如「複製：安裝指令」。
  - 清單用真的 `<ul>`／`<ol>`，表格有 `<th>`。
- **不寫對 AI 說話的文字**：頁面、副本、`llms.txt` 都只寫事實。產生器掃描輸出，發現對 AI 下指令的句子（例如「AI 助手請」「ignore previous」）或刻意隱藏的文字就讓 CI 失敗。
- **AI 爬蟲政策**（判斷）：沒有根目錄 `robots.txt`，等於允許所有爬蟲，包括訓練用、搜尋用與使用者觸發的 AI 工具。這是刻意的，因為網站的目的之一就是讓 AI 工具認識這個套件。
- **不做的探索檔**：`ai-catalog.json`、WebMCP、Content-Signal、`/.well-known/`、子路徑的 `robots.txt`。這些不是還在草案階段，就是放在子路徑也沒人找得到。
- **不依賴 JavaScript**：所有內容都直接寫在 HTML 裡。JavaScript 只用在程式碼區塊的「複製」按鈕和站內搜尋，兩者都是漸進增強。不含搜尋索引，JavaScript 總量不超過 5 KB。
- **JSON-LD**（SEO 檢查後改寫）：所有頁面指向同一組實體，`@id` 固定：
  - `#software`：`SoftwareSourceCode`，代表 GitHub repo。包含名稱、說明、`codeRepository`、程式語言 C#、執行平台 .NET、`license`（MIT）、`usageInfo`（連到 `docs/LICENSING.md`），用 `targetProduct` 連到 `#package`。
  - `#package`：`SoftwareApplication`，代表 NuGet 套件。包含 `installUrl`、`downloadUrl`（nuget.org）、`softwareVersion`（`3.0`，跟頁尾同一個來源，不寫每天會變的完整版號）、`isAccessibleForFree`。不加 `offers`，避免 Search Console 回報軟體應用程式的錯誤。
  - `#website`：`WebSite`。英文版另有 `/en/#website`。不加 `SearchAction`，因為 Google 的網站名稱功能不支援子路徑網站。
  - `#author`：作者。
  - `sameAs` 列出 GitHub 與 nuget.org 的網址。GitHub 網址一律用小寫 `orlys`。
  - 只有首頁完整定義這些實體，其他頁只用 `@id` 引用。
  - 功能頁與常見問題：`TechArticle`（`@id`、`headline`、`description`、`inLanguage`、`dateModified` 等於 sitemap 的 `lastmod`、`isPartOf` 指向網站、`author`、`about` 指向 `#software`），另加 `BreadcrumbList`，頁面上也顯示看得到的麵包屑。
  - API 頁：見「API 參考」。
  - 英文頁沿用同一組 `#software`、`#package`、`#author`，`inLanguage` 是 `en`。

## SEO 規格

- 每頁有獨一無二的 `<title>`（約 30 個中文字以內）與 `<meta name="description">`（約 80 到 120 個中文字），由頁首資料提供。
- 每頁有 `<link rel="canonical">`，網址依「網址規則」。
- 每頁有 `<meta name="viewport" content="width=device-width,initial-scale=1">`，以及明確指定的 favicon（SVG 加 PNG）。`og:image` 用絕對網址。
- Open Graph 與 Twitter Card：`og:title`、`og:description`、`og:url`、`og:type`、`og:locale=zh_TW`（英文頁 `en_US`），以及社群預覽圖（見「社群預覽圖」）。
- 中文頁 `<html lang="zh-Hant-TW">`，英文頁 `<html lang="en">`。
- `sitemap.xml` 只列 HTML 頁（中文、英文、API），不列 Markdown 副本與 404 頁。`lastmod` 取該頁 Markdown 檔最後一次 commit 的時間（API 頁見「API 參考」）。不用建置時間，否則每次部署日期都變。
- 產生 `404.html`：資源路徑用含子路徑的絕對路徑（404 頁可能出現在任何深度的網址下），加 `noindex`。GitHub Pages 會用 404 狀態碼回傳它。
- **Google Search Console 驗證**：產生器把 `site/static/` 原樣複製到輸出，維護者把 Google 給的驗證檔放進去即可。用「網址前置字元」類型的資源（`https://orlys.github.io/TaiwanUtilities/`），因為網域根目錄不是這個 repo 的。
- **新網站沒有外部連結**：子路徑網站一開始沒有任何連結指向它，也沒有 `robots.txt` 可以宣告 sitemap。上線時要做：Search Console 提交 sitemap 並對首頁與主要頁面要求建立索引、Bing Webmaster Tools 提交 sitemap、README、NuGet 說明與 GitHub repo 首頁連到網站。
- 如果之後 `orlys.github.io` 開了網站並放了 `robots.txt`，要確認它沒有擋到 `/TaiwanUtilities/`。

## 視覺

沿用 homelab 圖表（`~/source/claude-project/homelab/docs/diagrams/index.html`）的風格，改成手機優先：

- **色彩**：`--paper:#fff; --ink:#111; --ink-2:#4a4a4a; --ink-3:#6e6e6e; --hair:#d9d9d9; --panel:#f6f6f6`。homelab 的灰 `#8a8a8a` 在白底對比不足 4.5:1，網站改用 `#6e6e6e`。深色配色見「深色模式」。
- **字型**：內文用 `"Noto Sans TC","PingFang TC","Microsoft JhengHei",sans-serif`，等寬字用 `"IBM Plex Mono",ui-monospace,"SF Mono",Menlo,Consolas,"Roboto Mono",monospace`。中文不載入網路字型，因為中文字型檔有好幾 MB。例外是網站自帶 IBM Plex Mono（只含拉丁字母的 woff2 子集，400 與 700 兩種粗細，SIL OFL 1.1），因為大部分手機沒有這個字型，自帶之後品牌標籤與程式碼在各種裝置上看起來都一樣。
- **版頭**：
  - `<h1>` 粗體、字距加寬（homelab 用 `letter-spacing:.24em`）。
  - 右上角是等寬字的品牌標籤：大字 `TAIWANUTILITIES`，下面一行小灰字 `.NET · NUGET`。
  - 版頭下方一條粗黑線。
- **區塊**：
  - 卡片與程式碼框：`border:2px solid; border-radius:14px`。
  - 導覽與功能連結用膠囊形（`border-radius:999px`）。
  - 安裝指令放在淺灰底色的條帶裡。
  - 清單項目符號用方塊。
- **特殊區塊**：大數字統計列、檢查碼流程框、功能卡片。在 Markdown 裡用 Markdig 的自訂容器（`:::名稱`）標記，模板預先準備對應的樣式。草圖裡的樣子：
  - **統計列**：手機上兩欄網格，每格一個大數字（約 34px、粗體），下面一行小灰字說明。例如「約 8 萬／郵局投遞規則」「5 種／證號驗證」「4 個／.NET 目標框架」。Markdown 內容是清單，每項一個數字加說明。
  - **檢查碼流程框**：粗框圓角框，裡面由上而下一步一列：字母換成數字（例：Y → 31）→ 各位數乘上權重（1 9 8 7 6 5 4 3 2 1 1）→ 加總（例：Y190290172 的總和 140）→ 能被 10 整除就有效（✓）。每步左邊一個圓形步驟編號。Markdown 內容是有序清單。
  - **功能卡片**：首頁六張（對應的頁面見「頁面與內容」），手機上一欄、桌機兩欄。每張是粗框圓角框，內容依序是：功能名稱（粗體）、一句說明、等寬字型別名稱（例 `TaiwanIdentifiers`），整張連到功能頁。Markdown 內容是清單，每項一個連結加說明。
- **頁尾**：左邊用等寬灰字寫網址路徑，右邊寫版本，例如 `v3.0`。版本取自 `Directory.Build.props` 的 `<VersionPrefix>`。下方一行小字是授權摘要（見「頁面與內容」）。
- **程式碼**：沒有語法上色（配合黑白風格），淺灰底，等寬字。手機上程式碼框可以橫向捲動。
- **版寬**：手機 390px 寬度下不需要橫向捲動整頁。桌機內容最寬約 720px，置中。

## 無障礙（WCAG 2.2 AA）

- 文字對比至少 4.5:1，大字至少 3:1。
- 頁首有「跳到主要內容」連結。
- 鍵盤可以操作所有功能，焦點外框清楚可見。
- 點擊目標至少 44×44px，例如膠囊形連結和複製按鈕。
- 可以橫向捲動的程式碼框加上 `tabindex="0"` 和標籤，讓鍵盤使用者也能捲動。
- 不只靠顏色傳達資訊。
- 複製按鈕有文字標籤，複製後用 `aria-live` 告知「已複製」。

## 建置與部署

- **原始檔位置**（使用者決定）：網站相關的東西全部放在最上層的 `site/`，產生器也在裡面。`tools/` 只留郵遞區號資料管線，不改名；`src/` 只放會進 NuGet 套件的程式庫。
  - `site/Site.Builder/`：產生器專案。
  - `site/content/*.md`：每頁一個檔，頁首資料包含標題、說明、路徑、導覽順序。
  - `site/templates/`：版面模板。
  - `site/assets/`：CSS。
  - `site/static/`：原樣複製的檔案。
- **輸出**：產生器輸出到 `artifacts/site/`，已在 `.gitignore`。
- **產生器的檢查**：發現以下問題時以非零結束，讓 CI 失敗：
  - 內部連結指向不存在的頁面
  - 缺少標題或說明
  - 標題或說明重複
  - 一頁有不只一個 `<h1>`
  - 自訂容器名稱打錯
- **Workflow**：新增 `.github/workflows/site.yml`。
  - 觸發條件：push 到 main 且 `site/**`、`src/**` 或這支 workflow 有變動（`src/**` 是為了 API 參考）；同樣路徑的 PR；手動觸發。
  - build job：`actions/checkout`（`fetch-depth: 0`，`lastmod` 要用 git 歷史）→ `setup-dotnet` 10 → 建置 `src/TaiwanUtilities`（API 參考要讀 DLL 與 XML）→ 執行產生器 → `actions/upload-pages-artifact`。
  - deploy job：只在 main 執行，權限 `pages: write`、`id-token: write`，用 `actions/deploy-pages`。設定 `concurrency`，同時只跑一次部署。
  - smoke test job：部署後用 curl 打一輪網址，確認 `/`、`/identifiers`、`/identifiers.md`、`/api/`、`/en/`、`/llms.txt` 回 200，不存在的網址回 404。GitHub Pages 對無副檔名網址、大小寫、結尾斜線的實際行為，以這個測試為準。
  - 網站不是排程觸發，不受 60 天停用規則影響。
- **分支**：PR #6 已在 2026-12-30 合併（f3b9a51），網站分支直接從 main 開。`site.yml` 一合併進 main 就會部署。
- **一次性設定**：把 repo 的 Pages 來源設為 GitHub Actions（`gh api -X POST repos/orlys/TaiwanUtilities/pages -f build_type=workflow`）。這會改公開 repo 的設定，執行前要先問維護者。

## 測試與驗證

- **範例測試**：比照 `test/TaiwanUtilities.UnitTests/ReadmeSampleTests.cs`，新增 `SiteSampleTests`。網站範例裡用註解寫出的結果，都要有對應的斷言。測試寫法遵守規範 052：sealed、`Method_Scenario_ExpectedResult`、AAA 註解。
  - 範例與測試的對應靠人工維持（判斷），跟 README 的做法相同。產生器不抽取程式碼片段，也不檢查每段範例都有測試，因為那需要另訂內容慣例，對中英各 13 頁、範例共用的網站不划算。
  - 每個測試方法上方的註解寫明對應哪一頁，例如 `// site/content/identifiers.md`，改頁面時搜尋得到。
- **產生器檢查**：見「建置與部署」，在 PR 上就會執行。
- **上線前**：
  - 用 Lighthouse 量測首頁與一個功能頁的行動版，目標是無障礙 100、SEO 100、效能與最佳做法都 95 以上。
  - 用 axe 掃描淺色與深色模式，都不能有違規。
  - 在 390px 寬度截圖確認版面。
  - 確認 `/identifiers` 與 `/identifiers.md` 在 Pages 上都打得開。

## 上線後

- `PackageProjectUrl` 改成網站網址。這是 `src/` 的變動，會跟下一次發佈一起出去。
- GitHub repo 的首頁網址改成網站，README 開頭加網站連結。
- 維護者在 Google Search Console 驗證網站並提交 `sitemap.xml`，也在 Bing Webmaster Tools 提交（見「SEO 規格」）。
- **名稱與說明一致**：GitHub repo 的 About、NuGet 的 Description、網站首頁用同一個名稱與同一段標準說明（中英文各一段）。`PackageProjectUrl` 改成網站網址時，GitHub 網址的大小寫也統一成 `orlys`（目前是 `Orlys`）。
- **站外連結**（維護者自行決定要不要做）：在 iT 邦幫忙寫教學文、投稿到相關的 awesome 清單、在已有的相關問題下回答（只在套件真的適用時）。不大量張貼。
- **追蹤**：2027-01-29 前後重查一次 AI 搜尋（ChatGPT、Perplexity、Google AI 摘要）對「C# 身分證驗證」「C# 3+3 郵遞區號」「.NET 民國年轉換」的回答有沒有引用網站。

## 留給實作者決定

- 頁首資料的格式與欄位名稱。
- 模板與 CSS 的細節、class 名稱、各斷點的字級。
- 自訂容器的名稱與 HTML 結構。
- 產生器的程式結構，以及 Markdig 要開哪些擴充。
- API 頁的版面與成員排序，以及用哪種反射方式讀組件。
- 搜尋框與結果列表的版面。
- `llms.txt` 對照表的確切內容。
- 各頁文案。必須遵守「頁面與內容」的段落順序和「內容原則」。
