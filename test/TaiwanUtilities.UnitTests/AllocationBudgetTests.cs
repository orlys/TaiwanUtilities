#if NETCOREAPP
namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 以每次呼叫的配置量上限擋住量級上的效能退步（例如又回到每次配置數 MB）。
// 預算刻意抓在實測值的數倍；不斷言耗時，耗時會隨機器負載浮動。
// 預算是在 .NET 上量的，.NET Framework 沒有 GC.GetAllocatedBytesForCurrentThread，也不跑這組
[Trait("Category", "Unit")]
public sealed class AllocationBudgetTests
{
    public static TheoryData<string, long, Action> Budgets()
    {
        var address = PostalAddress.Parse("臺北市信義區市府路1號5樓之3");
        var number = new ChineseNumeric(123456789m);
        var date = new RocDateTime(115, 11, 29, 13, 45, 30);

        return new TheoryData<string, long, Action>
        {
            { "ZipCode.Find 查得到", 16 * 1024, delegate { ZipCode.Find("臺北市信義區市府路1號"); } },
            { "ZipCode.Find 官方答案表", 16 * 1024, delegate { ZipCode.Find("高雄市鳳山區明昌街151號"); } },
            { "ZipCode.Find 門牌不在規則內", 32 * 1024, delegate { ZipCode.Find("台北市大安區忠孝東路四段100巷5號3樓之2"); } },
            { "ZipCode.Find 只到行政區", 16 * 1024, delegate { ZipCode.Find("臺北市信義區"); } },
            { "ZipCode.Find 非地址", 16 * 1024, delegate { ZipCode.Find("這不是地址"); } },
            { "ZipCode.Find 路名錯字", 9 * 1024, delegate { ZipCode.Find("南投縣草屯鎮嘉與街1號"); } },
            { "ZipCode.Find 村里別名", 10 * 1024, delegate { ZipCode.Find("屏東縣新埤鄉新埤裡三民路1號"); } },
            { "ZipCode.ValidateAddress", 16 * 1024, delegate { ZipCode.ValidateAddress("臺北市信義區市府路1號"); } },
            { "ZipCode.GetSuggestions 一筆", 32 * 1024, delegate { ZipCode.GetSuggestions("台北市信義區市府", 5); } },
            { "ZipCode.GetSuggestions 十筆", 128 * 1024, delegate { ZipCode.GetSuggestions("台北市信義區", 10); } },
            { "ZipCode.GetSuggestions 無結果", 4 * 1024, delegate { ZipCode.GetSuggestions("火星市不存在區", 5); } },
            { "PostalAddress.Parse", 32 * 1024, delegate { PostalAddress.Parse("臺北市信義區市府路1號5樓之3"); } },
            { "PostalAddress.ValidateComponents", 16 * 1024, delegate { address.ValidateComponents(); } },
            { "ChineseNumeric.Parse", 8 * 1024, delegate { ChineseNumeric.Parse("壹億貳仟參佰肆拾伍萬陸仟柒佰捌拾玖"); } },
            { "ChineseNumeric.ToString", 8 * 1024, delegate { number.ToString(ChineseNumericFormats.TraditionalUppercase); } },
            { "RocDateTime.Parse", 16 * 1024, delegate { RocDateTime.Parse("民國115年11月29日"); } },
            { "RocDateTime.ToString", 4 * 1024, delegate { date.ToString(); } },
            { "ChineseProfanity.Contains", 8 * 1024, delegate { ChineseProfanity.Contains("今天在操場跑步三圈，程式寫這樣乾脆別寫了"); } },
        };
    }

    [Theory]
    [MemberData(nameof(Budgets))]
    public void Call_Steady_AllocatesWithinBudget(string name, long budgetBytes, Action call)
    {
        // Arrange
        const int WARM_UP = 50;
        const int ITERATIONS = 200;
        for (var i = 0; i < WARM_UP; i++)
        {
            call();
        }

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < ITERATIONS; i++)
        {
            call();
        }

        var perCall = (GC.GetAllocatedBytesForCurrentThread() - before) / ITERATIONS;

        // Assert
        Assert.True(perCall <= budgetBytes, $"{name}: {perCall:N0} bytes per call, budget {budgetBytes:N0}");
    }
}
#endif
