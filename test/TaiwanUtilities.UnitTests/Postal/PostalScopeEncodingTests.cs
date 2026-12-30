namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

/// <summary>
/// 依 rall1 的投遞範圍文字（SCOOP）核對查詢結果
/// </summary>
/// <remarks>
/// 每筆測試資料的註解引用 rall1 對應資料列的 SCOOP 原文與郵遞區號。
/// </remarks>
public sealed class PostalScopeEncodingTests
{
    [Theory]
    // 市府路：「1號」110204（臺北市政府）、「全」110051
    [InlineData("臺北市信義區市府路1號", "110204")]
    [InlineData("臺北市信義區市府路2號", "110051")]
    // 忠孝東路一段：「1號」100231（行政院）、「單全」100009
    [InlineData("臺北市中正區忠孝東路一段1號", "100231")]
    [InlineData("臺北市中正區忠孝東路一段3號", "100009")]
    // 民權東路六段：「13之  15號」114520、「單  45號至 105號」114059
    [InlineData("臺北市內湖區民權東路六段13之15號", "114520")]
    [InlineData("臺北市內湖區民權東路六段101之15號", "114059")]
    public void Find_SingleNumberScope_CoversOnlyThatNumber(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }
}
