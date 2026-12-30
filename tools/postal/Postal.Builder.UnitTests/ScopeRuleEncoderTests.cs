namespace TaiwanUtilities.Builder.UnitTests;

using TaiwanUtilities;

using Xunit;

public sealed class ScopeRuleEncoderTests
{
    // 與 Program.ReadDbfFileStructured 相同：DBF 欄位的 0 讀成 null
    private static EncodedRule Encode(string scope, PostalRuleData row)
    {
        row.Scope = scope;
        Assert.True(ScopeText.TryParse(scope, out var parsed));
        return ScopeRuleEncoder.Encode(row, parsed!);
    }

    [Fact]
    public void Encode_SingleNumber_CoversOnlyThatNumber()
    {
        // Act
        var rule = Encode("1號", new PostalRuleData { NumberStart = 1 });

        // Assert
        Assert.Equal(1, rule.NumberStart);
        Assert.Equal(1, rule.NumberEnd);
        Assert.Equal(0, rule.SubStart);
        Assert.Equal(int.MaxValue, rule.SubEnd);
    }

    [Fact]
    public void Encode_SingleSubNumber_CoversOnlyThatSubNumber()
    {
        // Act
        var rule = Encode("202之   1號", new PostalRuleData { NumberStart = 202, NumberStartSub = 1 });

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
        var rule = Encode("52巷  16號", new PostalRuleData { LaneStart = 52, NumberStart = 16 });

        // Assert
        Assert.Equal(52, rule.LaneStart);
        Assert.Equal(16, rule.NumberStart);
        Assert.Equal(16, rule.NumberEnd);
    }

    [Fact]
    public void Encode_NumberRange_KeepsBothEnds()
    {
        // Act
        var rule = Encode("單  21號至  39號", new PostalRuleData { NumberStart = 21, NumberEnd = 39, EvenOdd = 1 });

        // Assert
        Assert.Equal(21, rule.NumberStart);
        Assert.Equal(39, rule.NumberEnd);
        Assert.Equal(1, rule.Parity);
    }
}
