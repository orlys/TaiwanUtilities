namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities.Internals;

using Xunit;

public sealed class PostalMatchPickerTests
{
    // RuleFlags：bit0 有前綴巷；0 為路段層級的列
    private const int RoadLevel = 0;
    private const int InALane = 1;

    [Fact]
    public void Offer_ExactMatch_StopsWithThatRow()
    {
        // Arrange
        var picker = new PostalMatchPicker();

        // Act
        var weakStops = picker.Offer(0, PostalRuleSet.WeakMatch, RoadLevel);
        var exactStops = picker.Offer(1, PostalRuleSet.ExactMatch, RoadLevel);

        // Assert
        Assert.False(weakStops);
        Assert.True(exactStops);
        Assert.Equal(1, picker.Result);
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
