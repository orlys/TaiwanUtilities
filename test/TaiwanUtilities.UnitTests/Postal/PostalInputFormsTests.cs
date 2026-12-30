namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

/// <summary>
/// 地址的各種寫法（路名裡的中文數字、中文門牌、郵遞區號前綴、1F 樓層等）都要查得到
/// </summary>
/// <remarks>
/// 每筆測試資料的註解引用 rall1 對應資料列的 SCOOP 原文與郵遞區號。
/// </remarks>
public sealed class PostalInputFormsTests
{
    // 路名本身含中文數字加「號、樓、層」：正規化會把「五號」轉成「5號」，路名比對要認得回來
    [Theory]
    // 新北市瑞芳區五號路：「全」224010
    [InlineData("新北市瑞芳區五號路1號", "224010")]
    // 高雄市前鎮區第三十一號碼頭：「全」806011
    [InlineData("高雄市前鎮區第三十一號碼頭1號", "806011")]
    // 新北市雙溪區十三層：「全」227001
    [InlineData("新北市雙溪區十三層1號", "227001")]
    // 嘉義縣大林鎮福德大樓二樓：「全」622002
    [InlineData("嘉義縣大林鎮福德大樓二樓1號", "622002")]
    // 南投縣草屯鎮三層巷：「全」542021
    [InlineData("南投縣草屯鎮三層巷1號", "542021")]
    public void Find_RoadNameWithANumeralBeforeHaoLouOrCeng_IsFound(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }
}
