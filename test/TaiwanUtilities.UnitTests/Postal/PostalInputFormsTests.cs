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
        var components = PostalAddress.Parse(address).ValidateComponents();

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
        Assert.True(components.IsValid);
    }

    // 路名以「區、鎮、鄉、市」結尾：不能當成行政區蓋掉前面的行政區
    [Theory]
    // 新北市石門區茂林社區：「全」253001
    [InlineData("新北市石門區茂林社區1號", "253001")]
    // 臺南市官田區二鎮：「連  56號以下」720007
    [InlineData("臺南市官田區二鎮1號", "720007")]
    // 宜蘭縣蘇澳鎮港區：「連  49號以下」270011
    [InlineData("宜蘭縣蘇澳鎮港區1號", "270011")]
    // 新竹縣竹東鎮大鄉：「全」310014
    [InlineData("新竹縣竹東鎮大鄉1號", "310014")]
    // 桃園市桃園區南市：「全」330003
    [InlineData("桃園市桃園區南市1號", "330003")]
    // 臺北市信義區市府路：「1號」110204；門牌後的「B區」是大樓分區
    [InlineData("臺北市信義區市府路1號B區1樓", "110204")]
    public void Find_RoadOrTextEndingInADistrictUnit_KeepsTheDistrict(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);
        var components = PostalAddress.Parse(address).ValidateComponents();

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
        Assert.True(components.IsValid);
    }

    [Fact]
    public void Parse_TextEndingInADistrictUnitAfterTheNumber_KeepsTheDistrict()
    {
        // Act
        var address = PostalAddress.Parse("臺北市信義區市府路1號B區1樓");

        // Assert
        Assert.Equal("信義區", address.District);
        Assert.Equal("市府路", address.Road);
    }

    // 南海諸島與釣魚臺列嶼：rall1 的縣市、行政區名被欄寬截斷（南海諸、東沙、釣魚臺列），而且沒有區鄉鎮市字尾
    [Theory]
    // 南海諸 東沙 東沙：「全」817001
    [InlineData("南海諸島東沙島1號", "817001", "東沙")]
    [InlineData("南海諸島東沙群島1號", "817001", "東沙")]
    [InlineData("南海諸東沙東沙1號", "817001", "東沙")]
    // 南海諸 南沙 南沙：「全」819001
    [InlineData("南海諸島南沙島1號", "819001", "南沙")]
    // 宜蘭縣 釣魚臺列 釣魚臺列嶼：「全」290001
    [InlineData("宜蘭縣釣魚臺列嶼1號", "290001", "釣魚臺列")]
    [InlineData("宜蘭縣釣魚臺列釣魚臺列嶼1號", "290001", "釣魚臺列")]
    // 釣魚臺 釣魚臺列 釣魚臺列嶼：「全」290001
    [InlineData("釣魚臺釣魚臺列釣魚臺列嶼1號", "290001", "釣魚臺列")]
    // 高雄市 旗津區 東沙：「全」817001
    [InlineData("高雄市旗津區東沙1號", "817001", "旗津區")]
    public void Find_SpecialAreaWithATruncatedName_IsFound(string address, string expected, string expectedDistrict)
    {
        // Act
        var result = ZipCode.Find(address);
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
        Assert.Equal(expectedDistrict, parsed.District);
        Assert.True(parsed.ValidateComponents().IsValid);
    }

    // 路名鍵裡單獨一個「十」當序號：寫成阿拉伯數字 10 也要對得上
    [Theory]
    // 臺中市北屯區仁美十巷：「全」406034
    [InlineData("臺中市北屯區仁美10巷1號", "406034")]
    [InlineData("臺中市北屯區仁美十巷1號", "406034")]
    // 高雄市前鎮區台鋁十巷：「全」806024
    [InlineData("高雄市前鎮區台鋁10巷1號", "806024")]
    // 南投縣草屯鎮中正路雙十巷：「全」542025
    [InlineData("南投縣草屯鎮中正路雙10巷1號", "542025")]
    // 臺中市太平區長龍路二段南國八十巷：「全」411010
    [InlineData("臺中市太平區長龍路二段南國80巷1號", "411010")]
    public void Find_RoadNameWithALoneTenOrdinal_MatchesTheArabicNumber(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }
}
