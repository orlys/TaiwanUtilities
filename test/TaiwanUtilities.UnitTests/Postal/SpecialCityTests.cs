namespace TaiwanUtilities.UnitTests;

using System.Linq;

using TaiwanUtilities;

using Xunit;
using Xunit.Abstractions;

/// <summary>
/// 測試特殊行政區名稱的地址解析
/// 包括：南海諸島、釣魚臺列嶼等特殊地名
/// </summary>
public class SpecialCityTests
{
    private readonly ITestOutputHelper _output;

    public SpecialCityTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Theory]
    [InlineData("南海諸東沙東沙", "817001")]
    [InlineData("南海諸南沙南沙", "819001")]
    [InlineData("釣魚臺釣魚臺列釣魚臺列嶼", "290001")]
    public void TestSpecialCityZipCodeLookup(string address, string expectedZipCode)
    {
        // Act
        var result = ZipCode.Find(address);

        // Debug output
        _output.WriteLine($"輸入地址: {address}");
        _output.WriteLine($"查詢結果: {result.ShouldBeFound().ZipCode}");
        _output.WriteLine($"預期郵遞區號: {expectedZipCode}");

        // Assert
        Assert.Equal(expectedZipCode, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    [InlineData("南海諸東沙東沙")]
    [InlineData("南海諸南沙南沙")]
    [InlineData("釣魚臺釣魚臺列釣魚臺列嶼")]
    [InlineData("南海諸東沙東沙1號")]
    [InlineData("釣魚臺釣魚臺列釣魚臺列嶼1號")]
    public void TestSpecialCityAddressParsing(string address)
    {
        // Act
        var parsed = PostalAddress.Parse(address);

        // Debug output
        _output.WriteLine($"原始地址: {address}");
        _output.WriteLine($"解析結果:");
        _output.WriteLine($"  City: '{parsed.City ?? "<null>"}'");
        _output.WriteLine($"  District: '{parsed.District ?? "<null>"}'");
        _output.WriteLine($"  Road: '{parsed.Road ?? "<null>"}'");
        _output.WriteLine($"  RawAddress: '{parsed.RawAddress}'");
        _output.WriteLine($"  NormalizedAddress: '{parsed.NormalizedAddress}'");

        // Assert - 地址應該能成功解析
        Assert.NotNull(parsed);
        Assert.NotNull(parsed.City);
        Assert.NotEqual("", parsed.City);
    }

}
