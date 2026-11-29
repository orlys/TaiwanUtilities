// SPDX-License-Identifier: MIT
// Copyright (c) 2024-2026 Orlys

namespace TaiwanUtilities.UnitTests;

using System;
using System.Linq;
using System.Threading.Tasks;

using Xunit;

/// <summary>
/// PostalRulesEngine 單元測試
/// </summary>
public class PostalRulesEngineTests
{
    [Fact]
    public void TestPreloadedEngine_BasicQuery()
    {
        // Arrange
        var addr = PostalAddress.Parse("臺北市信義區市府路1號");

        // Act
        var result = PostalRulesEngine.Find(addr);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("110204", result.ZipCode);
        Assert.IsType<ZipCodeFoundResult>(result);
    }

    [Fact]
    public void TestPreloadedEngine_NullWhenMissingComponents()
    {
        // Arrange - 缺少門牌號碼
        var addr = PostalAddress.Parse("臺北市信義區市府路");

        // Act
        var result = PostalRulesEngine.Find(addr);

        // Assert - 應該返回 null（需要 SQLite 漸進式查詢）
        Assert.Null(result);
    }

    [Fact]
    public void TestPreloadedEngine_NullWhenAddressNotFound()
    {
        // Arrange - 不存在的路名
        var addr = PostalAddress.Parse("臺北市信義區不存在路1號");

        // Act
        var result = PostalRulesEngine.Find(addr);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void TestPreloadedEngine_OddNumberRule()
    {
        // Arrange - 測試單號規則
        // 台北市中正區三元街單147號以下
        var addr = PostalAddress.Parse("臺北市中正區三元街145號");

        // Act
        var result = PostalRulesEngine.Find(addr);

        // Assert
        Assert.NotNull(result);
        Assert.True(!string.IsNullOrEmpty(result.ZipCode));
    }

    [Fact]
    public void TestPreloadedEngine_EvenNumberRule()
    {
        // Arrange - 測試雙號規則
        var addr = PostalAddress.Parse("臺北市中正區三元街146號");

        // Act
        var result = PostalRulesEngine.Find(addr);

        // Assert
        Assert.NotNull(result);
        Assert.True(!string.IsNullOrEmpty(result.ZipCode));
    }

    [Fact]
    public void TestPreloadedEngine_RangeRule()
    {
        // Arrange - 測試範圍規則
        // 使用已知存在的地址
        var addr = PostalAddress.Parse("臺北市大安區新生南路一段1號");

        // Act
        var result = PostalRulesEngine.Find(addr);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(6, result.ZipCode.Length);
    }

    [Fact]
    public void TestPreloadedEngine_DepartmentAndOffice()
    {
        // Arrange
        var addr = PostalAddress.Parse("臺北市信義區市府路1號");

        // Act
        var result = PostalRulesEngine.Find(addr);

        // Assert
        Assert.NotNull(result);
        // Department 和 Office 可能為 null，僅驗證結果存在
        Assert.Equal("110204", result.ZipCode);
    }

    [Fact]
    public void TestPreloadedEngine_ConcurrentAccess()
    {
        // Arrange
        var testAddress = "臺北市信義區市府路1號";

        // Act - 100 個並發查詢
        var tasks = Enumerable.Range(0, 100)
            .Select(i => Task.Run(() =>
            {
                var addr = PostalAddress.Parse(testAddress);
                var result = PostalRulesEngine.Find(addr);
                Assert.NotNull(result);
                Assert.Equal("110204", result.ZipCode);
            }))
            .ToArray();

        Task.WaitAll(tasks);

        // Assert - 無異常即通過
    }

    [Fact]
    public void TestPreloadedEngine_Stats()
    {
        // Act
        var (keys, rules, bytes) = PostalRulesEngine.GetStats();

        // Assert
        Assert.True(keys > 0, "索引鍵數量應大於 0");
        Assert.True(rules > 0, "規則總數應大於 0");
        Assert.True(bytes > 0, "記憶體占用應大於 0");
        Assert.True(bytes < 50_000_000, "記憶體占用應小於 50 MB"); // 預期約 6 MB
    }

    [Fact]
    public void TestPreloadedEngine_IntegrationWithZipCode()
    {
        // Arrange
        var address = "臺北市信義區市府路1號";

        // Act - 使用 ZipCode.Find（應該優先使用預載入引擎）
        var result = ZipCode.Find(address);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("110204", result.ShouldBeFound().ZipCode);
        Assert.IsType<ZipCodeFoundResult>(result);
    }

    [Fact]
    public void TestPreloadedEngine_CityOnlyAddress_ReturnsNotFound()
    {
        // SQLite 移除後，純縣市查詢（無路段門牌）不再支援漸進式 partial match
        var result = ZipCode.Find("臺北市");

        Assert.NotNull(result);
        Assert.IsType<ZipCodeNotFoundResult>(result);
    }

    [Fact]
    public void TestPreloadedEngine_MultipleAddresses()
    {
        // Arrange - 使用已知可以被預載入引擎找到的地址
        var testCases = new[]
        {
            "臺北市信義區市府路1號",
            "新北市板橋區文化路一段1號",  // DBF 無純「文化路」，需指定段別
            "高雄市苓雅區四維三路6號"
        };

        foreach (var address in testCases)
        {
            // Act
            var addr = PostalAddress.Parse(address);
            var result = PostalRulesEngine.Find(addr);

            // Assert - 如果預載入引擎找不到，使用 ZipCode.Find 驗證地址有效性
            if (result == null)
            {
                var fallbackResult = ZipCode.Find(address);
                Assert.True(!string.IsNullOrEmpty(fallbackResult.ShouldBeFound().ZipCode),
                    $"地址 {address} 應該能被查詢到");
            }
            else
            {
                // 預載入引擎找到了，驗證郵遞區號不為空
                Assert.True(!string.IsNullOrEmpty(result.ZipCode),
                    $"預載入引擎返回的郵遞區號不應為空：{address}");
            }
        }
    }

    [Fact]
    public void TestPreloadedEngine_AddressWithLane()
    {
        // Arrange - 含巷的地址（96巷奇數門牌從3號開始）
        var address = "臺北市大安區和平東路二段96巷3號";
        var addr = PostalAddress.Parse(address);

        // Act
        var result = PostalRulesEngine.Find(addr);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(6, result.ZipCode.Length);
    }

    [Fact]
    public void TestPreloadedEngine_AddressWithSubNumber()
    {
        // Arrange - 含附號的地址
        var addr = PostalAddress.Parse("臺北市信義區市府路1之2號");

        // Act
        var result = PostalRulesEngine.Find(addr);

        // Assert
        Assert.NotNull(result);
        Assert.True(!string.IsNullOrEmpty(result.ZipCode),
            "含附號地址應該能匹配到郵遞區號");
    }

    [Fact]
    public void TestPreloadedEngine_ParseNumericPrefix()
    {
        // 測試 ParseNumericPrefix 內部方法
        Assert.Equal(243, PostalRulesEngine.ParseNumericPrefix("243巷"));
        Assert.Equal(53, PostalRulesEngine.ParseNumericPrefix("53弄"));
        Assert.Equal(0, PostalRulesEngine.ParseNumericPrefix(null));
        Assert.Equal(0, PostalRulesEngine.ParseNumericPrefix(""));
        Assert.Equal(0, PostalRulesEngine.ParseNumericPrefix("巷"));
        Assert.Equal(17, PostalRulesEngine.ParseNumericPrefix("17"));
    }

    [Fact]
    public void TestPreloadedEngine_ConsistentWithZipCodeFind()
    {
        // Arrange - 驗證 PostalRulesEngine 和 ZipCode.Find 的結果一致
        var testAddresses = new[]
        {
            "臺北市信義區市府路1號",
            "新北市板橋區文化路1號",
            "臺北市中正區三元街145號",
        };

        foreach (var address in testAddresses)
        {
            var addr = PostalAddress.Parse(address);
            var preloadedResult = PostalRulesEngine.Find(addr);
            var zipCodeResult = ZipCode.Find(address);

            if (preloadedResult != null && zipCodeResult.IsFound())
            {
                Assert.Equal(zipCodeResult.ShouldBeFound().ZipCode, preloadedResult.ZipCode);
            }
        }
    }
}
