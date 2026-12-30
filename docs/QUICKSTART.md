# 快速入門

```bash
dotnet add package TaiwanUtilities
```

支援現行仍受支援的 .NET LTS 版本（每月自動檢查），另支援 .NET Standard 2.0 與 .NET Framework 4.7.2。
所有型別都在 `TaiwanUtilities` 命名空間，裝好就能直接呼叫，不需要初始化。

```csharp
using TaiwanUtilities;
```

## 查郵遞區號

```csharp
// 查到是 ZipCodeFoundResult，查不到是 ZipCodeNotFoundResult，不會丟例外
ZipCodeResult result = ZipCode.Find("臺北市信義區市府路1號");
if (result is ZipCodeFoundResult found)
{
    Console.WriteLine(found.ZipCode);   // 110204
    Console.WriteLine(found.ZipCode3);  // 110
}

// 只有縣市、行政區而沒有路名時查不到；門牌不是必填，但一條路有好幾個郵遞區號時要有門牌才分得出來
ZipCodeResult partial = ZipCode.Find("臺北市信義區");
Console.WriteLine(partial is ZipCodeNotFoundResult);  // True
```

地址只打到一半、要列出候選時用 `GetSuggestions`：

```csharp
IReadOnlyList<PostalAddressSuggestion> suggestions = ZipCode.GetSuggestions("台北市信義區市府", maxResults: 5);
Console.WriteLine(suggestions[0].AddressText);  // 臺北市信義區市府路
Console.WriteLine(suggestions[0].ZipCode);      // 110204
```

## 驗證地址

```csharp
PostalValidationResult ok = ZipCode.ValidateAddress("臺北市信義區市府路1號");
Console.WriteLine(ok.IsValid);  // True
Console.WriteLine(ok.ZipCode);  // 110204

PostalValidationResult bad = ZipCode.ValidateAddress("臺北市信義區不存在路1號");
Console.WriteLine(bad.IsValid);        // False
Console.WriteLine(bad.FailureReason);  // RoadNotFound
```

## 拆解地址

```csharp
PostalAddress addr = PostalAddress.Parse("臺北市信義區市府路1之2號3樓");
Console.WriteLine(addr.City);             // 臺北市
Console.WriteLine(addr.District);         // 信義區
Console.WriteLine(addr.Road);             // 市府路
Console.WriteLine(addr.Number);           // 1
Console.WriteLine(addr.Floor);            // 3樓
Console.WriteLine(addr.GetFullNumber());  // 1之2號
Console.WriteLine(addr.GetBaseAddress()); // 臺北市信義區市府路
```

解析時會順便正規化：「台」改成「臺」、全形數字轉半形、去掉標點，結果在 `NormalizedAddress`。

```csharp
PostalAddress messy = PostalAddress.Parse("台北市，信義區，市府路１號");
Console.WriteLine(messy.NormalizedAddress);  // 臺北市信義區市府路1號
```

`Parse` 遇到不是地址的字串會丟出 `FormatException`。輸入來自使用者時用 `TryParse`：

```csharp
if (PostalAddress.TryParse(input, out PostalAddress? parsed))
{
    // 字串裡至少有一個地址單位（縣市、路、號、樓…）才會進來
}
```

## 轉成英文地址

```csharp
string? english = PostalAddress.Parse("臺北市中正區忠孝東路一段1號5樓").ToEnglish();
Console.WriteLine(english);
// 5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City
```

格式照中華郵政，路名用官方英譯。缺少縣市或行政區，或路名與村里都查不到官方英譯時，`ToEnglish()` 回傳 `null`；沒有路名的村里地址會輸出官方村里英譯。

## 中文數字與金額

```csharp
// 中文 → decimal
ChineseNumeric parsed = ChineseNumeric.Parse("貳千參佰陸拾玖");
decimal value = parsed;  // 2369

// decimal → 中文
ChineseNumeric number = 2369m;
Console.WriteLine(number.ToString("TW"));  // 貳仟參佰陸拾玖
Console.WriteLine(number.ToString("tw"));  // 二千三百六十九
Console.WriteLine(number.ToString("FW"));  // ２３６９

// 金額
ChineseCurrency price = (ChineseCurrency)123.45m;
Console.WriteLine(price.ToString("twd"));  // 壹佰貳拾參元肆角伍分
Console.WriteLine(price.ToString("TWD"));  // 壹佰貳拾參元整（支票寫法：角、分不計）
```

## 民國日期與假日

```csharp
RocDateTime roc = new DateTime(2025, 10, 24);  // 可以直接從 DateTime 指派

Console.WriteLine(roc.ToString("d"));     // 114/10/24
Console.WriteLine(roc.ToString("D"));     // 114年10月24日
Console.WriteLine(roc.ToString("日期"));  // 一百一十四年十月二十四日

RocHoliday holiday = roc.Holiday;
Console.WriteLine(holiday.IsHoliday);    // True
Console.WriteLine(holiday.Description);  // 補假
```

假日資料編在套件裡。要在執行期抓最新的公告：

```csharp
await RocHolidayDataSet.UpdateAsync();                    // 從遠端更新；連不上時丟 HttpRequestException
await RocHolidayDataSet.UpdateFromAsync("holidays.csv");  // 或從自己的 CSV 檔
```

全部的格式字串見 [README 的對照表](../README.md#民國日期-rocdatetime)。

## 證號的驗證與產生

```csharp
TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y190290172");       // 身分證字號：True
TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675");                    // 統一編號：True
TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AB12345678901234");  // 自然人憑證：True
TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/2134567");           // 手機條碼：True
TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("2134567");               // 捐贈碼：True
```

驗證只看號碼本身合不合規則，不會查這個號碼是否真的存在。

每一種也都能產生測試用的號碼，產生的一定通過驗證：

```csharp
string fakeId = TaiwanIdentifiers.NationalIdentificationCardNumber.Generate();
string fakeBan = TaiwanIdentifiers.UnifiedBusinessNumber.Generate(new Random(42));  // 固定種子可重現
```

## 髒話過濾

```csharp
ChineseProfanity.Contains("幹你娘都是說說的而已");      // True
ChineseProfanity.Replace("幹你娘都是說說的而已", '*');  // ***都是說說的而已

// 一般用字不會被當成髒話
ChineseProfanity.Contains("程式寫這樣乾脆別寫了");  // False
```

有些詞要看上下文才知道是不是在罵人。預設的 `Strict` 模式看不出來就遮，`Lenient` 模式有證據才遮：

```csharp
ChineseProfanity.Contains("母狗趴下");                                // True
ChineseProfanity.Contains("母狗趴下", ChineseProfanityMode.Lenient);  // False
```

## 接下來

- [README](../README.md)：各模組的完整說明
- [地址與郵遞區號 API](API.md)
- [從 2.x 升級到 3.0](MIGRATION_3_0.md)
- [授權細節](LICENSING.md)
