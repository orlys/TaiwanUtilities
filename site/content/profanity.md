---
title: C# 中文髒話過濾：偵測與遮蔽不雅字詞
description: 用 C# 偵測並遮蔽中文髒話與性相關的粗話，認得國語與閩南語用字，也抓得到簡體、同音字與中間穿插符號的寫法。判斷時看字在句子裡怎麼用，「操場」「幹部」這類一般用字不會被遮；全靠規則，會漏抓也會誤判。
path: /profanity
order: 60
nav: 髒話過濾
---
# 中文髒話過濾

`ChineseProfanity.Contains` 判斷文字裡有沒有髒話，`ChineseProfanity.Replace` 把髒話換成同樣長度的「○」，其餘文字原樣保留。
