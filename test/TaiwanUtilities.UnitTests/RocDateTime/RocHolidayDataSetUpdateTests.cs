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
    private const string GOV_CSV_URL = "https://gov.test/118.csv";
    private const string RELEASE_CSV_HEADER = "date,is_holiday,role,description\n";
    private const string GOV_CSV_HEADER = "西元日期,星期,是否放假,備註\n";

    [Fact]
    public async Task UpdateAsync_NewerReleaseForACachedYear_ReplacesThatYear()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        handler.Respond(RELEASE_API_URL, ReleaseJson("2026-12-01T00:00:00Z"));
        handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20290101,true,all,第一版\n");

        try
        {
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            handler.Respond(RELEASE_API_URL, ReleaseJson("2026-12-02T00:00:00Z"));
            handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20290101,true,all,第二版\n");

            // Act
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            var holiday = new RocDateTime(118, 1, 1).Holiday;

            // Assert
            Assert.Equal(new RocHoliday(true, RocHolidayRole.All, "第二版"), holiday);
        }
        finally
        {
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateAsync_ManualOverride_StillTakesPrecedenceOverDownloadedData()
    {
        // Arrange
        var handler = new FakeHttpMessageHandler();
        using var httpClient = new HttpClient(handler);
        handler.Respond(RELEASE_API_URL, ReleaseJson("2026-12-01T00:00:00Z"));
        handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20290101,true,all,下載的資料\n");
        var date = new RocDateTime(118, 1, 1);
        var manual = new RocHoliday(false, RocHolidayRole.None, "手動改成上班");

        try
        {
            RocHolidayDataSet.Add(date, manual);

            // Act
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            var holiday = date.Holiday;

            // Assert
            Assert.Equal(manual, holiday);
        }
        finally
        {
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
        handler.Respond(RELEASE_CSV_URL, RELEASE_CSV_HEADER + "20280101,true,all,開國紀念日\n");
        handler.Respond(GOV_DATASET_API_URL, GovDatasetJson(("118年中華民國政府行政機關辦公日曆表", GOV_CSV_URL)));
        handler.Respond(GOV_CSV_URL, GOV_CSV_HEADER + "20290101,一,2,原始公告\n");

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(new DateTimeOffset(2029, 6, 1, 0, 0, 0, TimeSpan.Zero)));
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            handler.Respond(GOV_CSV_URL, GOV_CSV_HEADER + "20290101,一,2,更正後\n");

            // Act
            await RocHolidayDataSet.UpdateAsync(httpClient, CancellationToken.None);
            var holiday = new RocDateTime(118, 1, 1).Holiday;

            // Assert
            Assert.Equal(new RocHoliday(true, RocHolidayRole.All, "更正後"), holiday);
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

    // 依網址回應預先登記的內容，沒登記的網址回 404
    private sealed class FakeHttpMessageHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, string> _responses = [];

        public void Respond(string url, string content)
        {
            _responses[url] = content;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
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
