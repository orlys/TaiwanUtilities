namespace TaiwanUtilities.UnitTests;

using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using TaiwanUtilities;

using Xunit;
using Xunit.Abstractions;

/// <summary>
/// PostalDatabase 靜態資料版本的測試
/// </summary>
/// <remarks>
/// 資料已編譯進 binary，無需外部資料庫。
/// 所有更新相關操作為 no-op。
/// </remarks>
public class DatabaseTests
{
    private readonly ITestOutputHelper _output;

    public DatabaseTests(ITestOutputHelper output)
    {
        _output = output;
    }

    #region 基本功能測試

    [Fact]
    public void TestCurrentVersion_ShouldReturnVersionInfo()
    {
        var version = ZipCode.DataVersion;

        Assert.NotNull(version);
        Assert.NotEmpty(version.Version);
    }

    #endregion

    #region 並發查詢測試

    [Fact]
    public void TestConcurrentQueries_SameResult()
    {
        const int threadCount = 10;
        const int queriesPerThread = 100;
        var results = new System.Collections.Concurrent.ConcurrentBag<string>();
        var threads = new System.Collections.Generic.List<Thread>();

        for (int i = 0; i < threadCount; i++)
        {
            var thread = new Thread(() =>
            {
                for (int j = 0; j < queriesPerThread; j++)
                {
                    var zipcode = ZipCode.Find("臺北市信義區市府路1號").ShouldBeFound().ZipCode;
                    results.Add(zipcode ?? string.Empty);
                }
            });
            threads.Add(thread);
            thread.Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Assert.Equal(threadCount * queriesPerThread, results.Count);
        // 所有結果應該相同（靜態資料）
        var distinctResults = results.Distinct().ToList();
        Assert.Single(distinctResults);
    }

    [Fact]
    public async Task TestConcurrentQueries_Async()
    {
        const int taskCount = 20;
        var tasks = new System.Collections.Generic.List<Task<string>>();

        for (int i = 0; i < taskCount; i++)
        {
            tasks.Add(Task.Run(() => ZipCode.Find("臺北市信義區市府路1號").ShouldBeFound().ZipCode ?? string.Empty));
        }

        var results = await Task.WhenAll(tasks);

        Assert.Equal(taskCount, results.Length);
        Assert.All(results, zipcode => Assert.Equal(results[0], zipcode));
    }

    #endregion

    #region 效能測試

    #endregion
}
