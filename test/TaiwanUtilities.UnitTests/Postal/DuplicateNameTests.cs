namespace TaiwanUtilities.UnitTests;

using Xunit;
using Xunit.Abstractions;

public class DuplicateNameTests
{
    private readonly ITestOutputHelper _output;

    public DuplicateNameTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void Parse_FushiAddress_ExtractsAllComponents()
    {
        // Arrange & Act
        var addr = PostalAddress.Parse("花蓮縣秀林鄉富世村富世291號");

        // Assert - 輸出結果
        _output.WriteLine($"原始地址:     {addr.RawAddress}");
        _output.WriteLine($"正規化地址:   {addr.NormalizedAddress}");
        _output.WriteLine($"縣市:         {addr.City ?? "(null)"}");
        _output.WriteLine($"行政區:       {addr.District ?? "(null)"}");
        _output.WriteLine($"村:           {addr.Village ?? "(null)"}");
        _output.WriteLine($"路街:         {addr.Road ?? "(null)"}");
        _output.WriteLine($"Locality: {addr.Locality ?? "(null)"}");
        _output.WriteLine($"門牌號:       {addr.Number?.ToString() ?? "(null)"}");

        // 基本斷言
        Assert.Equal("花蓮縣", addr.City);
        Assert.Equal("秀林鄉", addr.District);
        Assert.Equal("富世村", addr.Village);
        Assert.Equal(291, addr.Number);

        // 「富世」應該被識別為什麼？
        // 選項1: Road = "富世" (沒有單位字的路名)
        // 選項2: Locality = "富世" (地區名稱)
        // 選項3: 被忽略（因為與村名重複）
    }

    [Fact]
    public void Parse_FushiAddress_CanQueryZipCode()
    {
        // Arrange
        var addr = PostalAddress.Parse("花蓮縣秀林鄉富世村富世291號");

        // Act
        var result = ZipCode.Find(addr.NormalizedAddress);

        // Assert
        Assert.NotEmpty(result.ShouldBeFound().ZipCode);
    }
}
