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

    [Theory]
    // 中正區三元街：「雙 170號以下」100060、「雙 172巷以上」100053
    [InlineData("臺北市中正區三元街170號", "100060")]
    [InlineData("臺北市中正區三元街172號", "100053")]
    [InlineData("臺北市中正區三元街180號", "100053")]
    [InlineData("臺北市中正區三元街172巷1號", "100053")]
    // 內湖區大湖山莊街：「單 219巷以上」114016、「單 117號至 217號」114018
    [InlineData("臺北市內湖區大湖山莊街217號", "114018")]
    [InlineData("臺北市內湖區大湖山莊街221號", "114016")]
    [InlineData("臺北市內湖區大湖山莊街219巷5號", "114016")]
    // 松山區三民路：「雙  60號以下」105052、「雙  62巷至  94號」105069
    [InlineData("臺北市松山區三民路62號", "105069")]
    [InlineData("臺北市松山區三民路70巷3號", "105069")]
    // 中正區中華路一段：「單   1巷至  55號」100005
    [InlineData("臺北市中正區中華路一段49號", "100005")]
    // 松山區八德路三段：「單  99巷以下」105037、「單 101號以上」105038
    [InlineData("臺北市松山區八德路三段97號", "105037")]
    [InlineData("臺北市松山區八德路三段99巷2號", "105037")]
    [InlineData("臺北市松山區八德路三段101號", "105038")]
    // 松山區八德路四段：「單 709巷至 759巷」105058
    [InlineData("臺北市松山區八德路四段711號", "105058")]
    [InlineData("臺北市松山區八德路四段759巷8號", "105058")]
    public void Find_RangeWithLaneEndpoint_CoversNumbersAndLanes(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    // 松山區八德路三段：「74巷單  13弄至  45弄」105048、「74巷雙  16號至  70號」105046、「74巷單  47號以上」105044
    [InlineData("臺北市松山區八德路三段74巷13弄2號", "105048")]
    [InlineData("臺北市松山區八德路三段74巷20號", "105046")]
    [InlineData("臺北市松山區八德路三段74巷51弄3號", "105044")]
    // 內湖區民權東路六段：「206巷單 121號至 143弄」114056、「206巷 121弄全」114054
    [InlineData("臺北市內湖區民權東路六段206巷125號", "114056")]
    [InlineData("臺北市內湖區民權東路六段206巷121弄8號", "114054")]
    public void Find_RangeWithAlleyEndpoint_CoversNumbersAndAlleysInTheLane(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    // 信義區富陽街：「雙  94號以下」110003
    [InlineData("臺北市信義區富陽街46巷1號", "110003")]
    // 大安區仁愛路四段：「單  37號至 101號」106074、「71巷   1號」106444
    [InlineData("臺北市大安區仁愛路四段71巷3號", "106074")]
    [InlineData("臺北市大安區仁愛路四段71巷1號", "106444")]
    // 北投區一心路：「全」112017
    [InlineData("臺北市北投區一心路20巷3號", "112017")]
    // 中正區忠孝東路一段：「單全」100009、「雙全」100024
    [InlineData("臺北市中正區忠孝東路一段49巷2號", "100009")]
    [InlineData("臺北市中正區忠孝東路一段50巷3號", "100024")]
    public void Find_LaneInsideARoadRange_FollowsTheRangeOnItsSide(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    // 新店區安康路二段：「316號」231048、「雙 316之   1號至 318號」231046
    [InlineData("新北市新店區安康路二段316號", "231048")]
    [InlineData("新北市新店區安康路二段316之1號", "231046")]
    [InlineData("新北市新店區安康路二段318號", "231046")]
    // 松山區延壽街：「單 143號以下」105067、「單 143之   1號至 401號」105028
    [InlineData("臺北市松山區延壽街143號", "105067")]
    [InlineData("臺北市松山區延壽街145號", "105028")]
    public void Find_SubNumberOnARangeEnd_BoundsOnlyThatEnd(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Fact]
    public void Find_RangeInsideAWiderRange_PrefersTheNarrowerRange()
    {
        // Act
        // 大安區仁愛路四段：「單 107號至 109號」106430 落在「單 103號至 139號」106063 之內
        var result = ZipCode.Find("臺北市大安區仁愛路四段107號");

        // Assert
        Assert.Equal("106430", result.ShouldBeFound().ZipCode);
    }

    [Theory]
    // 臺中市北區三民路三段：「129號」404336、「單 143號至 173號」404335、「單 177號至 189號」404335、「單  63之 1號以上」404010
    [InlineData("臺中市北區三民路三段129號", "404336")]
    [InlineData("臺中市北區三民路三段143號", "404335")]
    [InlineData("臺中市北區三民路三段189號", "404335")]
    // 高雄市前金區中正四路：「103號」801604、「139號」801607、「151號」801609、「單  79之 1號至 261號」801006
    [InlineData("高雄市前金區中正四路103號", "801604")]
    [InlineData("高雄市前金區中正四路139號", "801607")]
    [InlineData("高雄市前金區中正四路151號", "801609")]
    // 臺北市中山區長春路：「雙 318號至 328號」104508、「雙 206之 2號至 350號」104108
    [InlineData("臺北市中山區長春路320號", "104508")]
    // 南投縣集集鎮民生路：「61號」552201、「單  31之 5號至 327號」552001
    [InlineData("南投縣集集鎮民生路61號", "552201")]
    // 南投縣埔里鎮中山路一段：「連  11號以下」545117、「單 427號以下」545017
    [InlineData("南投縣埔里鎮中山路一段1號", "545117")]
    // 桃園市龜山區復興三路：「連 348號至 669號」333611、「單 131號至 999號」333004
    [InlineData("桃園市龜山區復興三路669號", "333611")]
    // 南投縣中寮鄉永平路：「連  50號至  55號」541116、「單   5號至 297號」541016
    [InlineData("南投縣中寮鄉永平路55號", "541116")]
    public void Find_NarrowRowInsideAWideRange_WinsWhateverTheWideRangeSpells(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    // 兩列在同一個號碼交界、一邊寫「N號」一邊寫「N巷」：N號歸寫「號」的那列，N巷歸寫「巷」的那列，不論 rall1 的排列順序
    [Theory]
    // 彰化縣埔鹽鄉好金路：「連 101號以下」516020、「連 101巷以上」516019
    [InlineData("彰化縣埔鹽鄉好金路101號", "516020")]
    [InlineData("彰化縣埔鹽鄉好金路101巷1號", "516019")]
    // 新北市三重區重新路三段：「單  49號以下」241031、「單  49巷以上」241040
    [InlineData("新北市三重區重新路三段49號", "241031")]
    [InlineData("新北市三重區重新路三段49巷1號", "241040")]
    // 新北市新店區中正路：「單 249號至 263號」231031、「單 263巷至 441之   2號」231024
    [InlineData("新北市新店區中正路263號", "231031")]
    [InlineData("新北市新店區中正路263巷1號", "231024")]
    // 臺北市中正區福州街：「雙  10號以下」100508、「雙  10巷以上」100027
    [InlineData("臺北市中正區福州街10號", "100508")]
    [InlineData("臺北市中正區福州街10巷1號", "100027")]
    // 臺北市萬華區西園路二段：「雙 254巷至 320巷」108035、「雙 320之   1號至 394號」108036
    [InlineData("臺北市萬華區西園路二段320巷1號", "108035")]
    [InlineData("臺北市萬華區西園路二段320之1號", "108036")]
    // 新北市板橋區瑞安街：「單  59巷以下」220036、「單  59號以上」220039
    [InlineData("新北市板橋區瑞安街59號", "220039")]
    [InlineData("新北市板橋區瑞安街59巷1號", "220036")]
    public void Find_NumberAndLaneMeetingAtOneNumber_GoToTheRowWithTheirUnit(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    // 新北市板橋區中正路：「10號地下 1樓至 1樓」220210、「10號 2樓」220211、「10號 3樓至 4樓」220212、「10號 6樓」220207
    [InlineData("新北市板橋區中正路10號地下1樓", "220210")]
    [InlineData("新北市板橋區中正路10號2樓", "220211")]
    [InlineData("新北市板橋區中正路10號4樓", "220212")]
    [InlineData("新北市板橋區中正路10號6樓", "220207")]
    // 臺北市大同區承德路三段：「83號 1樓」103247、「單  83號以下」103045
    [InlineData("臺北市大同區承德路三段83號1樓", "103247")]
    [InlineData("臺北市大同區承德路三段83號", "103045")]
    [InlineData("臺北市大同區承德路三段83號5樓", "103045")]
    // 臺北市大安區安和路二段：「單  61號至  63號 1樓」106228、「單  63號至  65號」106421
    [InlineData("臺北市大安區安和路二段63號1樓", "106228")]
    [InlineData("臺北市大安區安和路二段63號", "106421")]
    // 新北市板橋區實踐路：「5號地下1樓」220241、「5號 1樓以上」220240；B1樓 是地下 1 樓
    [InlineData("新北市板橋區實踐路5號B1樓", "220241")]
    // 「1樓B2」是 1 樓的 B2 戶，照 1 樓的列
    [InlineData("新北市板橋區實踐路5號1樓B2", "220240")]
    [InlineData("臺北市大同區承德路三段83號1樓B2", "103247")]
    // 臺北市松山區八德路二段：「374號 2樓以上」105404、「雙 368號至 380號」105040
    [InlineData("臺北市松山區八德路二段374號1樓", "105040")]
    [InlineData("臺北市松山區八德路二段374號12樓", "105404")]
    public void Find_RowLimitedToFloors_OnlyTakesAddressesOnThoseFloors(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    // 沒寫樓層時，同一門牌限定樓層的列裡涵蓋 1 樓的那列優先，也不會跳出所在的巷改用路段的列；
    // 同一層級另有不限樓層的列時仍用它（承德路三段83號 → 103045，見上）
    [Theory]
    // 新北市三重區重新路五段：「609巷   4號至   4之  20號 1樓以上」241402、「單 497號以上」241017
    [InlineData("新北市三重區重新路五段609巷4號", "241402")]
    // 臺北市信義區忠孝東路五段：「236巷   6號 1樓」110067、「236巷   6號 2樓以上」110064
    [InlineData("臺北市信義區忠孝東路五段236巷6號", "110067")]
    // 新北市板橋區實踐路：「5號 1樓以上」220240、「5號地下1樓」220241
    [InlineData("新北市板橋區實踐路5號", "220240")]
    // 新北市三重區三和路三段：只有「83巷   9號 4樓以上」241653，不含 1 樓，照路段「單  37號至  99號」241054
    [InlineData("新北市三重區三和路三段83巷9號", "241054")]
    public void Find_NoFloorAtAFloorSplitBuilding_PrefersTheRowThatTakesTheGroundFloor(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Fact]
    public void Find_NumberWithOnlyFloorRows_StillFindsACodeWithoutAFloor()
    {
        // Act
        // 新北市板橋區中正路 10號 只有限定樓層的列，沒寫樓層時仍回傳其中一列，不變成查不到
        var result = ZipCode.Find("新北市板橋區中正路10號");

        // Assert
        Assert.IsType<ZipCodeFoundResult>(result);
    }

    [Fact]
    public void ValidateComponents_LaneCoveredByRoadRange_AgreesWithFind()
    {
        // Arrange
        // 中正區三元街：「雙 172巷以上」100053
        var address = PostalAddress.Parse("臺北市中正區三元街172巷1號");

        // Act
        var validation = address.ValidateComponents();

        // Assert
        Assert.True(validation.IsValidNumber);
        Assert.Equal("100053", validation.MatchedRule?.ZipCode);
    }

    // 有附號的巷弄（「439之17巷」）和同號的巷弄（「439巷」）是兩條巷：從 439之17號 岔出去的才是前者
    [Theory]
    // 北屯路：「439之 17巷全」406501、「單 301號至 445號」406024
    [InlineData("臺中市北屯區北屯路439之17巷1號", "406501")]
    [InlineData("臺中市北屯區北屯路439巷1號", "406024")]
    // 大慶街二段：「6之 16巷連  32號以上」402309、「全」402026
    [InlineData("臺中市南區大慶街二段6之16巷40號", "402309")]
    [InlineData("臺中市南區大慶街二段6巷40號", "402026")]
    // 安林路：「3之 22巷全」407675、「全」407007
    [InlineData("臺中市西屯區安林路3之22巷1號", "407675")]
    [InlineData("臺中市西屯區安林路3巷1號", "407007")]
    // 西屯路二段：「249之  9巷全」407422、「單  39號至 255號」407042
    [InlineData("臺中市西屯區西屯路二段249之9巷1號", "407422")]
    [InlineData("臺中市西屯區西屯路二段249巷1號", "407042")]
    // 西屯路二段：「297之  8巷   3號」407775、「單 259號以上」407043
    [InlineData("臺中市西屯區西屯路二段297之8巷3號", "407775")]
    [InlineData("臺中市西屯區西屯路二段297巷3號", "407043")]
    // 西屯路三段：「179之 12巷全」407002、「單 171號至 179號」407001
    [InlineData("臺中市西屯區西屯路三段179之12巷1號", "407002")]
    [InlineData("臺中市西屯區西屯路三段179巷1號", "407001")]
    // 西屯路三段：「150之 41巷全」407007、「雙  94號至 150之  30號」407009
    [InlineData("臺中市西屯區西屯路三段150之41巷1號", "407007")]
    [InlineData("臺中市西屯區西屯路三段150巷1號", "407009")]
    // 西屯路三段：「159之 11巷單全」407121、「159之 11巷雙全」407120
    [InlineData("臺中市西屯區西屯路三段159之11巷1號", "407121")]
    [InlineData("臺中市西屯區西屯路三段159之11巷2號", "407120")]
    // 樹孝路：「6之  1巷全」411042、「雙   6號以下」411629
    [InlineData("臺中市太平區樹孝路6之1巷1號", "411042")]
    [InlineData("臺中市太平區樹孝路6巷1號", "411629")]
    // 永和巷：「22之12弄全」406050、「連  22之  12號以下」406027
    [InlineData("臺中市北屯區永和巷22之12弄1號", "406050")]
    [InlineData("臺中市北屯區永和巷22弄1號", "406027")]
    // 五權路：「2之192巷雙   6號以下」403613
    [InlineData("臺中市西區五權路2之192巷2號", "403613")]
    // 枋坪巷：「5之 1弄全」557002
    [InlineData("南投縣竹山鎮枋坪巷5之1弄1號", "557002")]
    // 經建路：「單   5之  1巷以上」811020
    [InlineData("高雄市楠梓區經建路5之1巷1號", "811020")]
    // 五權路：「2號至   2之   2號」403010 涵蓋 2號 和它的附號，也就涵蓋 2巷；「2之192巷」是另一條巷
    [InlineData("臺中市西區五權路2巷2號", "403010")]
    // 松山路：「679號至 679之   5號」110035 涵蓋 679巷
    [InlineData("臺北市信義區松山路679巷1號", "110035")]
    [InlineData("高雄市楠梓區經建路7巷1號", "811020")]
    public void Find_SubNumberedLane_IsADifferentLaneFromTheBareOne(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Theory]
    // 枋坪巷：只有「5之 1弄」；「連   5之   5號至  26號」從 5之5號 起，5弄 在它之前
    [InlineData("南投縣竹山鎮枋坪巷5弄1號")]
    // 經建路：「單   5之  1巷以上」從 5之1巷 起，5巷 在它之前
    [InlineData("高雄市楠梓區經建路5巷1號")]
    public void Find_BareLaneWithOnlyASubNumberedRow_IsNotFound(string address)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.IsType<ZipCodeNotFoundResult>(result);
    }

    [Fact]
    public void Parse_SubNumberedLane_KeepsTheSubNumber()
    {
        // Act
        var address = PostalAddress.Parse("臺中市西屯區西屯路二段297之8巷12弄10號");

        // Assert
        Assert.Equal("297之8巷", address.Lane);
        Assert.Equal(297, address.LaneNumber);
        Assert.Equal("12弄", address.Alley);
        Assert.Equal("臺中市西屯區西屯路二段297之8巷12弄10號", address.ToAddressString());
        Assert.Equal("No. 10, Aly. 12, Ln. 297-8, Sec. 2, Xitun Rd., Xitun Dist., Taichung City", address.ToEnglish());
    }

    // 範圍寫到「N之k號」、旁邊另列「N號」：N之1 到 N之k 屬於範圍，N號 和其他附號屬於「N號」
    [Theory]
    // 館南：「連 239號至 261之   2號」363006、「 261號」363201
    [InlineData("苗栗縣公館鄉館南261之1號", "363006")]
    [InlineData("苗栗縣公館鄉館南261之2號", "363006")]
    [InlineData("苗栗縣公館鄉館南261號", "363201")]
    [InlineData("苗栗縣公館鄉館南261之3號", "363201")]
    // 豐原區中山路：「單   3號至 231之   1號」420007、「 231號」420401
    [InlineData("臺中市豐原區中山路231之1號", "420007")]
    [InlineData("臺中市豐原區中山路231號", "420401")]
    [InlineData("臺中市豐原區中山路231之2號", "420401")]
    // 曾子路：「單 467號至 525之   2號」813025、「 525號」813270
    [InlineData("高雄市左營區曾子路525之1號", "813025")]
    [InlineData("高雄市左營區曾子路525之2號", "813025")]
    [InlineData("高雄市左營區曾子路525號", "813270")]
    [InlineData("高雄市左營區曾子路525之3號", "813270")]
    public void Find_RangeEndingAtASubNumberOfAPointRow_SplitsThatNumber(string address, string expected)
    {
        // Act
        var result = ZipCode.Find(address);

        // Assert
        Assert.Equal(expected, result.ShouldBeFound().ZipCode);
    }

    [Fact]
    public void GetDeliveryRules_RangeSplitAtASubNumber_ListsTheRangeOnce()
    {
        // Act（館南：「連 239號至 261之   2號」另補了 261之1 到 261之2 的附號段）
        var rules = ZipCode.GetDeliveryRules("苗栗縣公館鄉館南");

        // Assert
        Assert.Single(rules, r => (r.ZipCode == "363006") && r.Rule.RawRule.Contains("261之"));
    }
}
