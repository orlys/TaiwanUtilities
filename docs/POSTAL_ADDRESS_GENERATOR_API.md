# PostalAddressGenerator

隨機產生符合中華郵政投遞規則的台灣地址，每筆都附上對應的郵遞區號。主要拿來做測試資料：壓力測試、匯入流程的假資料、驗證自己的地址處理邏輯。

地址是從套件內嵌的投遞規則產生的，門牌會落在規則允許的範圍內，並遵守單雙號的限制。不讀檔，也不連線。

```csharp
using TaiwanUtilities;

var generator = new PostalAddressGenerator();
IReadOnlyList<GeneratedPostalAddress> addresses = generator.Generate(10);

foreach (GeneratedPostalAddress addr in addresses)
{
    Console.WriteLine($"{addr.FullAddress} ({addr.ZipCode})");
}
```

產生的是「規則上成立」的地址，不保證那個門牌真的有建築物。

## 建立產生器

```csharp
public PostalAddressGenerator()          // 每次執行的結果都不同
public PostalAddressGenerator(int seed)  // 相同的種子產生相同的地址序列
```

測試要能重現時用帶種子的版本：

```csharp
var first = new PostalAddressGenerator(seed: 42).Generate(100);
var second = new PostalAddressGenerator(seed: 42).Generate(100);
// 兩次的地址與順序完全相同
```

同一個種子只保證在同一版套件內結果相同。郵遞區號資料會隨中華郵政更新，換了版本序列就可能不一樣。

## Generate

```csharp
public IReadOnlyList<GeneratedPostalAddress> Generate(
    int count,
    Action<int, int>? progressCallback = null)
```

回傳剛好 `count` 筆地址；`count` 是 0 時回傳空清單。

`progressCallback` 收到的兩個引數是「已產生的筆數」和「總筆數」，每產生一萬筆呼叫一次。要求的數量不到一萬時不會被呼叫。

```csharp
var addresses = generator.Generate(50_000, (done, total) =>
{
    Console.WriteLine($"{done}/{total}");  // 10000/50000、20000/50000 …
});
```

## GeneratedPostalAddress

| 成員 | 型別 | 說明 |
|------|------|------|
| `FullAddress` | `string` | 完整的地址字串 |
| `ZipCode` | `string` | 這個地址的郵遞區號（3+3 碼） |
| `Address` | `PostalAddress` | 拆解後的地址，可以直接讀縣市、路名、門牌等欄位 |
| `Validate()` | `bool` | 用 `ZipCode.Find` 重新查一次，確認查到的郵遞區號和 `ZipCode` 相同 |
| `GetValidation()` | `PostalAddressValidation` | 縣市、行政區、路名各自是否存在的詳細結果 |
| `ToString()` | `string` | `完整地址 (郵遞區號)` |

產生器的單元測試會確認每一筆產生的地址都查得回自己的郵遞區號，所以 `Validate()` 平常都是 `true`。它的用途是在你自己的測試裡當一道檢查：

```csharp
var addresses = new PostalAddressGenerator(seed: 1).Generate(1000);
Assert.All(addresses, a => Assert.True(a.Validate()));
```

## 相關文件

- [`PostalAddress`](API.md#postaladdress)
- [`ZipCode.Find`](API.md#find)
