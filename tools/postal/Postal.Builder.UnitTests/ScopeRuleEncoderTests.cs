namespace TaiwanUtilities.Builder.UnitTests;

using System.Collections.Generic;

using Xunit;

public sealed class ScopeRuleEncoderTests
{
    private static EncodedRule Encode(string scope)
    {
        Assert.True(ScopeText.TryParse(scope, out var parsed));
        return ScopeRuleEncoder.Encode(parsed!);
    }

    [Fact]
    public void Encode_SingleNumber_CoversThatNumberAndItsSubNumbers()
    {
        // Act
        var rule = Encode("1號");

        // Assert
        Assert.Equal(1, rule.NumberStart);
        Assert.Equal(1, rule.NumberEnd);
        Assert.Equal(0, rule.SubStart);
        Assert.Equal(int.MaxValue, rule.SubEnd);
        Assert.False(rule.CoversSubstreets);
    }

    [Fact]
    public void Encode_SingleSubNumber_CoversOnlyThatSubNumber()
    {
        // Act
        var rule = Encode("202之   1號");

        // Assert
        Assert.Equal(202, rule.NumberStart);
        Assert.Equal(202, rule.NumberEnd);
        Assert.Equal(1, rule.SubStart);
        Assert.Equal(1, rule.SubEnd);
    }

    [Fact]
    public void Encode_SingleNumberInLane_KeepsTheLane()
    {
        // Act
        var rule = Encode("52巷  16號");

        // Assert
        Assert.Equal(52, rule.LaneStart);
        Assert.Equal(52, rule.LaneEnd);
        Assert.Equal(16, rule.NumberStart);
        Assert.Equal(16, rule.NumberEnd);
        Assert.False(rule.CoversSubstreets);
    }

    [Fact]
    public void Encode_NumberRange_CoversTheLanesBetween()
    {
        // Act
        var rule = Encode("單  21號至  39號");

        // Assert
        Assert.Null(rule.LaneStart);
        Assert.Equal(21, rule.NumberStart);
        Assert.Equal(39, rule.NumberEnd);
        Assert.Equal(int.MaxValue, rule.SubEnd);
        Assert.Equal(1, rule.Parity);
        Assert.True(rule.CoversSubstreets);
    }

    [Fact]
    public void Encode_FromLane_StartsAtTheLaneWithoutLaneConstraint()
    {
        // Act
        var rule = Encode("雙 172巷以上");

        // Assert
        Assert.Null(rule.LaneStart);
        Assert.Equal(172, rule.NumberStart);
        Assert.Equal(int.MaxValue, rule.NumberEnd);
        Assert.Equal(2, rule.Parity);
        Assert.True(rule.CoversSubstreets);
    }

    [Fact]
    public void Encode_UpToLane_EndsAfterTheWholeLane()
    {
        // Act
        var rule = Encode("單  99巷以下");

        // Assert
        Assert.Null(rule.LaneStart);
        Assert.Equal(0, rule.NumberStart);
        Assert.Equal(99, rule.NumberEnd);
        Assert.Equal(int.MaxValue, rule.SubEnd);
        Assert.True(rule.CoversSubstreets);
    }

    [Theory]
    [InlineData("雙  62巷至  94號", 62, 94)]
    [InlineData("單 223號至 301巷", 223, 301)]
    [InlineData("單 709巷至 759巷", 709, 759)]
    public void Encode_RangeWithLaneEndpoints_IsARangeOfTheRoad(string scope, int start, int end)
    {
        // Act
        var rule = Encode(scope);

        // Assert
        Assert.Null(rule.LaneStart);
        Assert.Equal(start, rule.NumberStart);
        Assert.Equal(end, rule.NumberEnd);
        Assert.True(rule.CoversSubstreets);
    }

    [Fact]
    public void Encode_AlleyRangeInALane_KeepsOnlyTheLaneAsContainer()
    {
        // Act
        var rule = Encode("74巷單  13弄至  45弄");

        // Assert
        Assert.Equal(74, rule.LaneStart);
        Assert.Equal(74, rule.LaneEnd);
        Assert.Null(rule.AlleyStart);
        Assert.Equal(13, rule.NumberStart);
        Assert.Equal(45, rule.NumberEnd);
        Assert.True(rule.CoversSubstreets);
    }

    [Fact]
    public void Encode_AlleyPrefix_IsTheContainerAlley()
    {
        // Act
        var rule = Encode("410巷  16弄全");

        // Assert
        Assert.Equal(410, rule.LaneStart);
        Assert.Equal(16, rule.AlleyStart);
        Assert.Equal(16, rule.AlleyEnd);
    }

    [Fact]
    public void Encode_OddWhole_CoversEveryOddSlot()
    {
        // Act
        var rule = Encode("單全");

        // Assert
        Assert.Equal(0, rule.NumberStart);
        Assert.Equal(int.MaxValue, rule.NumberEnd);
        Assert.Equal(1, rule.Parity);
        Assert.True(rule.CoversSubstreets);
    }

    [Fact]
    public void Encode_SubNumberOnTheStart_BoundsOnlyTheStart()
    {
        // Act
        var rule = Encode("雙 316之   1號至 318號");

        // Assert
        Assert.Equal(1, rule.SubStart);
        Assert.Equal(int.MaxValue, rule.SubEnd);
    }

    [Fact]
    public void Encode_SubNumberOnTheEnd_BoundsOnlyTheEnd()
    {
        // Act
        var rule = Encode("單  45號至 399之   8號");

        // Assert
        Assert.Equal(0, rule.SubStart);
        Assert.Equal(8, rule.SubEnd);
    }

    [Theory]
    [InlineData("151附號", 1, int.MaxValue)]
    [InlineData("403之   1號至之   8號", 1, 8)]
    public void Encode_SubNumbersOfOneNumber_DoNotCoverLanes(string scope, int subStart, int subEnd)
    {
        // Act
        var rule = Encode(scope);

        // Assert
        Assert.Equal(rule.NumberStart, rule.NumberEnd);
        Assert.Equal(subStart, rule.SubStart);
        Assert.Equal(subEnd, rule.SubEnd);
        Assert.False(rule.CoversSubstreets);
    }

    // 從 N號 本身起、連同附號的範圍涵蓋從 N號 岔出去的 N巷（rall1 中華一路「2號至   2之  10號」，官方查詢 2巷1號 也是它的 804055）
    [Theory]
    [InlineData("9號含附號", 0, int.MaxValue)]
    [InlineData("342號至 342之   1號", 0, 1)]
    [InlineData("2號至   2之  10號", 0, 10)]
    public void Encode_NumberThroughItsSubNumbers_CoversItsLane(string scope, int subStart, int subEnd)
    {
        // Act
        var rule = Encode(scope);

        // Assert
        Assert.Equal(rule.NumberStart, rule.NumberEnd);
        Assert.Equal(subStart, rule.SubStart);
        Assert.Equal(subEnd, rule.SubEnd);
        Assert.True(rule.CoversSubstreets);
    }

    [Theory]
    [InlineData("129號", "單  63之 1號以上")]
    [InlineData("雙 318號至 328號", "雙 206之 2號至 350號")]
    [InlineData("連  11號以下", "單 427號以下")]
    [InlineData("連 348號至 669號", "單 131號至 999號")]
    [InlineData("52巷全", "單   1號至 999號")]
    public void Compare_NarrowerOrInnerRule_SortsFirst(string first, string second)
    {
        // Arrange
        var narrow = Encode(first);
        var wide = Encode(second);

        // Act
        var order = ScopeRuleEncoder.Compare(narrow, wide);

        // Assert
        Assert.True(order < 0);
        Assert.True(ScopeRuleEncoder.Compare(wide, narrow) > 0);
    }

    [Fact]
    public void Compare_SubNumberRangeOfOneNumber_SortsBeforeThatNumber()
    {
        // Arrange
        var subRange = Encode("285之   1號至之   8號");
        var number = Encode("285號");

        // Act
        var order = ScopeRuleEncoder.Compare(subRange, number);

        // Assert
        Assert.True(order < 0);
    }

    [Fact]
    public void TrimEndsBeforeSiblingStarts_SiblingStartsAtASubNumber_StopsTheEndBeforeIt()
    {
        // Arrange
        var number = Encode("316號");
        var upTo = Encode("單 143號以下");
        var sibling = Encode("雙 316之   1號至 318號");
        var oddSibling = Encode("單 143之   1號至 401號");
        var group = new List<EncodedRule> { number, upTo, sibling, oddSibling };

        // Act
        ScopeRuleEncoder.TrimEndsBeforeSiblingStarts(group);

        // Assert
        Assert.Equal(0, number.SubEnd);
        Assert.Equal(0, upTo.SubEnd);
        Assert.Equal(int.MaxValue, sibling.SubEnd);
    }

    [Fact]
    public void TrimEndsBeforeSiblingStarts_SubRangeOfOneNumber_LeavesTheNumberOpen()
    {
        // Arrange
        var number = Encode("285號");
        var subRange = Encode("285之   1號至之   8號");

        // Act
        ScopeRuleEncoder.TrimEndsBeforeSiblingStarts(new List<EncodedRule> { number, subRange });

        // Assert
        Assert.Equal(int.MaxValue, number.SubEnd);
    }

    [Fact]
    public void TrimEndsBeforeSiblingStarts_SiblingInAnotherLane_LeavesTheEndOpen()
    {
        // Arrange
        var number = Encode("316號");
        var sibling = Encode("12巷雙 316之   1號至 318號");

        // Act
        ScopeRuleEncoder.TrimEndsBeforeSiblingStarts(new List<EncodedRule> { number, sibling });

        // Assert
        Assert.Equal(int.MaxValue, number.SubEnd);
    }

    [Theory]
    [InlineData("連 101巷以上", true, false)]
    [InlineData("連 101號以下", false, false)]
    [InlineData("單 263巷至 441之   2號", true, false)]
    [InlineData("單 249號至 263號", false, false)]
    [InlineData("雙 254巷至 320巷", true, true)]
    [InlineData("74巷單  13弄至  45弄", true, true)]
    public void Encode_EndpointUnits_AreKeptForTheBoundaryTieBreak(string scope, bool startsAtSubstreet, bool endsAtSubstreet)
    {
        // Act
        var rule = Encode(scope);

        // Assert
        Assert.Equal(startsAtSubstreet, rule.StartsAtSubstreet);
        Assert.Equal(endsAtSubstreet, rule.EndsAtSubstreet);
    }

    [Fact]
    public void GetFlags_RangeFromALaneToANumber_SetsEveryBit()
    {
        // Arrange
        var rule = Encode("12巷雙 254弄至 320號");

        // Act
        var flags = ScopeRuleEncoder.GetFlags(rule);

        // Assert
        // bit0 HasLane、bits2-3 雙號、bit4 涵蓋巷弄、bit5 起點是巷弄
        Assert.Equal(1 | (2 << 2) | 16 | 32, flags);
    }

    [Theory]
    [InlineData("10號地下 1樓至 1樓", -1, 1)]
    [InlineData("374號 2樓以上", 2, 99)]
    [InlineData("單  61號至  63號 1樓", 1, 1)]
    public void Encode_FloorLimitedRow_KeepsTheFloors(string scope, int floorStart, int floorEnd)
    {
        // Act
        var rule = Encode(scope);

        // Assert
        Assert.Equal(floorStart, rule.FloorStart);
        Assert.Equal(floorEnd, rule.FloorEnd);
        Assert.Equal(128, ScopeRuleEncoder.GetFlags(rule) & 128);
    }

    [Fact]
    public void Compare_SameWidthWithAndWithoutFloor_FloorRowFirst()
    {
        // Arrange
        var floorRow = Encode("單  61號至  63號 1樓");
        var plainRow = Encode("單  63號至  65號");

        // Act
        var order = ScopeRuleEncoder.Compare(floorRow, plainRow);

        // Assert
        Assert.True(order < 0);
    }

    [Fact]
    public void Encode_SubNumberedLanePrefix_KeepsTheLaneSubNumber()
    {
        // Act（rall1：北屯路「439之 17巷全」）
        var rule = Encode("439之 17巷全");

        // Assert
        Assert.Equal(439, rule.LaneStart);
        Assert.Equal(17, rule.LaneSub);
        Assert.Equal(0, rule.AlleySub);
    }

    [Fact]
    public void Encode_FromSubNumberedLane_StartsAtThatSubNumber()
    {
        // Act（rall1：經建路「單   5之  1巷以上」）
        var rule = Encode("單   5之  1巷以上");

        // Assert
        Assert.Null(rule.LaneStart);
        Assert.Equal(0, rule.LaneSub);
        Assert.Equal(5, rule.NumberStart);
        Assert.Equal(1, rule.SubStart);
        Assert.True(rule.StartsAtSubstreet);
    }

    [Fact]
    public void Order_RangeEndingAtASubNumberOfAPointRow_AddsTheSubNumberPieceFirst()
    {
        // Arrange（rall1 館南：「連 239號至 261之   2號」363006、「 261號」363201）
        var range = new PostalRuleData { ZipCode = "363006", Scope = "連 239號至 261之   2號", Department = "收件單位", Office = "投遞局" };
        var point = new PostalRuleData { ZipCode = "363201", Scope = " 261號" };
        var group = new List<PostalRuleData> { range, point };
        var encoded = new Dictionary<PostalRuleData, EncodedRule> { [range] = Encode(range.Scope), [point] = Encode(point.Scope) };

        // Act
        ScopeRuleEncoder.Order(group, encoded);

        // Assert
        Assert.Equal(3, group.Count);
        var piece = encoded[group[0]];
        Assert.Equal("363006", group[0].ZipCode);
        Assert.Equal(range.Scope, group[0].Scope);
        // GetDeliveryRules 靠 (SCOOP, 郵遞區號, 收件單位, 投遞局) 認出拆出來的段，四者都要沿用範圍的
        Assert.Equal((range.Department, range.Office), (group[0].Department, group[0].Office));
        Assert.Equal((261, 1, 261, 2), (piece.NumberStart, piece.SubStart, piece.NumberEnd, piece.SubEnd));
        Assert.True(piece.IsEndSubNumberPiece);
        Assert.Same(point, group[1]);
        Assert.Same(range, group[2]);
    }

    [Fact]
    public void Order_RangeEndingAtASubNumberWithoutAPointRow_AddsNothing()
    {
        // Arrange
        var range = new PostalRuleData { ZipCode = "363006", Scope = "連 239號至 261之   2號" };
        var group = new List<PostalRuleData> { range };
        var encoded = new Dictionary<PostalRuleData, EncodedRule> { [range] = Encode(range.Scope) };

        // Act
        ScopeRuleEncoder.Order(group, encoded);

        // Assert
        Assert.Single(group);
    }

    [Fact]
    public void Compare_FloorRowsOfOneRange_PutsTheRowWithTheGroundFloorFirst()
    {
        // Arrange（rall1 民生二路：「雙  58號至  60號 2樓以下」801729、「雙  58號至  60號 3樓以上」801728）
        var groundFloor = Encode("雙  58號至  60號 2樓以下");
        var upperFloors = Encode("雙  58號至  60號 3樓以上");

        // Act
        var order = ScopeRuleEncoder.Compare(groundFloor, upperFloors);

        // Assert
        Assert.True(order < 0);
        Assert.True(ScopeRuleEncoder.Compare(upperFloors, groundFloor) > 0);
    }
}
