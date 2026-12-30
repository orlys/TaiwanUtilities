namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// data.gov.tw 資料集 14718 的檔案挑選是純函式：輸入 metadata，輸出要下載的網址。
// 檔名照實際的資料集寫：原始 CSV、年中的「(1141020更新)」，以及 Google 行事曆專用的「(修正版)」
[Trait("Category", "Unit")]
public sealed class RocHolidayGovCsvSelectionTests
{
    private const string ORIGINAL_114 = "https://gov.test/114.csv";
    private const string GOOGLE_114 = "https://gov.test/114-google.csv";
    private const string UPDATED_114 = "https://gov.test/114-1141020.csv";
    private const string GOOGLE_CORRECTED_114 = "https://gov.test/114-google-corrected.csv";
    private const string ORIGINAL_115 = "https://gov.test/115.csv";
    private const string GOOGLE_115 = "https://gov.test/115-google.csv";

    // 與 2026-12 實際的資料集同順序（節錄 114、115 年）
    private static readonly (string Format, string Description, string Url)[] s_dataset14718 =
    [
        ("CSV", "114年中華民國政府行政機關辦公日曆表", ORIGINAL_114),
        ("CSV", "114年中華民國政府行政機關辦公日曆表_Google行事曆專用", GOOGLE_114),
        ("CSV", "114年中華民國政府行政機關辦公日曆表(1141020更新)", UPDATED_114),
        ("CSV", "115年中華民國政府行政機關辦公日曆表", ORIGINAL_115),
        ("CSV", "114年中華民國政府行政機關辦公日曆表_Google行事曆專用(修正版)", GOOGLE_CORRECTED_114),
        ("CSV", "115年中華民國政府行政機關辦公日曆表_Google行事曆專用", GOOGLE_115),
    ];

    [Fact]
    public void SelectGovCsvUrl_YearWithMidYearUpdate_PicksTheUpdateNotTheGoogleCorrection()
    {
        // Arrange
        var json = DatasetJson(s_dataset14718);

        // Act
        var url = RocHolidayDataSet.SelectGovCsvUrl(json, 2025);

        // Assert
        Assert.Equal(UPDATED_114, url);
    }

    [Fact]
    public void SelectGovCsvUrl_YearWithoutRevision_PicksTheOriginal()
    {
        // Arrange
        var json = DatasetJson(s_dataset14718);

        // Act
        var url = RocHolidayDataSet.SelectGovCsvUrl(json, 2026);

        // Assert
        Assert.Equal(ORIGINAL_115, url);
    }

    [Fact]
    public void SelectGovCsvUrl_SeveralDatedRevisionsInAnyOrder_PicksTheLatestDate()
    {
        // Arrange
        var json = DatasetJson(
            ("CSV", "114年中華民國政府行政機關辦公日曆表(1140301修正)", "https://gov.test/1140301.csv"),
            ("CSV", "114年中華民國政府行政機關辦公日曆表(1141201更新)", "https://gov.test/1141201.csv"),
            ("CSV", "114年中華民國政府行政機關辦公日曆表(1141020更新)", "https://gov.test/1141020.csv"),
            ("CSV", "114年中華民國政府行政機關辦公日曆表", ORIGINAL_114));

        // Act
        var url = RocHolidayDataSet.SelectGovCsvUrl(json, 2025);

        // Assert
        Assert.Equal("https://gov.test/1141201.csv", url);
    }

    [Theory]
    [InlineData("114年中華民國政府行政機關辦公日曆表(修正版)")]
    [InlineData("114年中華民國政府行政機關辦公日曆表(更新)")]
    public void SelectGovCsvUrl_UndatedRevision_BeatsTheOriginal(string revisionDescription)
    {
        // Arrange
        var json = DatasetJson(
            ("CSV", "114年中華民國政府行政機關辦公日曆表", ORIGINAL_114),
            ("CSV", revisionDescription, "https://gov.test/revision.csv"));

        // Act
        var url = RocHolidayDataSet.SelectGovCsvUrl(json, 2025);

        // Assert
        Assert.Equal("https://gov.test/revision.csv", url);
    }

    [Fact]
    public void SelectGovCsvUrl_OnlyGoogleCalendarFilesOrOtherFormats_ReturnsNull()
    {
        // Arrange
        var json = DatasetJson(
            ("CSV", "116年中華民國政府行政機關辦公日曆表_Google行事曆專用", "https://gov.test/116-google.csv"),
            ("JSON", "116年中華民國政府行政機關辦公日曆表", "https://gov.test/116.json"));

        // Act
        var url = RocHolidayDataSet.SelectGovCsvUrl(json, 2027);

        // Assert
        Assert.Null(url);
    }

    private static string DatasetJson(params (string Format, string Description, string Url)[] files)
    {
        var distributions = files.Select(delegate ((string Format, string Description, string Url) file)
        {
            return $$"""{ "resourceFormat": "{{file.Format}}", "resourceDescription": "{{file.Description}}", "resourceModifiedDate": null, "resourceDownloadUrl": "{{file.Url}}" }""";
        });

        return $$"""{ "result": { "distribution": [ {{string.Join(", ", distributions)}} ] } }""";
    }
}
