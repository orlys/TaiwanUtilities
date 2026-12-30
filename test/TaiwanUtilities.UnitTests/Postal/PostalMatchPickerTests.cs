namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities.Internals;

using Xunit;

public sealed class PostalMatchPickerTests
{
    // RuleFlags：bit0 有前綴巷；0 為路段層級的列
    private const int RoadLevel = 0;
    private const int InALane = 1;

    [Fact]
    public void Offer_NamedMatch_StopsWithThatRow()
    {
        // Arrange
        var picker = new PostalMatchPicker();

        // Act
        var weakStops = picker.Offer(0, PostalRuleSet.WeakMatch, RoadLevel);
        var namedStops = picker.Offer(1, PostalRuleSet.NamedMatch, RoadLevel);

        // Assert
        Assert.False(weakStops);
        Assert.True(namedStops);
        Assert.Equal(1, picker.Result);
    }

    [Fact]
    public void Offer_ExactRowThenARowNamingTheDoor_PicksTheNamingRow()
    {
        // Arrange（學成路351號：「單 305號至 361號」較窄先比，「單 351號以下」明寫 351號）
        var picker = new PostalMatchPicker();

        // Act
        var exactStops = picker.Offer(0, PostalRuleSet.ExactMatch, RoadLevel);
        picker.Offer(1, PostalRuleSet.NamedMatch, RoadLevel);

        // Assert
        Assert.False(exactStops);
        Assert.Equal(1, picker.Result);
    }

    [Fact]
    public void Offer_ExactRowOnly_PicksIt()
    {
        // Arrange
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.ExactMatch, RoadLevel);
        picker.Offer(1, PostalRuleSet.ExactMatch, RoadLevel);
        picker.Offer(2, PostalRuleSet.WeakMatch, RoadLevel);

        // Assert
        Assert.Equal(0, picker.Result);
    }

    [Fact]
    public void Offer_ExactRowInALaneThenARoadRow_StopsBeforeTheRoadRow()
    {
        // Arrange
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.ExactMatch, InALane);
        var stops = picker.Offer(1, PostalRuleSet.NamedMatch, RoadLevel);

        // Assert
        Assert.True(stops);
        Assert.Equal(0, picker.Result);
    }

    [Fact]
    public void Offer_GroundFloorRowAndWeakRows_PicksTheGroundFloorRow()
    {
        // Arrange
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.WeakMatch, RoadLevel);
        picker.Offer(1, PostalRuleSet.GroundFloorMatch, RoadLevel);
        picker.Offer(2, PostalRuleSet.WeakMatch, RoadLevel);

        // Assert
        Assert.Equal(1, picker.Result);
    }

    [Fact]
    public void Offer_GroundFloorRowInALaneThenARoadRow_StopsBeforeTheRoadRow()
    {
        // Arrange
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.GroundFloorMatch, InALane);
        var stops = picker.Offer(1, PostalRuleSet.ExactMatch, RoadLevel);

        // Assert
        Assert.True(stops);
        Assert.Equal(0, picker.Result);
    }

    [Fact]
    public void Offer_GroundFloorRowThenAnExactRowAtTheSameLevel_PicksTheExactRow()
    {
        // Arrange
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.GroundFloorMatch, RoadLevel);
        picker.Offer(1, PostalRuleSet.ExactMatch, RoadLevel);

        // Assert
        Assert.Equal(1, picker.Result);
    }

    [Fact]
    public void Offer_LaneOfADoorRowThenAWeakRow_PicksTheWeakRow()
    {
        // Arrange（南京東路二段111巷：「111號至 111之 2號」較窄先比，「單 111號至 113號」的端點是 111號）
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.LaneOfADoorMatch, RoadLevel);
        picker.Offer(1, PostalRuleSet.WeakMatch, RoadLevel);

        // Assert
        Assert.Equal(1, picker.Result);
    }

    [Fact]
    public void Offer_LaneOfADoorRowOnly_PicksIt()
    {
        // Arrange（中華一路2巷：只有「2號至   2之  10號」涵蓋 2號）
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.LaneOfADoorMatch, RoadLevel);

        // Assert
        Assert.Equal(0, picker.Result);
    }

    [Fact]
    public void Offer_LaneOfADoorRowThenASubNumberedLaneRow_PicksTheSubNumberedLaneRow()
    {
        // Arrange（五權路2巷：「2號至   2之   2號」較窄先比，「2之192巷雙   6號以下」的 LANE 欄位是 2）
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.LaneOfADoorMatch, RoadLevel);
        picker.Offer(1, PostalRuleSet.SubNumberedLaneMatch, InALane);

        // Assert
        Assert.Equal(1, picker.Result);
    }

    [Fact]
    public void Offer_SubNumberedLaneRowThenAWeakRow_PicksTheWeakRow()
    {
        // Arrange
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.SubNumberedLaneMatch, InALane);
        picker.Offer(1, PostalRuleSet.WeakMatch, RoadLevel);

        // Assert
        Assert.Equal(1, picker.Result);
    }

    [Fact]
    public void Result_NothingMatched_IsMinusOne()
    {
        // Arrange
        var picker = new PostalMatchPicker();

        // Act
        picker.Offer(0, PostalRuleSet.NoMatch, RoadLevel);

        // Assert
        Assert.Equal(-1, picker.Result);
    }
}
