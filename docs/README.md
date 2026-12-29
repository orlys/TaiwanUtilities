# TaiwanUtilities 文件

套件的介紹與各模組的範例在[根目錄的 README](../README.md)。這裡是其餘文件的索引。

## 使用套件

- [快速入門](QUICKSTART.md)：每個模組最常用的幾個呼叫
- [地址與郵遞區號 API](API.md)：`ZipCode`、`PostalAddress` 與相關型別的成員
- [測試用地址產生器](POSTAL_ADDRESS_GENERATOR_API.md)：`PostalAddressGenerator`
- [從 2.x 升級到 3.0](MIGRATION_3_0.md)：改名、移除與行為改變
- [授權細節](LICENSING.md)：程式碼採 MIT；郵遞區號資料依中華郵政的公開授權聲明，辦公日曆表資料採 OGDL-Taiwan-1.0

## 行為與限制

- [髒話偵測的誤判檢討](PROFANITY_FALSE_POSITIVE_REVIEW.md)：規則怎麼決定、量測數字、已知會漏抓與誤判的情況
- [地址解析的缺口](ADDRESS_PARSING_GAPS.md)：以中華郵政全量資料比對出來、目前解析不了的地址寫法

## 開發

- [郵遞區號資料的建置工具](../tools/postal/README.md)：下載中華郵政資料、產生內嵌的程式碼
- [GitHub Actions 工作流程](../.github/workflows/README.md)：建置、發佈、假日與郵遞區號資料的自動更新

執行測試：

```bash
dotnet test test/TaiwanUtilities.UnitTests/
```

## 規劃紀錄

下面是各次改動當時的計畫書，留作設計背景。內容停在寫下的那一刻，與現在的程式碼不一定相符，查用法請看上面的文件。

- [Public API 重構](PUBLIC_API_REFACTOR_PLAN.md)（3.0）
- [效能改善與測試重新評估](PERFORMANCE_AND_TEST_PLAN.md)（3.0）
- [英文地址轉換](ENGLISH_ADDRESS_PLAN.md)
- [郵遞區號查詢 v2](POSTAL_V2_PLAN.md)
- [髒話偵測 v2](PROFANITY_V2_PLAN.md)
- [髒話偵測：歧義單字的微型模型](PROFANITY_MODEL_PLAN.md)（已擱置）
