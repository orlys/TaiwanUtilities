namespace TaiwanUtilities.Builder.UnitTests;

using Xunit;

public sealed class ScopeTextTests
{
    [Fact]
    public void TryParse_Whole_ReturnsWholeWithoutParity()
    {
        // Act
        var parsed = ScopeText.TryParse("全", out var scope);

        // Assert
        Assert.True(parsed);
        Assert.Equal(ScopeKind.Whole, scope!.Kind);
        Assert.Equal(0, scope.Parity);
        Assert.Null(scope.Lane);
    }

    [Fact]
    public void TryParse_OddUpToNumber_ReturnsEndPoint()
    {
        // Act
        ScopeText.TryParse("單  19號以下", out var scope);

        // Assert
        Assert.Equal(ScopeKind.UpTo, scope!.Kind);
        Assert.Equal(1, scope.Parity);
        Assert.Null(scope.Start);
        Assert.Equal(new ScopePoint { Number = 19, SubNumber = 0, Unit = ScopeUnit.Number }, scope.End);
    }

    [Fact]
    public void TryParse_EvenFromLane_StartsAtTheLane()
    {
        // Act
        ScopeText.TryParse("雙 172巷以上", out var scope);

        // Assert
        Assert.Equal(ScopeKind.From, scope!.Kind);
        Assert.Equal(2, scope.Parity);
        Assert.Null(scope.Lane);
        Assert.Equal(new ScopePoint { Number = 172, SubNumber = 0, Unit = ScopeUnit.Lane }, scope.Start);
    }

    [Fact]
    public void TryParse_LanePrefix_IsTheContainerLane()
    {
        // Act
        ScopeText.TryParse("410巷雙  18號至  32號", out var scope);

        // Assert
        Assert.Equal(410, scope!.Lane);
        Assert.Equal(ScopeKind.Between, scope.Kind);
        Assert.Equal(18, scope.Start!.Number);
        Assert.Equal(32, scope.End!.Number);
    }

    [Fact]
    public void TryParse_SubNumberRangeOfOneNumber_EndsOnTheSameNumber()
    {
        // Act
        ScopeText.TryParse("19之   2號至之  14號", out var scope);

        // Assert
        Assert.Equal(new ScopePoint { Number = 19, SubNumber = 2, Unit = ScopeUnit.Number }, scope!.Start);
        Assert.Equal(new ScopePoint { Number = 19, SubNumber = 14, Unit = ScopeUnit.Number }, scope.End);
    }

    [Theory]
    [InlineData("9號含附號", 9, 0)]
    [InlineData("151附號", 151, 1)]
    [InlineData("2之   4號及以上附號", 2, 4)]
    public void TryParse_SubNumberForms_EndWithAllSubNumbers(string text, int number, int startSubNumber)
    {
        // Act
        ScopeText.TryParse(text, out var scope);

        // Assert
        Assert.Equal(ScopeKind.Between, scope!.Kind);
        Assert.Equal(new ScopePoint { Number = number, SubNumber = startSubNumber, Unit = ScopeUnit.Number }, scope.Start);
        Assert.Equal(new ScopePoint { Number = number, SubNumber = ScopeText.AllSubNumbers, Unit = ScopeUnit.Number }, scope.End);
    }

    [Fact]
    public void TryParse_PointWithFloor_KeepsTheFloors()
    {
        // Act
        ScopeText.TryParse("83號 1樓", out var scope);

        // Assert
        Assert.Equal(ScopeKind.Point, scope!.Kind);
        Assert.Equal(83, scope.Start!.Number);
        Assert.Equal(1, scope.FloorStart);
        Assert.Equal(1, scope.FloorEnd);
    }

    [Theory]
    [InlineData("")]
    [InlineData("單19號以下以上")]
    [InlineData("雙19號至")]
    [InlineData("19巷")]
    public void TryParse_TextOutsideTheGrammar_ReturnsFalse(string text)
    {
        // Act
        var parsed = ScopeText.TryParse(text, out var scope);

        // Assert
        Assert.False(parsed);
        Assert.Null(scope);
    }

    [Theory]
    // rall1：北屯路「439之 17巷全」、永和巷「22之12弄全」
    [InlineData("439之 17巷全", 439, 17, null, 0)]
    [InlineData("22之12弄全", null, 0, 22, 12)]
    [InlineData("297之  8巷  12弄雙  10號至  20號", 297, 8, 12, 0)]
    public void TryParse_SubNumberedLaneOrAlleyPrefix_KeepsTheSubNumber(string text, int? lane, int laneSub, int? alley, int alleySub)
    {
        // Act
        ScopeText.TryParse(text, out var scope);

        // Assert
        Assert.Equal(lane, scope!.Lane);
        Assert.Equal(laneSub, scope.LaneSub);
        Assert.Equal(alley, scope.Alley);
        Assert.Equal(alleySub, scope.AlleySub);
    }
}
