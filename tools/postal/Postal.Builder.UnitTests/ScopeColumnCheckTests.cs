namespace TaiwanUtilities.Builder.UnitTests;

using System;
using System.IO;
using System.Collections.Generic;

using TaiwanUtilities;

using Xunit;

// Codegen 會寫 Console，和擷取 Console 的測試排在同一組依序跑
[Collection(nameof(Console))]
public sealed class ScopeColumnCheckTests
{
    private static PostalRuleData Row(string scope)
    {
        return new PostalRuleData
        {
            ZipCode = "100053",
            City = "臺北市",
            Area = "中正區",
            Road = "三元街",
            Scope = scope,
        };
    }

    [Fact]
    public void CheckScopeColumns_SingleNumberWithEmptyEnd_Passes()
    {
        // Arrange
        var row = Row("1號");
        row.NumberStart = 1;

        // Act
        var issues = DatasetValidator.CheckScopeColumns(new[] { row });

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void CheckScopeColumns_FromLaneInLaneColumn_Passes()
    {
        // Arrange
        var row = Row("雙 172巷以上");
        row.LaneStart = 172;
        row.NumberEnd = 9998;
        row.EvenOdd = 2;

        // Act
        var issues = DatasetValidator.CheckScopeColumns(new[] { row });

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void CheckScopeColumns_UpToNumberStartingAtOne_Passes()
    {
        // Arrange
        var row = Row("單 147號以下");
        row.NumberStart = 1;
        row.NumberEnd = 147;
        row.EvenOdd = 1;

        // Act
        var issues = DatasetValidator.CheckScopeColumns(new[] { row });

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void CheckScopeColumns_AlleyRangeInALane_Passes()
    {
        // Arrange
        var row = Row("74巷單  13弄至  45弄");
        row.LaneStart = 74;
        row.AlleyStart = 13;
        row.AlleyEnd = 45;
        row.EvenOdd = 1;

        // Act
        var issues = DatasetValidator.CheckScopeColumns(new[] { row });

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void CheckScopeColumns_RangeEndWithAllSubNumbersAndFloor_Passes()
    {
        // Arrange
        var row = Row("單 147號至 149號含附號 1樓");
        row.NumberStart = 147;
        row.NumberEnd = 149;
        row.NumberEndSub = 9999;
        row.EvenOdd = 1;
        row.FloorStart = 1;
        row.FloorEnd = 1;

        // Act
        var issues = DatasetValidator.CheckScopeColumns(new[] { row });

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void CheckScopeColumns_LaneEndpointStoredAsNumber_ReportsTheColumns()
    {
        // Arrange
        var row = Row("雙 172巷以上");
        row.NumberStart = 172;
        row.NumberEnd = 9998;
        row.EvenOdd = 2;

        // Act
        var issues = DatasetValidator.CheckScopeColumns(new[] { row });

        // Assert
        var issue = Assert.Single(issues);
        Assert.Equal("臺北市中正區三元街「雙 172巷以上」", issue.Location);
        Assert.Contains("LANE", issue.Message);
        Assert.Contains("NO_BGN", issue.Message);
    }

    // 以上的迄、以下的起、含附號、以上樓層的迄都是郵局填的佔位值，編碼只看 SCOOP，佔位值換了也不該擋住更新
    [Fact]
    public void CheckScopeColumns_FillerValuesOtherThanTheUsualOnes_Pass()
    {
        // Arrange
        var from = Row("雙 172號以上");
        from.NumberStart = 172;
        from.NumberEnd = 99999;
        from.EvenOdd = 2;
        var upTo = Row("單 147號以下");
        upTo.NumberEnd = 147;
        upTo.EvenOdd = 1;
        var withSub = Row("單 147號至 149號含附號");
        withSub.NumberStart = 147;
        withSub.NumberEnd = 149;
        withSub.EvenOdd = 1;
        var floorFrom = Row("374號 2樓以上");
        floorFrom.NumberStart = 374;
        floorFrom.NumberEnd = 374;
        floorFrom.FloorStart = 2;
        floorFrom.FloorEnd = 999;

        // Act
        var issues = DatasetValidator.CheckScopeColumns(new[] { from, upTo, withSub, floorFrom });

        // Assert
        Assert.Empty(issues);
    }

    [Fact]
    public void CheckScopeColumns_FloorThatDiffersFromTheScope_ReportsTheColumn()
    {
        // Arrange
        var row = Row("83號 1樓");
        row.NumberStart = 83;
        row.FloorStart = 2;
        row.FloorEnd = 2;

        // Act
        var issues = DatasetValidator.CheckScopeColumns(new[] { row });

        // Assert
        var issue = Assert.Single(issues);
        Assert.Contains("FLOOR 依 SCOOP 應為 1，實際為 2", issue.Message);
    }

    [Fact]
    public void CheckScopeColumns_UnknownScopeWording_ReportsTheRow()
    {
        // Arrange
        var row = Row("單 19號以下以上");

        // Act
        var issues = DatasetValidator.CheckScopeColumns(new[] { row });

        // Assert
        var issue = Assert.Single(issues);
        Assert.Equal("臺北市中正區三元街「單 19號以下以上」", issue.Location);
    }

    [Fact]
    public void Codegen_RowDisagreesWithItsScope_RefusesToWriteTheOutput()
    {
        // Arrange
        var good = Row("1號");
        good.NumberStart = 1;
        var bad = Row("雙 172巷以上");
        bad.NumberStart = 172;
        var outputPath = Path.Combine(Path.GetTempPath(), $"PostalData.{Guid.NewGuid():N}.g.cs");

        // Act
        var exitCode = Program.Codegen(new List<PostalRuleData> { good, bad }, "rall1.dbf", outputPath, string.Empty, null, null);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.False(File.Exists(outputPath));
    }
}
