namespace TaiwanUtilities.UnitTests;

using Xunit;
using System;
using System.Linq;
using System.Diagnostics;
using Xunit.Abstractions;

/// <summary>
/// 整合測試：驗證結構化投遞規則在完整流程中的運作
/// </summary>
public class StructuredValidationIntegrationTests
{
    private readonly ITestOutputHelper _output;

    public StructuredValidationIntegrationTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void TestBackwardCompatibility_LegacyTables_StillWork()
    {
        // 向後相容測試：確保舊的 precise 和 gradual 表仍然可用
        var result1 = ZipCode.Find("臺北市");
        Assert.NotNull(result1);

        var result2 = ZipCode.Find("臺北市信義區");
        Assert.NotNull(result2);

        var result3 = ZipCode.Find("臺北市信義區市府路");
        Assert.NotNull(result3);
    }

    [Fact]
    public void TestValidation_WithoutStructuredData_StillWorks()
    {
        // 測試在沒有結構化資料的情況下，基本驗證仍然有效
        var address = new PostalAddress
        {
            City = "臺北市",
            District = "信義區",
            Road = "市府路"
        };

        var validation = address.ValidateComponents();

        // 基本驗證應該通過
        Assert.True(validation.IsValidCity);
        Assert.True(validation.IsValidDistrict);
        Assert.True(validation.IsValidRoad);
    }

    [Fact]
    public void TestStructuredValidation_WithCompleteAddress()
    {
        // 測試完整地址的結構化驗證
        // 這個測試依賴於資料庫中有對應的 postal_rules 記錄
        var address = new PostalAddress
        {
            City = "臺北市",
            District = "信義區",
            Road = "市府路",
            Number = 1
        };

        var validation = address.ValidateComponents();

        // 基本驗證應該通過
        Assert.True(validation.IsValidCity);
        Assert.True(validation.IsValidDistrict);
        Assert.True(validation.IsValidRoad);

        // 如果資料庫有結構化資料，門牌驗證也應該執行
        // （如果資料庫為空，IsValidNumber 會保持預設值 true）
    }

    [Fact]
    public async System.Threading.Tasks.Task TestMultiThreadedAccess_PostalRuleQuery()
    {
        // 並發測試：多執行緒同時查詢投遞規則應該是安全的
        var tasks = new System.Threading.Tasks.Task[10];

        for (int i = 0; i < tasks.Length; i++)
        {
            tasks[i] = System.Threading.Tasks.Task.Run(() =>
            {
                for (int j = 0; j < 10; j++)
                {
                    var rules = TaiwanUtilities.Internals.PostalLookup.QueryPostalRules("臺北市", "中正區", "測試路");
                    Assert.NotNull(rules);
                }
            });
        }

        await System.Threading.Tasks.Task.WhenAll(tasks);
    }

    [Fact]
    public void TestPostalDatabaseVersionInfo_HasPostalRulesMetadata()
    {
        // 測試資料庫版本資訊是否包含新的元數據
        var versionInfo = ZipCode.DataVersion;

        Assert.NotNull(versionInfo);
        // 如果有版本資訊，應該包含基本欄位
        Assert.NotNull(versionInfo.Version);
        Assert.True(versionInfo.RecordCount >= 0);
    }

    [Theory]
    [InlineData("臺北市中正區一村巷1號")]
    [InlineData("臺北市中正區二村巷1號")]
    [InlineData("臺北市中正區三村巷1號")]
    public void TestEndToEnd_SpecialRoadName_FindZipCode(string address)
    {
        // 端對端測試：特殊路名的完整查詢流程
        var result = ZipCode.Find(address);

        // 應該能夠找到郵遞區號（如果資料庫有資料）
        Assert.NotNull(result);

        // 正規化後的地址應該保留中文數字
        var normalized = AddressTokenizer.Normalize(address);
        Assert.Contains("村巷", normalized);
    }

    [Fact]
    public void TestPostalRuleModel_CompleteWorkflow()
    {
        // 測試 PostalRule 模型的完整工作流程
        var rule = new PostalRule
        {
            ZipCode = "100",
            City = "臺北市",
            District = "中正區",
            Road = "測試路",
            LaneStart = 1,
            LaneEnd = 10,
            NumberStart = 1,
            NumberEnd = 100,
        };

        // 測試所有範圍檢查方法
        Assert.True(rule.IsLaneInRange(5));
        Assert.True(rule.IsNumberInRange(50));
        Assert.False(rule.IsLaneInRange(15));
        Assert.False(rule.IsNumberInRange(150));
    }

    [Fact]
    public void TestValidation_Messages_AreInformative()
    {
        // 測試驗證訊息是否具有資訊性
        var address = new PostalAddress
        {
            City = "不存在的縣市",
            District = "不存在的區",
            Road = "不存在的路"
        };

        var validation = address.ValidateComponents();

        // 應該有錯誤訊息
        Assert.NotEmpty(validation.Messages);

        // 訊息應該包含有用的資訊
        Assert.Contains(validation.Messages, msg => msg.Contains("不存在"));
    }
}
