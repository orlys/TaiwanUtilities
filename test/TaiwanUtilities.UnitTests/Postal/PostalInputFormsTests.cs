namespace TaiwanUtilities.UnitTests;

using System.Linq;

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

    // 中文門牌：十、二十、一百結尾，含〇／零、廿／卅，或有「之」附號
    [Theory]
    // 重慶南路一段：「10號」100503
    [InlineData("臺北市中正區重慶南路一段十號", "100503")]
    // 重慶南路一段：「雙  12號至  20號」100001
    [InlineData("臺北市中正區重慶南路一段二十號", "100001")]
    // 重慶南路一段：「雙  96號至 118巷」100004
    [InlineData("臺北市中正區重慶南路一段一百號", "100004")]
    // 重慶南路一段：「單  89號至 163號」100004（只轉最後一字會變成 1號）
    [InlineData("臺北市中正區重慶南路一段一百零一號", "100004")]
    [InlineData("臺北市中正區重慶南路一段一〇一號", "100004")]
    // 重慶南路一段：「雙  22號至  28號」100003（廿二不能變成 2號）
    [InlineData("臺北市中正區重慶南路一段廿二號", "100003")]
    // 重慶南路一段：「雙 120號至 122號」100005（附號不能吃掉門牌）
    [InlineData("臺北市中正區重慶南路一段一百二十二之一號", "100005")]
    [InlineData("臺北市中正區重慶南路一段壹佰貳拾貳號", "100005")]
    [InlineData("臺北市中正區重慶南路一段一二二號", "100005")]
    // 北屯路：「439之 17巷全」406501
    [InlineData("臺中市北屯區北屯路四三九之十七巷1號", "406501")]
    public void Find_ChineseHouseNumber_IsConvertedWhole(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    [InlineData("臺北市中正區重慶南路一段八十三之一號", 83, "1", null)]
    [InlineData("臺北市中正區重慶南路一段卅號", 30, null, null)]
    [InlineData("臺北市中正區重慶南路一段122號十樓", 122, null, "10樓")]
    [InlineData("臺北市中正區重慶南路一段122號二十樓", 122, null, "20樓")]
    public void Parse_ChineseHouseNumberOrFloor_IsConvertedWhole(string address, int number, string subNumber, string floor)
    {
        // Act
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal(number, parsed.Number);
        Assert.Equal(subNumber, parsed.SubNumbers is { Count: > 0 } ? string.Join("之", parsed.SubNumbers) : null);
        Assert.Equal(floor, parsed.Floor);
    }

    // 路名以中文數字結尾，後面又接中文門牌：數字不能連著路名的尾巴一起轉
    [Theory]
    // 苗栗縣後龍鎮百三：「全」356004
    [InlineData("苗栗縣後龍鎮百三一號", "356004")]
    [InlineData("苗栗縣後龍鎮百三1號", "356004")]
    [InlineData("苗栗縣後龍鎮百三一百零一號", "356004")]
    [InlineData("苗栗縣後龍鎮百三二十號", "356004")]
    // 苗栗縣獅潭鄉十一份四：「全」354002
    [InlineData("苗栗縣獅潭鄉十一份四二十號", "354002")]
    public void Find_RoadEndingInANumeralBeforeAChineseHouseNumber_IsFound(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    // 門牌後面用 1F、B1F 寫樓層
    [Theory]
    // 承德路三段：「83號 1樓」103247、「單  83號以下」103045
    [InlineData("臺北市大同區承德路三段83號1F", "103247")]
    [InlineData("臺北市大同區承德路三段83號1f", "103247")]
    [InlineData("臺北市大同區承德路三段83號１Ｆ", "103247")]
    [InlineData("臺北市大同區承德路三段83號1F-1", "103247")]
    [InlineData("臺北市大同區承德路三段83號5F", "103045")]
    // 實踐路：「5號地下1樓」220241、「5號 1樓以上」220240
    [InlineData("新北市板橋區實踐路5號B1F", "220241")]
    [InlineData("新北市板橋區實踐路5號b1f", "220241")]
    [InlineData("新北市板橋區實踐路5號3F", "220240")]
    // 樓層前面還有棟別
    [InlineData("臺北市大同區承德路三段83號B棟1F", "103247")]
    public void Find_FloorWrittenAsF_IsTheFloor(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    [InlineData("臺北市大同區承德路三段83號1F", "1樓", false, null)]
    [InlineData("臺北市大同區承德路三段83號12F之3", "12樓", false, 3)]
    [InlineData("臺北市大同區承德路三段83號1F-1", "1樓", false, 1)]
    [InlineData("新北市板橋區實踐路5號B2F", "地下2樓", true, null)]
    [InlineData("臺北市大同區承德路三段83號B棟5F", "5樓", false, null)]
    [InlineData("臺北市大同區承德路三段83號A棟B1F", "地下1樓", true, null)]
    [InlineData("臺北市大同區承德路三段83號A棟地下1樓", "地下1樓", true, null)]
    public void Parse_FloorWrittenAsF_IsTheFloor(string address, string floor, bool isBasement, int? subFloor)
    {
        // Act
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal(floor, parsed.Floor);
        Assert.Equal(isBasement, parsed.IsBasement);
        Assert.Equal(subFloor, parsed.SubFloor);
    }

    // 「83號之1」後面接樓層：附號和樓層各自分開，樓層的數字不會併進附號
    [Theory]
    [InlineData("臺北市大同區承德路三段83號之1 2F", 1, "2樓", false)]
    [InlineData("臺北市大同區承德路三段83號之1　２Ｆ", 1, "2樓", false)]
    [InlineData("臺北市大同區承德路三段83號之1 2樓", 1, "2樓", false)]
    [InlineData("臺北市大同區承德路三段83號-1 2F", 1, "2樓", false)]
    [InlineData("臺北市大同區承德路三段83號之1五樓", 1, "5樓", false)]
    [InlineData("臺北市大同區承德路三段83號之1地下2樓", 1, "地下2樓", true)]
    [InlineData("臺北市大同區承德路三段83號之1B1F", 1, "地下1樓", true)]
    [InlineData("臺北市大同區承德路三段83號之1之2 3F", 1, "3樓", false)]
    public void Parse_SubNumberAfterTheDoorThenAFloor_KeepsBoth(string address, int subNumber, string floor, bool isBasement)
    {
        // Act
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal(83, parsed.Number);
        Assert.Equal<int?>(subNumber, parsed.SubNumbers is { Count: > 0 } ? parsed.SubNumbers[0] : null);
        Assert.Equal(floor, parsed.Floor);
        Assert.Equal(isBasement, parsed.IsBasement);
    }

    // 不是樓層簡寫的英數字不動：「1FL」後面還有字母、「B1」沒有 F、名稱裡夾在字母中間的「5F」
    [Theory]
    [InlineData("臺北市大同區承德路三段83號1FL", null, false)]
    [InlineData("臺北市大同區承德路三段83號B1", "地下1樓", true)]
    [InlineData("臺北市大同區承德路三段83號AB5F", null, false)]
    public void Parse_LettersAndDigitsThatAreNotAFloorShorthand_AreLeftAlone(string address, string? floor, bool isBasement)
    {
        // Act
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal(floor, parsed.Floor);
        Assert.Equal(isBasement, parsed.IsBasement);
    }

    // 地址開頭寫了郵遞區號（3 碼或 3+3 共 6 碼）或國名：後面接縣市時拿掉再查
    [Theory]
    // 臺北市信義區市府路：「1號」110204
    [InlineData("110臺北市信義區市府路1號")]
    [InlineData("110 臺北市信義區市府路1號")]
    [InlineData("１１０臺北市信義區市府路1號")]
    [InlineData("110-臺北市信義區市府路1號")]
    [InlineData("（110）臺北市信義區市府路1號")]
    [InlineData("(110) 臺北市信義區市府路1號")]
    [InlineData("110204臺北市信義區市府路1號")]
    [InlineData("110204 臺北市信義區市府路1號")]
    [InlineData("110-204臺北市信義區市府路1號")]
    [InlineData("110 - 204 臺北市信義區市府路1號")]
    [InlineData("１１０-２０４臺北市信義區市府路1號")]
    [InlineData("臺灣臺北市信義區市府路1號")]
    [InlineData("台灣台北市信義區市府路1號")]
    [InlineData("中華民國臺北市信義區市府路1號")]
    [InlineData("中華民國110臺北市信義區市府路1號")]
    // 板橋區文化路一段：「單  21號以下」220052（開頭寫錯郵遞區號、用舊縣名也照地址查）
    [InlineData("220臺北縣板橋市文化路一段1號", "220052")]
    [InlineData("臺灣省臺北縣板橋市文化路一段1號", "220052")]
    [InlineData("中華民國台灣省台北縣板橋市文化路一段1號", "220052")]
    public void Find_LeadingPostcodeOrCountry_IsIgnored(string address, string expected = "110204")
    {
        // Act
        var result = ZipCode.Find(address);
        var validation = ZipCode.ValidateAddress(address);
        var english = PostalAddress.Parse(address).ToEnglish();

        // Assert
        var found = result.ShouldBeFound();
        Assert.Equal(expected, found.ZipCode);
        Assert.True(validation.IsValid);
        Assert.Equal(expected, validation.ZipCode);
        Assert.NotNull(english);
        Assert.DoesNotContain("110", english!);
    }

    // 寫的郵遞區號和查到的不一致：照地址查，驗證仍通過，但多一則訊息；比的是比對到的那一列的 3+3 碼，不是行政區的區號
    [Theory]
    // 新莊區五工路：「連 100號以下」248016（新莊區的區號是 242，這段由 248 投遞）
    [InlineData("242新北市新莊區五工路1號", "248016", true)]
    [InlineData("248新北市新莊區五工路1號", "248016", false)]
    [InlineData("248016新北市新莊區五工路1號", "248016", false)]
    [InlineData("248017新北市新莊區五工路1號", "248016", true)]
    // 市府路：「1號」110204、「全」110051
    [InlineData("110051臺北市信義區市府路1號", "110204", true)]
    [InlineData("110臺北市信義區市府路2號", "110051", false)]
    // 3+3 中間用破折號隔開時，比的是整個 6 碼
    [InlineData("110-204臺北市信義區市府路1號", "110204", false)]
    [InlineData("110-205臺北市信義區市府路1號", "110204", true)]
    public void ValidateAddress_LeadingPostcodeDiffersFromTheMatchedRow_AddsAMessage(string address, string expected, bool mismatch)
    {
        // Act
        var result = ZipCode.Find(address);
        var validation = ZipCode.ValidateAddress(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
        Assert.True(validation.IsValid);
        Assert.Equal(expected, validation.ZipCode);
        Assert.Equal(mismatch, validation.Messages.Any(m => m.Contains("郵遞區號")));
    }

    // 3+2 五碼的舊郵遞區號目前不處理（官方資料已下架、無法對照）：開頭寫五碼仍查不到
    [Fact]
    public void Find_LeadingFiveDigitPostcode_IsNotHandled()
    {
        // Act
        var result = ZipCode.Find("11008臺北市信義區市府路1號");

        // Assert
        Assert.IsType<ZipCodeNotFoundResult>(result);
    }

    // 開頭的「臺灣」是路名或門牌數字後面不是縣市時，不能拿掉
    [Theory]
    [InlineData("臺灣大道二段186號", "臺灣大道", 186, null)]
    [InlineData("150之1號", null, 150, 1)]
    public void Parse_LeadingTextThatIsNotAPostcodePrefix_IsKept(string address, string road, int number, int? subNumber)
    {
        // Act
        var parsed = PostalAddress.Parse(address);

        // Assert
        Assert.Equal(road, parsed.Road);
        Assert.Equal(number, parsed.Number);
        Assert.Equal(subNumber, parsed.SubNumbers is { Count: > 0 } ? parsed.SubNumbers[0] : null);
    }

    // 沒寫門牌：整條路只有一個郵遞區號才算查到，否則要門牌才分得出來
    [Theory]
    // 高雄市旗津區東沙：只有「全」817001
    [InlineData("高雄市旗津區東沙", "817001")]
    // 臺中市北屯區仁美十巷：只有「全」406034
    [InlineData("臺中市北屯區仁美十巷", "406034")]
    // 南海諸 東沙 東沙：只有「全」817001
    [InlineData("南海諸東沙東沙", "817001")]
    public void Find_RoadWithOneZipCodeAndNoHouseNumber_IsFound(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    // 市府路：「1號」110204、「全」110051
    [InlineData("臺北市信義區市府路")]
    // 富陽街：單號 110004、雙號 110003
    [InlineData("臺北市信義區富陽街")]
    public void Find_RoadWithSeveralZipCodesAndNoHouseNumber_IsNotFound(string address)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.IsType<ZipCodeNotFoundResult>(result);
    }

    // 大寫數字的段、「巿」（U+5DFF）寫成的市、簡體的号／楼／层
    [Theory]
    // 承德路三段：「 285號」103303
    [InlineData("臺北市大同區承德路參段285號", "103303")]
    [InlineData("臺北市大同區承德路叁段285號", "103303")]
    // 忠孝東路四段：「單  61號以下」106070
    [InlineData("臺北市大安區忠孝東路肆段1號", "106070")]
    // 忠孝東路五段：「2號」110063
    [InlineData("臺北市信義區忠孝東路伍段2號", "110063")]
    [InlineData("臺北巿大同區承德路三段285號", "103303")]
    [InlineData("臺北市大同區承德路三段285号", "103303")]
    // 承德路三段：「83號 1樓」103247、「單  83號以下」103045
    [InlineData("臺北市大同區承德路三段83号1楼", "103247")]
    [InlineData("臺北市大同區承德路三段83號1层", "103247")]
    public void Find_LookAlikeCharacters_ReadsThemAsTheUsualOnes(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }
}
