namespace TaiwanUtilities.UnitTests;

using System.Net;
using System.Net.Http;
using System.Text;

using TaiwanUtilities;

using Xunit;

// UpdateAsync 的下載與合併；網路由假的 HttpMessageHandler 取代，不連網。
// 假日資料與時間提供者是行程層級的狀態，放進停用平行化的集合，每個測試都在 finally 還原
[Collection(RocDateTimeGlobalStateCollection.Name)]
[Trait("Category", "Unit")]
public sealed class RocHolidayDataSetUpdateTests
{
    private const string RELEASE_API_URL = "https://api.github.com/repos/orlys/TaiwanUtilities/releases/tags/holidays-latest";
    private const string RELEASE_CSV_URL = "https://release.test/holidays.csv";
    private const string GOV_DATASET_API_URL = "https://data.gov.tw/api/v2/rest/dataset/14718";
    private const string GOV_CSV_URL = "https://gov.test/188.csv";
    private const string RELEASE_CSV_HEADER = "date,is_holiday,role,description\n";
    private const string GOV_CSV_HEADER = "西元日期,星期,是否放假,備註\n";

    // 內嵌資料涵蓋這兩年，UpdateAsync 不會向 data.gov.tw 補
    private static readonly DateTimeOffset s_embeddedYearNow = new(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);

    // 內嵌資料沒有這兩年（2099、2100），UpdateAsync 會向 data.gov.tw 補
    private static readonly DateTimeOffset s_futureYearNow = new(2099, 6, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task UpdateAsync_NewerReleaseForACachedYear_ReplacesThatYear()
    {
        // Arrange
        var originalTimeProvider = RocDateTime.TimeProvider;
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        handler.Respond(RELEASE_API_URL, ReleaseJson("2026-12-01T00:00:00Z"));
        handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20980101,true,all,第一版\n");

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(s_embeddedYearNow));
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            handler.Respond(RELEASE_API_URL, ReleaseJson("2026-12-02T00:00:00Z"));
            handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20980101,true,all,第二版\n");

            // Act
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            var holiday = new RocDateTime(187, 1, 1).Holiday;

            // Assert
            Assert.Equal(new RocHoliday(true, RocHolidayRole.All, "第二版"), holiday);
        }
        finally
        {
            RocDateTime.SetTimeProvider(originalTimeProvider);
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateAsync_ManualOverride_StillTakesPrecedenceOverDownloadedData()
    {
        // Arrange
        var originalTimeProvider = RocDateTime.TimeProvider;
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        handler.Respond(RELEASE_API_URL, ReleaseJson("2026-12-01T00:00:00Z"));
        handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20980101,true,all,下載的資料\n");
        var date = new RocDateTime(187, 1, 1);
        var manual = new RocHoliday(false, RocHolidayRole.None, "手動改成上班");

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(s_embeddedYearNow));
            RocHolidayDataSet.Add(date, manual);

            // Act
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            var holiday = date.Holiday;

            // Assert
            Assert.Equal(manual, holiday);
        }
        finally
        {
            RocDateTime.SetTimeProvider(originalTimeProvider);
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateAsync_YearPreviouslyFilledFromDataGovTw_IsDownloadedAgain()
    {
        // Arrange
        var originalTimeProvider = RocDateTime.TimeProvider;
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        handler.Respond(RELEASE_API_URL, ReleaseJson("2026-12-01T00:00:00Z"));
        handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20980101,true,all,開國紀念日\n");
        handler.Respond(GOV_DATASET_API_URL, GovDatasetJson(("188年中華民國政府行政機關辦公日曆表", GOV_CSV_URL)));
        handler.Respond(GOV_CSV_URL, GOV_CSV_HEADER + "20990101,四,2,原始公告\n");

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(s_futureYearNow));
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            handler.Respond(GOV_CSV_URL, GOV_CSV_HEADER + "20990101,四,2,更正後\n");

            // Act
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            var holiday = new RocDateTime(188, 1, 1).Holiday;

            // Assert
            Assert.Equal(new RocHoliday(true, RocHolidayRole.All, "更正後"), holiday);
        }
        finally
        {
            RocDateTime.SetTimeProvider(originalTimeProvider);
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateAsync_NetworkUnreachable_ThrowsAndKeepsEmbeddedData()
    {
        // Arrange
        var originalTimeProvider = RocDateTime.TimeProvider;
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        handler.FailEveryRequest();

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(s_futureYearNow));

            // Act
            var error = await Record.ExceptionAsync(delegate
            {
                return RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            });
            var embeddedYearAvailable = RocHolidayDataSet.ContainsYear(RocHolidayDataSet.EmbeddedMaxYear);
            var newYearsDay = new RocDateTime(114, 1, 1).Holiday;

            // Assert
            Assert.IsType<HttpRequestException>(error);
            Assert.True(embeddedYearAvailable);
            Assert.True(newYearsDay.IsHoliday);
        }
        finally
        {
            RocDateTime.SetTimeProvider(originalTimeProvider);
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateAsync_ReleaseAnswersNotFound_Throws()
    {
        // Arrange
        var originalTimeProvider = RocDateTime.TimeProvider;
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(s_embeddedYearNow));

            // Act
            var error = await Record.ExceptionAsync(delegate
            {
                return RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            });

            // Assert
            Assert.IsType<HttpRequestException>(error);
        }
        finally
        {
            RocDateTime.SetTimeProvider(originalTimeProvider);
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateAsync_ReleaseFailsButDataGovTwAnswers_ThrowsAndKeepsTheFilledYear()
    {
        // Arrange
        var originalTimeProvider = RocDateTime.TimeProvider;
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        handler.Respond(GOV_DATASET_API_URL, GovDatasetJson(("188年中華民國政府行政機關辦公日曆表", GOV_CSV_URL)));
        handler.Respond(GOV_CSV_URL, GOV_CSV_HEADER + "20990101,四,2,開國紀念日\n");

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(s_futureYearNow));

            // Act
            var error = await Record.ExceptionAsync(delegate
            {
                return RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            });
            var filledYear = RocHolidayDataSet.ContainsYear(2099);

            // Assert
            Assert.IsType<HttpRequestException>(error);
            Assert.True(filledYear);
        }
        finally
        {
            RocDateTime.SetTimeProvider(originalTimeProvider);
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateAsync_ReleaseAnswersButDataGovTwFails_ThrowsAndKeepsTheReleaseYears()
    {
        // Arrange：只登記 Release 的網址，data.gov.tw 回 404
        var originalTimeProvider = RocDateTime.TimeProvider;
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        handler.Respond(RELEASE_API_URL, ReleaseJson("2026-12-02T00:00:00Z"));
        handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20980101,true,all,開國紀念日\n");

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(s_futureYearNow));

            // Act
            var error = await Record.ExceptionAsync(delegate
            {
                return RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            });
            var releaseYear = RocHolidayDataSet.ContainsYear(2098);
            var newYearsDay = new RocDateTime(187, 1, 1).Holiday;

            // Assert
            Assert.IsType<HttpRequestException>(error);
            Assert.True(releaseYear);
            Assert.True(newYearsDay.IsHoliday);
            Assert.Equal("開國紀念日", newYearsDay.Description);
        }
        finally
        {
            RocDateTime.SetTimeProvider(originalTimeProvider);
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateAsync_DataGovTwNotYetPublishedTheYear_CompletesNormally()
    {
        // Arrange
        var originalTimeProvider = RocDateTime.TimeProvider;
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        handler.Respond(RELEASE_API_URL, ReleaseJson("2026-12-01T00:00:00Z"));
        handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20980101,true,all,開國紀念日\n");
        handler.Respond(GOV_DATASET_API_URL, GovDatasetJson(("187年中華民國政府行政機關辦公日曆表", GOV_CSV_URL)));

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(s_futureYearNow));

            // Act
            var error = await Record.ExceptionAsync(delegate
            {
                return RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            });

            // Assert
            Assert.Null(error);
            Assert.False(RocHolidayDataSet.ContainsYear(2099));
        }
        finally
        {
            RocDateTime.SetTimeProvider(originalTimeProvider);
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateAsync_Canceled_ThrowsOperationCanceledException()
    {
        // Arrange
        var originalTimeProvider = RocDateTime.TimeProvider;
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(s_futureYearNow));

            // Act
            var error = await Record.ExceptionAsync(delegate
            {
                return RocHolidayDataSet.UpdateAsync(httpClient, cancellation.Token);
            });

            // Assert
            Assert.IsAssignableFrom<OperationCanceledException>(error);
        }
        finally
        {
            RocDateTime.SetTimeProvider(originalTimeProvider);
            RocHolidayDataSet.Reload();
        }
    }

    private static string ReleaseJson(string publishedAt)
    {
        return $$"""
            {
              "published_at": "{{publishedAt}}",
              "assets": [
                { "name": "holidays.csv", "browser_download_url": "{{RELEASE_CSV_URL}}" }
              ]
            }
            """;
    }

    private static string GovDatasetJson(params (string Description, string Url)[] files)
    {
        var distributions = files.Select(delegate ((string Description, string Url) file)
        {
            return $$"""{ "resourceFormat": "CSV", "resourceDescription": "{{file.Description}}", "resourceDownloadUrl": "{{file.Url}}" }""";
        });

        return $$"""{ "result": { "distribution": [ {{string.Join(", ", distributions)}} ] } }""";
    }

    // 依網址回應預先登記的內容，沒登記的網址回 404；FailEveryRequest 之後每個請求都像連不上代理伺服器一樣失敗
    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, string> _responses = [];
        private bool _failEveryRequest;

        public void Respond(string url, string content)
        {
            _responses[url] = content;
        }

        public void FailEveryRequest()
        {
            _failEveryRequest = true;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_failEveryRequest)
            {
                throw new HttpRequestException("Connection refused (127.0.0.1:9)");
            }

            if (!_responses.TryGetValue(request.RequestUri!.AbsoluteUri, out var content))
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(content, Encoding.UTF8),
            });
        }
    }

    // 回傳固定時間的時間提供者；測試不讀真實時鐘
    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _utcNow;
        }
    }
}
