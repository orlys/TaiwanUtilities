# 第三方資料與授權聲明

## 郵遞區號資料

本專案使用中華郵政股份有限公司提供的 3+3 郵遞區號資料。

- **資料來源：** 中華郵政股份有限公司官網下載頁的「3+3郵遞區號應用系統」安裝檔（https://www.post.gov.tw/post/internet/Download/all_list.jsp?ID=2201）
- **使用的表：** `rall1.dbf`、`village1.DBF`、`village.DBF`、`uroad.dbf`
- **授權依據：** 中華郵政股份有限公司「3+3 郵遞區號」公開授權聲明

該聲明授權使用者無償、非專屬、不限地域、時間與次數地重製檔案，並在各種介面公開呈現 3+3 郵遞區號；
不得違反中華郵政的相關軟體使用條款與各國法律，也不得侵害中華郵政或第三人的合法權益。
條件以聲明全文為準，請自行閱讀。

聲明本身沒有署名要求。本專案標示資料來源為中華郵政股份有限公司，也請使用者比照標示；這是本專案的請求，不是聲明的授權條件。
中華郵政已停止在其全球資訊網及政府資料開放平臺提供 3+3 郵遞區號資料，詳見 [docs/LICENSING.md](docs/LICENSING.md)。

## 國定假日資料

本專案使用行政院人事行政總處提供的中華民國政府行政機關辦公日曆表。

- **資料來源：** 行政院人事行政總處
- **授權條款：** 政府資料開放授權條款第 1 版 (OGDL-Taiwan-1.0)
- **資料網址：** https://data.gov.tw/dataset/14718

## 開發參考

本專案在開發過程中參考了以下開源專案：

### taiwan-id-validator (JavaScript)
- **作者：** enylin
- **專案網址：** https://github.com/enylin/taiwan-id-validator
- **授權：** MIT License
- **參考用途：** 身分證字號驗證邏輯

### zipcodetw (Python)
- **作者：** Mosky Liu (moskytw)
- **專案網址：** https://github.com/moskytw/zipcodetw
- **授權：** MIT License
- **參考用途：** 郵遞區號查詢架構參考

## 專案代碼

除上述第三方資料外，本專案程式代碼採用 MIT License 授權。
詳見根目錄 LICENSE 檔案。
