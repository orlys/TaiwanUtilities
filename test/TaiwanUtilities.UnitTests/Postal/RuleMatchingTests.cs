namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

/// <summary>
/// 規則匹配進階測試
/// </summary>
public class RuleMatchingTests
{
    [Theory]
    [InlineData("臺北市大安區市府路單5號至15號", "單,至")]
    [InlineData("臺北市大安區市府路雙10號以下", "雙,以下")]
    [InlineData("臺北市大安區市府路5號含附號全", "含附號全")]
    [InlineData("臺北市大安區市府路連2之4號以上", "以上")]
    public void TestRuleTokenExtraction(string ruleStr, string expectedTokens)
    {
        var rule = new DeliveryRuleMatcher(ruleStr);
        var expected = expectedTokens.Split(',');

        Assert.Equal(expected.Length, rule.RuleTokens.Count);
        foreach (var token in expected)
        {
            Assert.Contains(token, rule.RuleTokens);
        }
    }
}
