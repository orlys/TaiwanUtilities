namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 假日 CSV 的解析是純函式：不改全域狀態、不打網路，可以直接驗證每一種資料列
[Trait("Category", "Unit")]
public sealed class RocHolidayCsvParsingTests
{
    private const string Header = "date,is_holiday,role,description";

    [Fact]
    public void ParseCsv_WellFormedRows_MapsEveryColumn()
    {
        // Arrange
        var target = new Dictionary<DateTime, RocHoliday>();
        var csv = string.Join(
            "\n",
            Header,
            "20300101, true , all     , 開國紀念日",
            "20300501,true,labor,勞動節",
            "20300903,true,soldier,軍人節",
            "20300928,true,teacher,教師節",
            "20300102,false,,");

        // Act
        RocHolidayDataSet.ParseCsv(csv, target);

        // Assert
        Assert.Equal(5, target.Count);
        Assert.Equal(new RocHoliday(true, RocHolidayRole.All, "開國紀念日"), target[new DateTime(2030, 1, 1)]);
        Assert.Equal(new RocHoliday(true, RocHolidayRole.Labor, "勞動節"), target[new DateTime(2030, 5, 1)]);
        Assert.Equal(new RocHoliday(true, RocHolidayRole.Soldier, "軍人節"), target[new DateTime(2030, 9, 3)]);
        Assert.Equal(new RocHoliday(true, RocHolidayRole.Teacher, "教師節"), target[new DateTime(2030, 9, 28)]);
        Assert.Equal(new RocHoliday(false, RocHolidayRole.None, string.Empty), target[new DateTime(2030, 1, 2)]);
    }

    [Theory]
    [InlineData("20300101,true,all")]
    [InlineData("2030011,true,all,欄位長度不對")]
    [InlineData("2030AB01,true,all,不是數字")]
    [InlineData("20300230,true,all,不存在的日期")]
    [InlineData("20301301,true,all,不存在的月份")]
    [InlineData("")]
    [InlineData("   ")]
    public void ParseCsv_MalformedRow_IsSkippedWithoutThrowing(string row)
    {
        // Arrange
        var target = new Dictionary<DateTime, RocHoliday>();
        var csv = string.Join("\n", Header, row, "20300101,true,all,開國紀念日");

        // Act
        RocHolidayDataSet.ParseCsv(csv, target);

        // Assert
        var entry = Assert.Single(target);
        Assert.Equal(new DateTime(2030, 1, 1), entry.Key);
    }

    [Fact]
    public void ParseCsv_HeaderOnlyOrEmpty_AddsNothing()
    {
        // Arrange
        var target = new Dictionary<DateTime, RocHoliday>();

        // Act
        RocHolidayDataSet.ParseCsv(Header, target);
        RocHolidayDataSet.ParseCsv(string.Empty, target);

        // Assert
        Assert.Empty(target);
    }

    [Fact]
    public void ParseCsv_DuplicateDate_LastRowWins()
    {
        // Arrange
        var target = new Dictionary<DateTime, RocHoliday>();
        var csv = string.Join("\n", Header, "20300101,false,,舊資料", "20300101,true,all,開國紀念日");

        // Act
        RocHolidayDataSet.ParseCsv(csv, target);

        // Assert
        Assert.Equal(new RocHoliday(true, RocHolidayRole.All, "開國紀念日"), Assert.Single(target).Value);
    }

    [Fact]
    public void ParseCsv_WindowsLineEndings_AreHandled()
    {
        // Arrange
        var target = new Dictionary<DateTime, RocHoliday>();
        var csv = Header + "\r\n20300101,true,all,開國紀念日\r\n20300102,false,,\r\n";

        // Act
        RocHolidayDataSet.ParseCsv(csv, target);

        // Assert
        Assert.Equal(2, target.Count);
        Assert.Equal("開國紀念日", target[new DateTime(2030, 1, 1)].Description);
    }
}
