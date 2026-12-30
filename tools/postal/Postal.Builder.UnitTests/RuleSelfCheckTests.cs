namespace TaiwanUtilities.Builder.UnitTests;

using System.Collections.Generic;
using System.Linq;

using TaiwanUtilities;

using Xunit;

public sealed class RuleSelfCheckTests
{
    private static RuleSelfCheckResult Check(params (string Scope, string ZipCode)[] rows)
    {
        var group = rows
            .Select(r => new PostalRuleData { ZipCode = r.ZipCode, City = "臺北市", Area = "中正區", Road = "福州街", Scope = r.Scope })
            .ToList();
        var encoded = new Dictionary<PostalRuleData, EncodedRule>();
        foreach (var row in group)
        {
            Assert.True(ScopeText.TryParse(row.Scope, out var scope));
            encoded[row] = ScopeRuleEncoder.Encode(scope);
        }

        ScopeRuleEncoder.Order(group, encoded);
        return RuleSelfCheck.Run(new[] { group }, encoded);
    }

    [Fact]
    public void Run_ExceptionInsideARange_EveryEndpointReturnsItsOwnCode()
    {
        // Act
        var result = Check(("單   1號至  99號", "100001"), ("  51號", "100002"));

        // Assert
        Assert.Equal(3, result.Own);
        Assert.Equal(0, result.Claimed);
        Assert.Empty(result.Suspects);
    }

    [Fact]
    public void Run_NumberAndLaneMeetingAtOneNumber_EachRowKeepsItsUnit()
    {
        // Act
        var result = Check(("雙  10號以下", "100508"), ("雙  10巷以上", "100027"));

        // Assert
        Assert.Equal(2, result.Own);
        Assert.Empty(result.Suspects);
    }

    [Fact]
    public void Run_EndpointTakenByANarrowerRow_CountsAsClaimed()
    {
        // Act
        var result = Check(("單   1號至  99號", "100001"), ("  99號", "100002"));

        // Assert
        Assert.Equal(2, result.Own);
        Assert.Equal(1, result.Claimed);
        Assert.Empty(result.Suspects);
    }

    [Fact]
    public void Run_FloorRowsOfOneNumber_EachFloorReturnsItsOwnCode()
    {
        // Act
        var result = Check(("連   1號至  20號", "220040"), ("  10號 2樓", "220211"), ("  10號 6樓", "220207"));

        // Assert
        Assert.Equal(4, result.Own);
        Assert.Empty(result.Suspects);
    }

    [Fact]
    public void Run_LaneEndpointWithFloorRowsInThatLane_UsesTheRuntimePickOrder()
    {
        // Act
        // 「2巷」端點查 2巷1號、沒寫樓層：巷裡涵蓋 1 樓的列優先，不跳回路段的列
        var result = Check(("雙   2巷至  10巷", "100001"), ("2巷   1號 1樓", "100002"), ("2巷   1號 2樓以上", "100003"));

        // Assert
        Assert.Equal(3, result.Own);
        Assert.Equal(1, result.Claimed);
        Assert.Empty(result.Suspects);
    }

    [Fact]
    public void Run_SubNumbersOfOneNumber_DoesNotProbeTheNumberItself()
    {
        // Act
        // 「151附號」不含 151號，「2之   4號及以上附號」不含 2號，迄點的「全部附號」不是可查的門牌
        var result = Check(("151號", "251301"), ("151附號", "251025"), ("   2號至   2之   3號", "239017"), ("   2之   4號及以上附號", "239608"));

        // Assert
        Assert.Empty(result.Suspects);
    }

    [Fact]
    public void Run_TwoRowsWithTheSameScope_CountsOneAsDuplicate()
    {
        // Act
        // 同一門牌有多個大宗戶、各有區號時，rall1 會重複同一個 SCOOP；只能回傳其中一個，不算排序錯
        var result = Check(("   1號", "100001"), ("   1號", "100002"));

        // Assert
        Assert.Equal(1, result.Duplicates);
        Assert.Empty(result.Suspects);
    }

    [Fact]
    public void Run_EndpointTakenByAWiderRow_ReportsItAsSuspect()
    {
        // Act
        // 雙號列的端點寫成單號，本列收不到自己的端點，落到較寬的列
        var result = Check(("連   1號至  20號", "100001"), ("雙   5號至   9號", "100002"));

        // Assert
        Assert.Equal(new[] { "5號", "9號" }, result.Suspects.Select(s => s.Endpoint));
        Assert.All(result.Suspects, s => Assert.Equal("100001", s.Winner!.ZipCode));
    }

    [Fact]
    public void Run_SubNumberedLaneNextToTheBareLane_EachRowKeepsItsLane()
    {
        // Act（「297之8巷」與「297巷」是兩條巷）
        var result = Check(("297之  8巷   3號", "407775"), ("297巷   3號", "407043"));

        // Assert
        Assert.Equal(2, result.Own);
        Assert.Empty(result.Suspects);
    }

    [Fact]
    public void Run_RangeEndingAtASubNumberOfAPointRow_KeepsThoseSubNumbers()
    {
        // Act（rall1 館南：「連 239號至 261之   2號」363006、「 261號」363201）
        var result = Check(("連 239號至 261之   2號", "363006"), (" 261號", "363201"));

        // Assert
        Assert.Equal(3, result.Own);
        Assert.Equal(0, result.Claimed);
        Assert.Empty(result.Suspects);
    }
}
