namespace TaiwanUtilities.Builder.UnitTests;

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
    [InlineData("9號含附號", 0, int.MaxValue)]
    [InlineData("342號至 342之   1號", 0, 1)]
    [InlineData("151附號", 1, int.MaxValue)]
    public void Encode_RangeWithinOneNumber_DoesNotCoverLanes(string scope, int subStart, int subEnd)
    {
        // Act
        var rule = Encode(scope);

        // Assert
        Assert.Equal(rule.NumberStart, rule.NumberEnd);
        Assert.Equal(subStart, rule.SubStart);
        Assert.Equal(subEnd, rule.SubEnd);
        Assert.False(rule.CoversSubstreets);
    }
}
