namespace TaiwanUtilities.UnitTests;

using System.Text.Json;

using TaiwanUtilities;

using Xunit;

// 會改動行程層級靜態狀態（時間提供者、預設格式、假日資料）的測試都放在這個集合：
// 集合停用平行化，不會與其他測試類別同時執行；每個測試都在 finally 還原狀態
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class RocDateTimeGlobalStateCollection
{
    public const string Name = "RocDateTimeGlobalState";
}

[Collection(RocDateTimeGlobalStateCollection.Name)]
[Trait("Category", "Unit")]
public sealed class RocDateTimeGlobalStateTests
{
    [Fact]
    public void NowAndToday_FixedTimeProvider_AreTaipeiTime()
    {
        // Arrange
        var original = RocDateTime.TimeProvider;
        var utcNow = new DateTimeOffset(2025, 10, 23, 16, 30, 15, TimeSpan.Zero);

        try
        {
            RocDateTime.SetTimeProvider(new FixedTimeProvider(utcNow));

            // Act
            var now = RocDateTime.Now;
            var today = RocDateTime.Today;

            // Assert
            Assert.Equal(new RocDateTime(114, 10, 24, 0, 30, 15), now);
            Assert.Equal(new RocDateTime(114, 10, 24), today);
        }
        finally
        {
            RocDateTime.SetTimeProvider(original);
        }
    }

    [Fact]
    public void SetTimeProvider_Null_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(delegate
        {
            RocDateTime.SetTimeProvider(null!);
        });
    }

    [Fact]
    public void SetDefaultFormat_ShortDate_ChangesToStringButNotJson()
    {
        // Arrange
        var original = RocDateTime.DefaultFormat;
        var date = new RocDateTime(114, 10, 24, 13, 45, 30);

        try
        {
            RocDateTime.SetDefaultFormat(RocDateTimeFormats.ShortDate);

            // Act
            var text = date.ToString();
            var restored = JsonSerializer.Deserialize<RocDateTime>(JsonSerializer.Serialize(date));

            // Assert
            Assert.Equal(date.ToString(RocDateTimeFormats.ShortDate), text);
            Assert.Equal(date, restored);
        }
        finally
        {
            RocDateTime.SetDefaultFormat(original);
        }
    }

    [Fact]
    public void Holiday_ManualOverride_TakesPrecedenceUntilReload()
    {
        // Arrange
        var workday = new RocDateTime(114, 6, 17);
        var embeddedHoliday = new RocDateTime(114, 1, 1);

        try
        {
            // Act
            var before = workday.Holiday;
            RocHolidayDataSet.Add(workday, new RocHoliday(true, RocHolidayRole.All, "測試假日"));
            var overridden = workday.Holiday;
            var removedExisting = RocHolidayDataSet.Remove(embeddedHoliday);
            var removed = embeddedHoliday.Holiday;
            RocHolidayDataSet.Reload();
            var afterReload = workday.Holiday;
            var restored = embeddedHoliday.Holiday;

            // Assert
            Assert.False(before.IsHoliday);
            Assert.Equal(new RocHoliday(true, RocHolidayRole.All, "測試假日"), overridden);
            Assert.True(removedExisting);
            Assert.False(removed.IsHoliday);
            Assert.False(afterReload.IsHoliday);
            Assert.True(restored.IsHoliday);
        }
        finally
        {
            RocHolidayDataSet.Reload();
        }
    }

    [Fact]
    public async Task UpdateFromStreamAsync_YearOutsideEmbeddedData_BecomesAvailableUntilReload()
    {
        // Arrange
        const int YEAR = 2099;
        const string CSV = "date,is_holiday,role,description\n20990101,true,all,開國紀念日\n";
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(CSV));

        try
        {
            // Act
            var containedBefore = RocHolidayDataSet.ContainsYear(YEAR);
            await RocHolidayDataSet.UpdateFromStreamAsync(stream);
            var containedAfter = RocHolidayDataSet.ContainsYear(YEAR);
            var holiday = new RocDateTime(188, 1, 1).Holiday;
            RocHolidayDataSet.Reload();
            var containedAfterReload = RocHolidayDataSet.ContainsYear(YEAR);

            // Assert
            Assert.False(containedBefore);
            Assert.True(containedAfter);
            Assert.Equal(new RocHoliday(true, RocHolidayRole.All, "開國紀念日"), holiday);
            Assert.False(containedAfterReload);
        }
        finally
        {
            RocHolidayDataSet.Reload();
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
