namespace TaiwanUtilities.UnitTests;

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using TaiwanUtilities;

using Xunit;

// 網站 site/content 各頁範例裡用註解寫出的結果，必須與實際行為一致
[Trait("Category", "Unit")]
public sealed class SiteSampleTests
{
    // site/content/index.md
    [Fact]
    public void HomePage_Samples_MatchDocumentedResults()
    {
        // Arrange
        RocDateTime date = new DateTime(2025, 10, 24);

        // Act
        var result = ZipCode.Find("台北市信義區市府路1號");
        var valid = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675");
        var text = date.ToString("D");

        // Assert
        var found = Assert.IsType<ZipCodeFoundResult>(result);
        Assert.Equal("110204", found.ZipCode);
        Assert.True(valid);
        Assert.Equal("114年10月24日", text);
    }

    // site/content/faq.md
    [Fact]
    public void FaqPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var input = "臺北市信義區市府";

        // Act
        var result = ZipCode.Find(input);
        var check = ZipCode.ValidateAddress(input);
        var suggestions = ZipCode.GetSuggestions(input, maxResults: 5);

        // Assert
        Assert.IsType<ZipCodeNotFoundResult>(result);
        Assert.Equal(PostalValidationFailureReason.RoadNotFound, check.FailureReason);
        Assert.Equal("臺北市信義區市府路", suggestions[0].AddressText);
        Assert.Equal("110204", suggestions[0].ZipCode);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", ZipCode.DataVersion.Version);

        // 註解寫的是西元年，不是民國年
        Assert.InRange(RocHolidayDataSet.EmbeddedMaxYear, 2026, 2100);
    }

    // site/content/zipcode.md
    [Fact]
    public void ZipCodePage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var cityHall = "台北市信義區市府路1號";
        var outOfRangeAddress = "臺北市信義區富陽街200號";
        var roadOnlyAddress = "臺北市信義區市府路";
        var noDistrictAddress = "臺北市忠孝東路一段1號";

        // Act
        var result = ZipCode.Find(cityHall);
        var messy = ZipCode.Find("臺北市, 信義區 市府路１號");
        var odd = ZipCode.Find("臺北市信義區富陽街1號");
        var even = ZipCode.Find("臺北市信義區富陽街2號");
        var outOfRange = ZipCode.Find(outOfRangeAddress);
        var otherDistrict = ZipCode.Find("臺北市大安區富陽街200號");
        var firstFloor = ZipCode.Find("臺北市大同區承德路三段83號1樓");
        var fifthFloor = ZipCode.Find("臺北市大同區承德路三段83號5樓");
        var noFloor = ZipCode.Find("臺北市大同區承德路三段83號");
        var legacy = ZipCode.Find("台北縣板橋市文化路一段1號");
        var current = ZipCode.Find("新北市板橋區文化路一段1號");
        var ok = ZipCode.ValidateAddress(cityHall);
        var bad = ZipCode.ValidateAddress(outOfRangeAddress);
        var suggestions = ZipCode.GetSuggestions("台北市中正區中", maxResults: 5);
        var version = ZipCode.DataVersion;
        var roadOnly = ZipCode.Find(roadOnlyAddress);
        var roadOnlyCheck = ZipCode.ValidateAddress(roadOnlyAddress);
        var noDistrict = ZipCode.Find(noDistrictAddress);
        var noDistrictCheck = ZipCode.ValidateAddress(noDistrictAddress);
        var streetSuggestions = ZipCode.GetSuggestions("台北市信義區富陽");
        var withoutCity = ZipCode.GetSuggestions("信義區市府");
        var unknownRoad = ZipCode.ValidateAddress("臺北市信義區不存在路1號");
        var writtenPostcode = ZipCode.ValidateAddress("242新北市新莊區五工路1號");
        var fiveDigitPostcode = ZipCode.Find("11008臺北市信義區市府路1號");

        // Assert
        var found = Assert.IsType<ZipCodeFoundResult>(result);
        Assert.Equal("110204", found.ZipCode);
        Assert.Equal("110", found.ZipCode3);
        Assert.Equal("臺北市信義區市府路1號", found.NormalizedAddress);
        Assert.Equal("110204", Assert.IsType<ZipCodeFoundResult>(messy).ZipCode);
        var oddFound = Assert.IsType<ZipCodeFoundResult>(odd);
        Assert.Equal("110004", oddFound.ZipCode);
        Assert.Equal("110003", Assert.IsType<ZipCodeFoundResult>(even).ZipCode);
        Assert.IsType<ZipCodeNotFoundResult>(outOfRange);
        Assert.IsType<ZipCodeFoundResult>(otherDistrict);
        Assert.Equal("103247", Assert.IsType<ZipCodeFoundResult>(firstFloor).ZipCode);
        Assert.Equal("103045", Assert.IsType<ZipCodeFoundResult>(fifthFloor).ZipCode);
        Assert.Equal("103045", Assert.IsType<ZipCodeFoundResult>(noFloor).ZipCode);
        Assert.Equal(Assert.IsType<ZipCodeFoundResult>(current).ZipCode, Assert.IsType<ZipCodeFoundResult>(legacy).ZipCode);
        Assert.True(ok.IsValid);
        Assert.Equal("110204", ok.ZipCode);
        Assert.False(bad.IsValid);
        Assert.Equal(PostalValidationFailureReason.NumberOutOfRange, bad.FailureReason);
        Assert.Equal("門牌號碼不在任何投遞規則範圍內", bad.Messages[0]);
        Assert.Equal("臺北市中正區中山北路一段", suggestions[0].AddressText);
        Assert.Equal("100009", suggestions[0].ZipCode);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", version.Version);
        Assert.True(version.RecordCount > 0);

        // 屬性表：Department 是大宗收件單位，一般門牌是 null
        Assert.Equal("台北市政府", found.Department);
        Assert.Null(oddFound.Department);

        // 「要注意」：只寫到路名也查得到，但驗證會指出缺門牌
        Assert.IsType<ZipCodeNotFoundResult>(roadOnly);
        Assert.Equal("817001", Assert.IsType<ZipCodeFoundResult>(ZipCode.Find("高雄市旗津區東沙")).ZipCode);
        Assert.Equal(PostalValidationFailureReason.NumberRuleMismatch, roadOnlyCheck.FailureReason);
        Assert.IsType<ZipCodeNotFoundResult>(noDistrict);
        Assert.Equal(PostalValidationFailureReason.RoadNotFound, noDistrictCheck.FailureReason);
        Assert.Equal("臺北市信義區富陽街", streetSuggestions[0].AddressText);
        Assert.Equal("110004", streetSuggestions[0].ZipCode);
        Assert.Empty(withoutCity);
        Assert.Empty(unknownRoad.Suggestions);

        // 「要注意」：開頭寫的郵遞區號不採用，不一致時驗證多一則訊息；3+2 五碼不處理
        Assert.True(writtenPostcode.IsValid);
        Assert.Equal("248016", writtenPostcode.ZipCode);
        Assert.Equal("地址開頭的郵遞區號 242 和查到的 248016 不一致", writtenPostcode.Messages[1]);
        Assert.IsType<ZipCodeNotFoundResult>(fiveDigitPostcode);
    }

    // site/content/address.md
    [Fact]
    public void AddressPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var input = "Hello World";
        var messyText = "台北市，信義區，市府路１號";
        var marsText = "火星市某區某路1號";
        var roadOnlyText = "臺北市信義區市府路";

        // Act
        var address = PostalAddress.Parse("台北市信義區市府路1號5樓之3");
        var full = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號地下1樓之3");
        var fullNumber = full.GetFullNumber();
        var messy = PostalAddress.Parse(messyText);
        var section = PostalAddress.Parse("臺北市中正區忠孝東路1段1號");
        var floorShorthand = PostalAddress.Parse("臺北市大同區承德路三段83號B1F");
        var leadingPostcode = PostalAddress.Parse("110 臺北市信義區市府路1號");
        var wholeChineseNumber = PostalAddress.Parse("臺北市中正區重慶南路一段一百二十二之一號");
        var twentyTwo = PostalAddress.Parse("臺北市中正區重慶南路一段廿二號");
        var chineseNumber = PostalAddress.Parse("臺北市信義區市府路一號");
        var legacy = PostalAddress.Parse("臺北縣板橋市文化路一段1號");
        var typo = PostalAddress.Parse("臺中市霧峰區復與二段1號");
        var village = PostalAddress.Parse("臺東縣臺東市豊里里上海街1號");
        var parsed = PostalAddress.TryParse(input, out var none);
        var parseFailure = Record.Exception(() => PostalAddress.Parse(input));
        var mars = PostalAddress.Parse(marsText);
        var components = mars.ValidateComponents();
        var check = ZipCode.ValidateAddress(marsText);
        var noNumber = PostalAddress.Parse(roadOnlyText).ValidateComponents();
        var strict = ZipCode.ValidateAddress(roadOnlyText);
        var generated = new PostalAddressGenerator(seed: 42).Generate(100);
        var again = new PostalAddressGenerator(seed: 42).Generate(100);
        var generatedAddresses = generated.Select(a => a.FullAddress).ToList();
        var againAddresses = again.Select(a => a.FullAddress).ToList();
        var generatedValid = generated.Select(a => a.Validate()).ToList();
        var firstGeneratedText = generated[0].ToString();
        var districtNotFound = ZipCode.ValidateAddress("臺北市不存在區市府路1號");
        var roadNotFound = ZipCode.ValidateAddress("臺北市信義區不存在路1號");
        var numberOutOfRange = ZipCode.ValidateAddress("臺北市信義區富陽街200號");
        var numberMissing = ZipCode.ValidateAddress("臺北市信義區富陽街");
        var noCity = ZipCode.ValidateAddress("市府路1號");
        var empty = ZipCode.ValidateAddress(string.Empty);
        var withNeighborhood = PostalAddress.Parse("新北市板橋區留侯里3鄰文化路一段1號");
        var namedLane = PostalAddress.Parse("南投縣南投市中興路中一巷3號");
        var subAlley = PostalAddress.Parse("桃園市中壢區龍岡路三段243巷53弄48衖15號");
        var subNumbers = PostalAddress.Parse("台中市中區平等街150之1之1之1號");
        var temporary = PostalAddress.Parse("臺北市信義區市府路臨1號");
        var room = PostalAddress.Parse("臺北市信義區市府路1號5樓502室");
        var locality = PostalAddress.Parse("高雄市阿蓮區再興23號");
        var messyAddressString = messy.ToAddressString();
        var messyToString = messy.ToString();
        var built = new PostalAddress { City = "臺北市", District = "信義區", Road = "市府路", Number = 5 };
        var builtText = built.ToAddressString();
        var json = JsonSerializer.Serialize(messy);
        var jsonText = JsonSerializer.Deserialize<string>(json);
        var fromJson = JsonSerializer.Deserialize<PostalAddress>("\"臺北市信義區市府路1號\"");
        var toufen = PostalAddress.Parse("苗栗縣頭份鎮中央路1號");
        var taoyuan = PostalAddress.Parse("桃園縣中壢市中正路1號");
        var taichung = PostalAddress.Parse("台中縣豐原市中正路1號");
        var tainan = PostalAddress.Parse("臺南縣新營市中正路1號");
        var kaohsiung = PostalAddress.Parse("高雄縣鳳山市光復路一段1號");
        var unknownVillage = PostalAddress.Parse("臺北市文山區火星里5號");
        var typoZip = ZipCode.Find("臺中市霧峰區復與二段1號");
        var qianzhen = PostalAddress.Parse("高雄市前鎮區中山二路1號");
        var xinshi = PostalAddress.Parse("臺南市新市區中興街1號");
        var edited = PostalAddress.Parse("臺北市信義區市府路1號");
        edited.Number = 5;
        var editedText = edited.ToString();
        var editedEnglish = edited.ToEnglish();

        // Assert
        Assert.Equal("臺北市", address.City);
        Assert.Equal("信義區", address.District);
        Assert.Equal("市府路", address.Road);
        Assert.Equal(1, address.Number);
        Assert.Equal("5樓", address.Floor);
        Assert.Equal(3, address.SubFloor);
        Assert.Equal("臺北市信義區市府路1號5樓之3", address.NormalizedAddress);

        Assert.Equal("三段", full.Section);
        Assert.Equal("217巷", full.Lane);
        Assert.Equal(217, full.LaneNumber);
        Assert.Equal("3弄", full.Alley);
        Assert.Equal(3, full.AlleyNumber);
        Assert.Equal(1, full.Number);
        Assert.Equal([2], full.SubNumbers!);
        Assert.Equal("1之2號", fullNumber);
        Assert.True(full.IsBasement);
        Assert.Equal("地下1樓", full.Floor);
        Assert.Equal(3, full.SubFloor);

        Assert.Equal("臺北市信義區市府路1號", messy.NormalizedAddress);
        Assert.Equal(messyText, messy.RawAddress);
        Assert.Equal("一段", section.Section);
        Assert.Equal(1, chineseNumber.Number);
        Assert.Equal("臺北市", leadingPostcode.City);
        Assert.Equal("地下1樓", floorShorthand.Floor);
        Assert.True(floorShorthand.IsBasement);
        Assert.Equal("122之1號", wholeChineseNumber.GetFullNumber());
        Assert.Equal(22, twentyTwo.Number);
        Assert.Equal("新北市", legacy.City);
        Assert.Equal("板橋區", legacy.District);
        Assert.Equal("復興路", typo.Road);
        Assert.Equal("二段", typo.Section);
        Assert.Equal("豐里里", village.Village);

        Assert.False(parsed);
        Assert.Null(none);
        Assert.IsType<FormatException>(parseFailure);

        Assert.Equal("火星市", mars.City);
        Assert.False(components.IsValidCity);
        Assert.False(components.IsValid);
        Assert.Equal(PostalValidationFailureReason.AddressNotFound, check.FailureReason);
        Assert.True(noNumber.IsValid);
        Assert.Equal(PostalValidationFailureReason.NumberRuleMismatch, strict.FailureReason);

        Assert.Equal(100, generated.Count);
        Assert.Equal(generatedAddresses, againAddresses);
        Assert.All(generatedValid, Assert.True);
        Assert.Equal($"{generated[0].FullAddress} ({generated[0].ZipCode})", firstGeneratedText);

        // 失敗原因對照表的例子
        Assert.Equal(PostalValidationFailureReason.DistrictNotFound, districtNotFound.FailureReason);
        Assert.Equal(PostalValidationFailureReason.RoadNotFound, roadNotFound.FailureReason);
        Assert.Equal(PostalValidationFailureReason.NumberOutOfRange, numberOutOfRange.FailureReason);
        Assert.Equal(PostalValidationFailureReason.NumberRuleMismatch, numberMissing.FailureReason);
        Assert.Equal(PostalValidationFailureReason.InvalidFormat, noCity.FailureReason);
        Assert.Equal(PostalValidationFailureReason.InvalidFormat, empty.FailureReason);

        // 欄位表的例子
        Assert.Equal("留侯里", withNeighborhood.Village);
        Assert.Equal("3鄰", withNeighborhood.Neighborhood);
        Assert.Equal("中一巷", namedLane.Lane);
        Assert.Null(namedLane.LaneNumber);
        Assert.Equal("48衖", subAlley.SubAlley);
        Assert.Equal([1, 1, 1], subNumbers.SubNumbers!);
        Assert.True(temporary.IsTemporary);
        Assert.Equal("502室", room.Room);
        Assert.Equal("再興", locality.Locality);
        Assert.Equal(messy.NormalizedAddress, messyAddressString);
        Assert.Equal(messyAddressString, messyToString);
        Assert.Equal("臺北市信義區市府路5號", builtText);
        Assert.Equal(messy.NormalizedAddress, jsonText);
        Assert.Equal("市府路", fromJson!.Road);

        // 「要注意」：改了欄位，ToString() 仍是解析時的地址，ToEnglish() 讀目前的欄位
        Assert.Equal("臺北市信義區市府路1號", editedText);
        Assert.Equal("No. 5, Shifu Rd., Xinyi Dist., Taipei City", editedEnglish);

        // 正規化段落的清單
        Assert.Equal("頭份市", toufen.District);
        Assert.Equal("桃園市", taoyuan.City);
        Assert.Equal("臺中市", taichung.City);
        Assert.Equal("臺南市", tainan.City);
        Assert.Equal("高雄市", kaohsiung.City);
        Assert.Equal("火星里", unknownVillage.Village);
        Assert.IsType<ZipCodeFoundResult>(typoZip);

        // 「跟其他做法比較」：行政區名稱裡含「鎮」「市」也切得對
        Assert.Equal("前鎮區", qianzhen.District);
        Assert.Equal("新市區", xinshi.District);
    }

    // site/content/address-english.md
    [Fact]
    public void AddressEnglishPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var text = "臺北市中正區忠孝東路一段1號5樓";

        // Act
        var english = PostalAddress.Parse(text).ToEnglish();
        var laneAlley = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號5樓之3").ToEnglish();
        var legacy = PostalAddress.Parse("台北縣板橋市文化路一段1號").ToEnglish();
        var typo = PostalAddress.Parse("臺北市信義區嘉與街1號").ToEnglish();
        var village = PostalAddress.Parse("臺北市文山區木柵里10鄰5號").ToEnglish();
        var place = PostalAddress.Parse("高雄市阿蓮區再興23號").ToEnglish();
        var noDistrict = PostalAddress.Parse("臺北市忠孝東路一段1號").ToEnglish();
        var unknownRoad = PostalAddress.Parse("臺北市信義區不存在路1號").ToEnglish();
        var unknownRoadInVillage = PostalAddress.Parse("臺北市文山區木柵里不存在路5號").ToEnglish();
        var unknownVillage = PostalAddress.Parse("臺北市文山區火星里5號").ToEnglish();
        var found = ZipCode.Find(text);
        var basement = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號地下1樓之3").ToEnglish();
        var subAlley = PostalAddress.Parse("桃園市中壢區龍岡路三段243巷53弄48衖15號").ToEnglish();
        var room = PostalAddress.Parse("臺北市信義區市府路1號5樓502室").ToEnglish();
        var neighborhood = PostalAddress.Parse("新北市板橋區留侯里3鄰文化路一段1號5樓之3").ToEnglish();
        var temporary = PostalAddress.Parse("臺北市信義區市府路臨1號").ToEnglish();
        var outOfRange = PostalAddress.Parse("臺北市信義區富陽街200號").ToEnglish();

        // Assert
        Assert.Equal("5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City", english);
        Assert.Equal("5F.-3, No. 1-2, Aly. 3, Ln. 217, Sec. 3, Zhongxiao E. Rd., Da'an Dist., Taipei City", laneAlley);
        Assert.Equal("No. 1, Sec. 1, Wenhua Rd., Banqiao Dist., New Taipei City", legacy);
        Assert.Equal("No. 1, Jiaxing St., Xinyi Dist., Taipei City", typo);
        Assert.Equal("No. 5, Neighborhood 10, Muzha Vil., Wenshan Dist., Taipei City", village);
        Assert.Equal("No. 23, Zaixing, Alian Dist., Kaohsiung City", place);
        Assert.Null(noDistrict);
        Assert.Null(unknownRoad);
        Assert.Null(unknownRoadInVillage);
        Assert.Null(unknownVillage);
        Assert.Equal(
            "5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City 100231",
            $"{english} {Assert.IsType<ZipCodeFoundResult>(found).ZipCode}");

        // 「格式」：室、衖與地下樓層
        Assert.Equal("Rm. 502, 5F., No. 1, Shifu Rd., Xinyi Dist., Taipei City", room);
        Assert.Equal("No. 15, Sub-Alley 48, Aly. 53, Ln. 243, Sec. 3, Longgang Rd., Zhongli Dist., Taoyuan City", subAlley);
        Assert.Equal("B1F.-3, No. 1-2, Aly. 3, Ln. 217, Sec. 3, Zhongxiao E. Rd., Da'an Dist., Taipei City", basement);

        // 「要注意」：有路名時省略鄰、不標出臨時門牌，以及不檢查門牌
        Assert.Equal("5F.-3, No. 1, Sec. 1, Wenhua Rd., Banqiao Dist., New Taipei City", neighborhood);
        Assert.Equal("No. 1, Shifu Rd., Xinyi Dist., Taipei City", temporary);
        Assert.Equal("No. 200, Fuyang St., Xinyi Dist., Taipei City", outOfRange);
    }

    // site/content/identifiers.md
    [Fact]
    public void IdentifiersPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var nationalIdText = "Y190290172";
        var businessNumberText = "12345675";
        var certificateText = "AB12345678901234";
        var oldResidentText = "AA00000009";
        var fullWidthText = "Y19029017２";

        // Act
        var nationalId = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(nationalIdText);
        var businessNumber = TaiwanIdentifiers.UnifiedBusinessNumber.Validate(businessNumberText);
        var certificate = TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate(certificateText);
        var barcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/2134567");
        var donateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("2134567");
        var withSpace = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(" " + nationalIdText);
        var withNewline = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(nationalIdText + "\n");
        var fullWidth = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(fullWidthText);
        var normalized = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(fullWidthText.Normalize(NormalizationForm.FormKC));
        var fromNull = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(null);
        var fromEmpty = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(string.Empty);
        var fromBlank = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("   ");
        var lowercaseId = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("y190290172");
        var lowercaseCertificate = TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("ab12345678901234");
        var lowercaseBarcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/ab12345");
        var shortCertificate = TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AB1234567890123");
        var digitFirstCertificate = TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("A112345678901234");
        var fakeId = TaiwanIdentifiers.NationalIdentificationCardNumber.Generate();
        var fakeIdValid = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(fakeId);
        var first = TaiwanIdentifiers.UnifiedBusinessNumber.Generate(new Random(42));
        var again = TaiwanIdentifiers.UnifiedBusinessNumber.Generate(new Random(42));
        var validators = new Dictionary<string, TaiwanIdentifier>
        {
            ["nationalId"] = TaiwanIdentifiers.NationalIdentificationCardNumber,
            ["businessNumber"] = TaiwanIdentifiers.UnifiedBusinessNumber,
        };
        var byField = validators["businessNumber"].Validate(businessNumberText);
        var oldResidentViaBase = validators["nationalId"].Validate(oldResidentText);
        var oldResidentWithRule = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(oldResidentText, applyOldRules: true);

        // Assert
        Assert.True(nationalId);
        Assert.True(businessNumber);
        Assert.True(certificate);
        Assert.True(barcode);
        Assert.True(donateCode);

        // 驗證會檢查什麼
        Assert.False(withSpace);
        Assert.False(withNewline);
        Assert.False(fullWidth);
        Assert.True(normalized);
        Assert.False(fromNull);
        Assert.False(fromEmpty);
        Assert.False(fromBlank);
        Assert.False(lowercaseId);
        Assert.True(lowercaseCertificate);
        Assert.True(lowercaseBarcode);

        // 自然人憑證號碼
        Assert.False(shortCertificate);
        Assert.False(digitFirstCertificate);

        // 產生測試用的號碼
        Assert.True(fakeIdValid);
        Assert.Equal(first, again);

        // 共用的基底型別，以及透過基底型別只能用預設規則
        Assert.True(byField);
        Assert.False(oldResidentViaBase);
        Assert.True(oldResidentWithRule);
    }

    // site/content/national-id.md
    [Fact]
    public void NationalIdPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var nationalIdText = "Y190290172";
        var wrongCheckText = "Y190290173";
        var newResidentText = "A800000014";
        var oldResidentText = "AA00000009";
        var lowercaseText = "y190290172";
        var formatOnlyPattern = "^[A-Z][12][0-9]{8}$";

        // Act
        var valid = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(nationalIdText);
        var resident = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(newResidentText);
        var wrongCheck = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(wrongCheckText);
        var lowercase = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(lowercaseText);
        var secondDigitThree = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A300000005");
        var oldFormat = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(oldResidentText);
        var oldAccepted = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(oldResidentText, applyOldRules: true);
        var idWithOldRules = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(nationalIdText, applyOldRules: true);
        var residentWithOldRules = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(newResidentText, applyOldRules: true);
        var upper = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(lowercaseText.ToUpperInvariant());
        var fake = TaiwanIdentifiers.NationalIdentificationCardNumber.Generate();
        var fakeValid = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate(fake);
        var regexWrongCheck = Regex.IsMatch(wrongCheckText, formatOnlyPattern);
        var regexResident = Regex.IsMatch(newResidentText, formatOnlyPattern);

        // Assert
        Assert.True(valid);
        Assert.True(resident);
        Assert.False(wrongCheck);
        Assert.False(lowercase);
        Assert.False(secondDigitThree);
        Assert.False(oldFormat);
        Assert.True(oldAccepted);
        Assert.True(idWithOldRules);
        Assert.True(residentWithOldRules);

        // 「要注意」：先轉大寫；Generate() 只產生第 2 碼 1 或 2 的身分證字號
        Assert.True(upper);
        Assert.True(fakeValid);
        Assert.Matches(formatOnlyPattern, fake);

        // 「跟其他做法比較」：只用正規表示式，檢查碼錯也通過，居留證號反而不通過
        Assert.True(regexWrongCheck);
        Assert.False(regexResident);
    }

    // site/content/business-number.md
    [Fact]
    public void BusinessNumberPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var validText = "12345675";
        var newOnlyText = "00000011";
        var formatOnlyPattern = @"^\d{8}$";

        // Act
        var valid = TaiwanIdentifiers.UnifiedBusinessNumber.Validate(validText);
        var newOnly = TaiwanIdentifiers.UnifiedBusinessNumber.Validate(newOnlyText);
        var tooShort = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("1234567");
        var newOnlyWithOldRule = TaiwanIdentifiers.UnifiedBusinessNumber.Validate(newOnlyText, applyOldRules: true);
        var validWithOldRule = TaiwanIdentifiers.UnifiedBusinessNumber.Validate(validText, applyOldRules: true);
        var leadingZerosLost = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("11");
        var fake = TaiwanIdentifiers.UnifiedBusinessNumber.Generate();
        var fakeWithOldRule = TaiwanIdentifiers.UnifiedBusinessNumber.Validate(fake, applyOldRules: true);
        var arbitrary = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345678");
        var regexArbitrary = Regex.IsMatch("12345678", formatOnlyPattern);
        var regexFullWidth = Regex.IsMatch("１２３４５６７５", formatOnlyPattern);
        var fullWidth = TaiwanIdentifiers.UnifiedBusinessNumber.Validate("１２３４５６７５");

        // Assert
        Assert.True(valid);
        Assert.True(newOnly);
        Assert.False(tooShort);
        Assert.False(newOnlyWithOldRule);
        Assert.True(validWithOldRule);

        // 「要注意」：存成整數會丟掉開頭的 0
        Assert.False(leadingZerosLost);

        // Generate() 產生的號碼新舊規則都能通過
        Assert.True(fakeWithOldRule);

        // 「跟其他做法比較」：只用正規表示式
        Assert.False(arbitrary);
        Assert.True(regexArbitrary);
        Assert.True(regexFullWidth);
        Assert.False(fullWidth);
    }

    // site/content/einvoice.md
    [Fact]
    public void EinvoicePage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var barcodeText = "/2134567";
        var donateCodeText = "2134567";
        var lowercaseBarcodeText = "/ab12345";
        var formatOnlyPattern = "^/[0-9A-Z.+-]{7}$";

        // Act
        var barcode = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate(barcodeText);
        var donateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate(donateCodeText);
        var symbols = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/AB.-+12");
        var lowercase = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate(lowercaseBarcodeText);
        var noSlash = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate(donateCodeText);
        var barcodeTooLong = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/ABCD1234");
        var badSymbol = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/ABCD$12");
        var shortest = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("123");
        var donateTooShort = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("00");
        var donateTooLong = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("12345678");
        var letters = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("ab3456");
        var barcodeAsDonateCode = TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate(barcodeText);
        var stored = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate(lowercaseBarcodeText.ToUpperInvariant());
        var regexNewline = Regex.IsMatch(barcodeText + "\n", formatOnlyPattern);
        var newline = TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate(barcodeText + "\n");

        // Assert
        Assert.True(barcode);
        Assert.True(donateCode);

        // 手機條碼的格式
        Assert.True(symbols);
        Assert.True(lowercase);
        Assert.False(noSlash);
        Assert.False(barcodeTooLong);
        Assert.False(badSymbol);

        // 捐贈碼的格式
        Assert.True(shortest);
        Assert.False(donateTooShort);
        Assert.False(donateTooLong);
        Assert.False(letters);

        // 「要注意」：開頭的 / 分辨兩種號碼；存檔前統一成大寫
        Assert.False(barcodeAsDonateCode);
        Assert.True(stored);

        // 「跟其他做法比較」：.NET 的 $ 允許結尾多一個換行
        Assert.True(regexNewline);
        Assert.False(newline);
    }

    // site/content/roc-date.md
    [Fact]
    public void RocDatePage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var gregorianDate = new DateTime(2025, 10, 24);
        var earlyDate = new DateTime(1908, 6, 9);
        var lastDayBeforeEra = new DateTime(1911, 12, 31);
        var leapDay = new DateTime(2024, 2, 29);
        var utcEvening = new DateTime(2025, 10, 24, 20, 0, 0, DateTimeKind.Utc);
        var wallClockEvening = new DateTime(2025, 10, 24, 20, 0, 0);
        var expectedAfternoon = new DateTime(2025, 10, 24, 14, 30, 0);
        var expectedPaddedDate = new DateTime(2010, 1, 1);
        var expectedOffset = new DateTimeOffset(2025, 10, 24, 20, 0, 0, TimeSpan.FromHours(8));
        var expectedFormats = new Dictionary<string, string>
        {
            ["d"] = "112/03/05",
            ["D"] = "112年3月5日",
            ["t"] = "14:30:45",
            ["T"] = "14時30分45秒",
            ["f"] = "112/03/05 14:30:45",
            ["F"] = "112年3月5日14時30分45秒",
            ["g"] = "112/03/05 14:30:45",
            ["G"] = "112年3月5日 14時30分45秒",
            ["m"] = "112/03",
            ["M"] = "112年03月",
            ["民國日期"] = "民國一百一十二年三月五日",
            ["日期"] = "一百一十二年三月五日",
            ["時間"] = "十四時三十分四十五秒",
            ["民國年"] = "民國一百一十二年",
            ["年"] = "一百一十二年",
            ["月"] = "三月",
            ["日"] = "五日",
            ["時"] = "十四時",
            ["分"] = "三十分",
            ["秒"] = "四十五秒",
            ["yyy"] = "112",
            ["MM"] = "03",
            ["dd"] = "05",
            ["HH"] = "14",
            ["mm"] = "30",
            ["ss"] = "45",
            ["yyy/MM/dd"] = "112/03/05",
        };
        string[] expectedConstants =
        [
            "d", "D", "t", "T", "f", "F", "g", "G", "m", "M",
            "民國日期", "日期", "時間", "民國年", "年", "月", "日", "時", "分", "秒",
        ];

        // Act
        RocDateTime date = gregorianDate;
        var year = date.Year;
        var text = date.ToString("D");
        DateTime gregorian = date;
        RocDateTime early = earlyDate;
        var earlyYear = early.Year;
        var earlyText = early.ToString("D");
        var shortGeneral = date.ToString("g");
        var defaultText = date.ToString();
        var eraDate = date.ToString("民國日期");

        // 民國年怎麼換算
        RocDateTime lastYearBeforeEra = lastDayBeforeEra;
        var lastYear = lastYearBeforeEra.Year;
        var built = new RocDateTime(-4, 6, 9);
        DateTime builtGregorian = built;
        var builtShort = built.ToString("d");
        var builtChinese = built.ToString("民國日期");
        var yearZero = Record.Exception(() => new RocDateTime(0, 1, 1));
        var minText = RocDateTime.MinValue.ToString("D");
        var maxText = RocDateTime.MaxValue.ToString("D");

        // 解析
        DateTime slash = RocDateTime.Parse("114/10/24");
        DateTime full = RocDateTime.Parse("民國114年10月24日");
        DateTime chinese = RocDateTime.Parse("民國一百一十四年十月二十四日");
        DateTime beforeEra = RocDateTime.Parse("民前4年6月9日");
        DateTime withTime = RocDateTime.Parse("114/10/24 14:30");
        DateTime compact = RocDateTime.Parse("1141024");
        DateTime compactWithZero = RocDateTime.Parse("0990101");
        DateTime dashed = RocDateTime.Parse("114-10-24");
        DateTime fullWidthDigits = RocDateTime.Parse("１１４年１０月２４日");
        DateTime withSpaces = RocDateTime.Parse("114 年 10 月 24 日");
        var notLeapYear = RocDateTime.TryParse("88/02/29", out _);

        // 格式字串
        var sample = new RocDateTime(112, 3, 5, 14, 30, 45);
        var formatted = expectedFormats.Keys.ToDictionary(format => format, format => sample.ToString(format));
        string[] constants =
        [
            RocDateTimeFormats.ShortDate, RocDateTimeFormats.LongDate, RocDateTimeFormats.ShortTime, RocDateTimeFormats.LongTime,
            RocDateTimeFormats.ShortFull, RocDateTimeFormats.LongFull, RocDateTimeFormats.ShortGeneral, RocDateTimeFormats.LongGeneral,
            RocDateTimeFormats.ShortYearMonth, RocDateTimeFormats.LongYearMonth, RocDateTimeFormats.EraDate, RocDateTimeFormats.Date,
            RocDateTimeFormats.Time, RocDateTimeFormats.EraYear, RocDateTimeFormats.Year, RocDateTimeFormats.Month,
            RocDateTimeFormats.Day, RocDateTimeFormats.Hour, RocDateTimeFormats.Minute, RocDateTimeFormats.Second,
        ];
        var sampleDefault = sample.ToString();

        // 照固定的格式解析
        DateTime exactSlash = RocDateTime.ParseExact("114/10/24", "yyy/MM/dd");
        DateTime exactCompact = RocDateTime.ParseExact("1141024", "yyyMMdd");
        DateTime exactWithTime = RocDateTime.ParseExact("114/10/24 14:30:00", "f");
        DateTime exactChinese = RocDateTime.ParseExact("民國一百一十四年十月二十四日", "民國日期");
        DateTime exactMonth = RocDateTime.ParseExact("114/10", "m");
        DateTime exactEither = RocDateTime.ParseExact("1141024", "yyy/MM/dd", "yyyMMdd");
        var exactUnpadded = RocDateTime.TryParseExact("114/1/24", "yyy/MM/dd", out _);
        var exactPaddedYear = RocDateTime.ParseExact("099/12/01", "yyy/MM/dd");
        var exactTwoDigitYear = RocDateTime.ParseExact("99/12/01", "yyy/MM/dd");
        var exactBeforeEra = RocDateTime.ParseExact("^4/06/09", "d");
        var exactBeforeEraLong = RocDateTime.ParseExact("民前4年6月9日", "D");
        var exactRedundantChinese = RocDateTime.TryParseExact("一一四年", "年", out _);
        var exactZero = RocDateTime.ParseExact("一百一十四年十月二十四日〇時〇分〇秒", "日期時間");
        var exactLongGeneralDateOnly = RocDateTime.ParseExact("114年10月24日", "G");
        var exactLongGeneralWithTime = RocDateTime.ParseExact("114年10月24日 14時30分0秒", "G");
        var exactWhitespace = RocDateTime.TryParseExact("114/10/24  14:30:00", "f", out _);
        var exactNoYear = Record.Exception(() => RocDateTime.ParseExact("10/24", "MM/dd"));
        var exactLongDate = RocDateTime.ParseExact("114年10月24日", "D");
        var exactLongDatePadded = RocDateTime.ParseExact("114年03月05日", "D");
        var exactLiteralUnits = RocDateTime.TryParseExact("114年10月24日", "yyy年MM月dd日", out _);

        // 時區
        RocDateTime fromUtc = utcEvening;
        var fromUtcText = fromUtc.ToString("G");
        RocDateTime wallClock = wallClockEvening;
        var wallClockText = wallClock.ToString("G");
        DateTimeOffset offset = wallClock;
        DateTime backToDateTime = date;

        // 要注意
        var gregorianSlash = Record.Exception(() => RocDateTime.Parse("2025/10/24"));
        var gregorianDash = Record.Exception(() => RocDateTime.Parse("2025-10-24"));
        var gregorianCompact = Record.Exception(() => RocDateTime.Parse("20251024"));
        var minValue = Record.Exception(() => (RocDateTime)DateTime.MinValue);
        var defaultValue = default(RocDateTime).ToString("D");
        var fromNull = RocDateTime.From((DateTime?)null);
        var literalUnits = sample.ToString("yyy年MM月dd日");
        var fourDigitYear = sample.ToString("yyyy");
        var interpolated = $"{sample:yyy}年{sample:MM}月{sample:dd}日";
        var json = JsonSerializer.Serialize(new { Date = date });

        // 跟其他做法比較
        var calendar = new TaiwanCalendar();
        var calendarYear = calendar.GetYear(gregorianDate);
        var calendarEarly = Record.Exception(() => calendar.GetYear(earlyDate));
        var shifted = leapDay.AddYears(-1911).ToString("yyy/MM/dd", CultureInfo.InvariantCulture);
        RocDateTime rocLeapDay = leapDay;
        var rocLeapDayText = rocLeapDay.ToString("d");
        var subtracted = earlyDate.Year - 1911;
        var gregorianDayOfWeek = gregorianDate.DayOfWeek;
        var shiftedDayOfWeek = gregorianDate.AddYears(-1911).DayOfWeek;
        var shiftedLeapYear = leapDay.AddYears(-1911).Year;
        var shiftedYearIsLeap = DateTime.IsLeapYear(shiftedLeapYear);
        var taiwanCulture = (CultureInfo)CultureInfo.GetCultureInfo("zh-TW").Clone();
        var defaultCultureText = gregorianDate.ToString("yyy/MM/dd", taiwanCulture);
        taiwanCulture.DateTimeFormat.Calendar = new TaiwanCalendar();
        var taiwanCultureText = gregorianDate.ToString("yyy/MM/dd", taiwanCulture);

        // Assert
        Assert.Equal(114, year);
        Assert.Equal("114年10月24日", text);
        Assert.Equal(gregorianDate, gregorian);
        Assert.Equal(-4, earlyYear);
        Assert.Equal("民前4年6月9日", earlyText);
        Assert.Equal("114/10/24", shortGeneral);
        Assert.Equal("114年10月24日", defaultText);
        Assert.Equal("民國一百一十四年十月二十四日", eraDate);

        // 民國年怎麼換算
        Assert.Equal(-1, lastYear);
        Assert.Equal(earlyDate, builtGregorian);
        Assert.Equal("^4/06/09", builtShort);
        Assert.Equal("民國前四年六月九日", builtChinese);
        Assert.IsType<ArgumentOutOfRangeException>(yearZero);
        Assert.Equal("民前999年1月1日", minText);
        Assert.Equal("999年12月31日", maxText);

        // 解析
        Assert.Equal(gregorianDate, slash);
        Assert.Equal(gregorianDate, full);
        Assert.Equal(gregorianDate, chinese);
        Assert.Equal(earlyDate, beforeEra);
        Assert.Equal(expectedAfternoon, withTime);
        Assert.Equal(gregorianDate, compact);
        Assert.Equal(expectedPaddedDate, compactWithZero);
        Assert.Equal(gregorianDate, dashed);
        Assert.Equal(gregorianDate, fullWidthDigits);
        Assert.Equal(gregorianDate, withSpaces);
        Assert.False(notLeapYear);

        // 格式字串
        Assert.Equal(expectedFormats, formatted);
        Assert.Equal(expectedConstants, constants);
        Assert.Equal("112年3月5日 14時30分45秒", sampleDefault);

        // 照固定的格式解析
        Assert.Equal(gregorianDate, exactSlash);
        Assert.Equal(gregorianDate, exactCompact);
        Assert.Equal(expectedAfternoon, exactWithTime);
        Assert.Equal(gregorianDate, exactChinese);
        Assert.Equal(new DateTime(2025, 10, 1), exactMonth);
        Assert.Equal(gregorianDate, exactEither);
        Assert.False(exactUnpadded);
        Assert.Equal(new RocDateTime(99, 12, 1), exactPaddedYear);
        Assert.Equal(new RocDateTime(99, 12, 1), exactTwoDigitYear);
        Assert.Equal(built, exactBeforeEra);
        Assert.Equal(built, exactBeforeEraLong);
        Assert.False(exactRedundantChinese);
        Assert.Equal(new RocDateTime(114, 10, 24), exactZero);
        Assert.Equal(new RocDateTime(114, 10, 24), exactLongGeneralDateOnly);
        Assert.Equal(new RocDateTime(114, 10, 24, 14, 30, 0), exactLongGeneralWithTime);
        Assert.False(exactWhitespace);
        Assert.IsType<FormatException>(exactNoYear);
        Assert.Equal(gregorianDate, exactLongDate);
        Assert.Equal(new RocDateTime(114, 3, 5), exactLongDatePadded);
        Assert.False(exactLiteralUnits);

        // 時區
        Assert.Equal("114年10月25日 4時0分0秒", fromUtcText);
        Assert.Equal("114年10月24日 20時0分0秒", wallClockText);
        Assert.Equal(expectedOffset, offset);
        Assert.Equal(DateTimeKind.Unspecified, backToDateTime.Kind);

        // 要注意
        Assert.IsType<FormatException>(gregorianSlash);
        Assert.IsType<FormatException>(gregorianDash);
        Assert.IsType<FormatException>(gregorianCompact);
        Assert.IsType<ArgumentOutOfRangeException>(minValue);
        Assert.Equal("1年1月1日", defaultValue);
        Assert.Null(fromNull);
        Assert.Equal("112一百一十二年03三月05五日", literalUnits);
        Assert.Equal("112年03月05日", interpolated);
        Assert.Equal("112y", fourDigitYear);
        Assert.Equal("{\"Date\":\"114\\u5E7410\\u670824\\u65E5\"}", json);

        // 跟其他做法比較
        Assert.Equal(114, calendarYear);
        Assert.IsType<ArgumentOutOfRangeException>(calendarEarly);
        Assert.Equal("113/02/28", shifted);
        Assert.Equal("113/02/29", rocLeapDayText);
        Assert.Equal(-3, subtracted);
        Assert.Equal(DayOfWeek.Friday, gregorianDayOfWeek);
        Assert.Equal(DayOfWeek.Wednesday, shiftedDayOfWeek);
        Assert.Equal(113, shiftedLeapYear);
        Assert.False(shiftedYearIsLeap);
        Assert.Equal("2025/10/24", defaultCultureText);
        Assert.Equal("114/10/24", taiwanCultureText);
    }

    // site/content/holidays.md
    [Fact]
    public void HolidaysPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var bridgeDay = new DateTime(2025, 10, 24);
        var expectedArmedForcesDay = new RocHoliday(true, RocHolidayRole.Soldier, "軍人節");
        var expectedLaborDay2024 = new RocHoliday(true, RocHolidayRole.Labor, "勞動節");
        var expectedLaborDay2025 = new RocHoliday(true, RocHolidayRole.All, "勞動節");
        var expectedSaturday = new RocHoliday(true, RocHolidayRole.All, "週六");
        var expectedSunday = new RocHoliday(true, RocHolidayRole.All, "週日");
        var expectedWeekday = new RocHoliday(false, RocHolidayRole.None, "工作日");

        // Act
        var nationalDay = new RocDateTime(114, 10, 10).Holiday;
        RocDateTime bridgeDate = bridgeDay;
        var bridge = bridgeDate.Holiday;
        var makeUpDate = new RocDateTime(114, 2, 8);
        var makeUpDay = makeUpDate.Holiday;
        var armedForcesDay = new RocDateTime(114, 9, 3).Holiday;
        var laborDay2024 = new RocDateTime(113, 5, 1).Holiday;
        var laborDay2025 = new RocDateTime(114, 5, 1).Holiday;
        var saturday = new RocDateTime(114, 10, 11).Holiday;
        var sunday = new RocDateTime(114, 10, 12).Holiday;
        var weekday = new RocDateTime(114, 10, 15).Holiday;
        var firstYear = RocHolidayDataSet.EmbeddedMinYear;
        var covered1997 = RocHolidayDataSet.ContainsYear(1997);
        var coveredRocYear = RocHolidayDataSet.ContainsYear(114);
        var covered2025 = RocHolidayDataSet.ContainsYear(2025);
        var oldNationalDay = new RocDateTime(86, 10, 10).Holiday;
        var oldSaturday = new RocDateTime(86, 10, 11).Holiday;
        var none = RocHoliday.None;
        var nationalDayForLabor = nationalDay.IsHoliday && nationalDay.Role.HasFlag(RocHolidayRole.Labor);
        var armedForcesDayForLabor = armedForcesDay.IsHoliday && armedForcesDay.Role.HasFlag(RocHolidayRole.Labor);
        var bridgeDayOfWeek = bridgeDate.DayOfWeek;
        var makeUpDayOfWeek = makeUpDate.DayOfWeek;

        // Assert
        Assert.True(nationalDay.IsHoliday);
        Assert.Equal("國慶日", nationalDay.Description);
        Assert.Equal(RocHolidayRole.All, nationalDay.Role);
        Assert.True(bridge.IsHoliday);
        Assert.Equal("補假", bridge.Description);
        Assert.Equal(RocHolidayRole.All, bridge.Role);
        Assert.False(makeUpDay.IsHoliday);
        Assert.Equal("補行上班", makeUpDay.Description);
        Assert.Equal(RocHolidayRole.None, makeUpDay.Role);

        // RocHoliday 的欄位
        Assert.Equal(expectedArmedForcesDay, armedForcesDay);
        Assert.Equal(expectedLaborDay2024, laborDay2024);
        Assert.Equal(expectedLaborDay2025, laborDay2025);
        Assert.Equal(expectedSaturday, saturday);
        Assert.Equal(expectedSunday, sunday);
        Assert.Equal(expectedWeekday, weekday);

        // 資料涵蓋的年份
        Assert.Equal(1998, firstYear);
        Assert.False(covered1997);
        Assert.False(oldNationalDay.IsHoliday);
        Assert.Null(oldNationalDay.Description);
        Assert.False(oldSaturday.IsHoliday);
        Assert.Equal(none, oldNationalDay);
        Assert.False(none.IsHoliday);
        Assert.Equal(RocHolidayRole.None, none.Role);
        Assert.Null(none.Description);

        // 要注意：Role 與西元年參數
        Assert.True(nationalDayForLabor);
        Assert.False(armedForcesDayForLabor);
        Assert.False(coveredRocYear);
        Assert.True(covered2025);

        // 跟其他做法比較：只看星期六日
        Assert.Equal(DayOfWeek.Friday, bridgeDayOfWeek);
        Assert.Equal(DayOfWeek.Saturday, makeUpDayOfWeek);
    }

    // site/content/chinese-numerals.md
    [Fact]
    public void ChineseNumeralsPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var expectedFormats = new Dictionary<string, string>
        {
            ["TW"] = "貳仟參佰陸拾玖",
            ["tw"] = "二千三百六十九",
            ["CN"] = "贰仟参佰陆拾玖",
            ["cn"] = "二千三百六十九",
            ["FW"] = "２３６９",
            ["HW"] = "2369",
        };
        string[] expectedConstants = ["TW", "tw", "CN", "cn", "FW", "HW"];
        var expectedCurrency = new Dictionary<decimal, (string Dollar, string Check)>
        {
            [123.45m] = ("壹佰貳拾參元肆角伍分", "壹佰貳拾參元整"),
            [123.4m] = ("壹佰貳拾參元肆角整", "壹佰貳拾參元整"),
            [123.99m] = ("壹佰貳拾參元玖角玖分", "壹佰貳拾參元整"),
            [15m] = ("壹拾伍元整", "壹拾伍元整"),
            [100000m] = ("壹拾萬元整", "壹拾萬元整"),
            [1005m] = ("壹仟零伍元整", "壹仟零伍元整"),
            [100.05m] = ("壹佰元零伍分", "壹佰元整"),
            [0.5m] = ("零元伍角整", "零元整"),
            [-100m] = ("負壹佰元整", "負壹佰元整"),
        };

        // Act
        var value = ChineseNumeric.Parse("二千三百六十九");
        decimal number = value;
        var upper = value.ToString("TW");
        ChineseCurrency price = 123.45m;
        var amount = price.ToString("twd");
        var check = price.ToString("TWD");
        var defaultAmount = price.ToString();

        // 認得哪些寫法
        decimal mixed = ChineseNumeric.Parse("貳千參陸九");
        decimal digits = ChineseNumeric.Parse("一二三");
        decimal large = ChineseNumeric.Parse("一億二千萬");
        decimal fraction = ChineseNumeric.Parse("三點一四");
        decimal negative = ChineseNumeric.Parse("負五");
        decimal fullWidth = ChineseNumeric.Parse("２３６９");
        decimal simplified = ChineseNumeric.Parse("贰仟参佰陆拾玖");
        var twenty = ChineseNumeric.TryParse("廿一", out _);
        var thirty = ChineseNumeric.TryParse("卅", out _);
        var simplifiedTwo = ChineseNumeric.TryParse("两百", out _);

        // 格式
        var formatted = expectedFormats.Keys.ToDictionary(format => format, format => value.ToString(format));
        string[] constants =
        [
            ChineseNumericFormats.TraditionalUppercase, ChineseNumericFormats.TraditionalLowercase,
            ChineseNumericFormats.SimplifiedUppercase, ChineseNumericFormats.SimplifiedLowercase,
            ChineseNumericFormats.FullWidth, ChineseNumericFormats.HalfWidth,
        ];
        var ten = ChineseNumeric.ToString(10m, "TW");
        var zeroLower = ChineseNumeric.ToString(1005m, "tw");
        var zeroUpper = ChineseNumeric.ToString(1005m, "TW");
        var zeroTenThousands = ChineseNumeric.ToString(10010m, "TW");
        var fractionText = ChineseNumeric.ToString(123.45m, "tw");
        var grouped = value.ToString("N2", CultureInfo.InvariantCulture);
        var wrongCase = Record.Exception(() => value.ToString("Tw"));

        // 大寫金額
        var currency = expectedCurrency.Keys.ToDictionary(
            amountValue => amountValue,
            amountValue => (new ChineseCurrency(amountValue).ToString("twd"), new ChineseCurrency(amountValue).ToString("TWD")));
        var dollarConstant = ChineseCurrencyFormats.Dollar;
        var checkConstant = ChineseCurrencyFormats.Check;
        decimal parsedAmount = ChineseCurrency.Parse("壹佰貳拾參元肆角伍分");
        decimal parsedRound = ChineseCurrency.Parse("一百二十三圓");
        var withoutUnit = ChineseCurrency.TryParse("壹佰貳拾參", out _);
        var smallestUnit = new ChineseCurrency(0.0000000001m).ToString("twd");
        var centsOnly = new ChineseCurrency(0.05m).ToString("twd");

        // 要注意
        var tenThousandsNumeral = ChineseNumeric.ToString(100000m, "TW");
        var tenThousandsCheck = new ChineseCurrency(100000m).ToString("TWD");
        var currencyAsNumeral = Record.Exception(() => ChineseNumeric.Parse("一百二十三元"));
        var roundAsNumeral = Record.Exception(() => ChineseNumeric.Parse("一百圓"));
        var dimesAsNumeral = Record.Exception(() => ChineseNumeric.Parse("五角"));
        var exactAsNumeral = Record.Exception(() => ChineseNumeric.Parse("壹佰元整"));
        var currencyWrongCase = Record.Exception(() => price.ToString("Twd"));
        var withPrefix = Record.Exception(() => ChineseCurrency.Parse("新臺幣壹佰元整"));
        var withSymbol = Record.Exception(() => ChineseCurrency.Parse("NT$壹佰元整"));

        // Assert
        Assert.Equal(2369m, number);
        Assert.Equal("貳仟參佰陸拾玖", upper);
        Assert.Equal("壹佰貳拾參元肆角伍分", amount);
        Assert.Equal("壹佰貳拾參元整", check);
        Assert.Equal(amount, defaultAmount);

        // 認得哪些寫法
        Assert.Equal(2369m, mixed);
        Assert.Equal(123m, digits);
        Assert.Equal(120000000m, large);
        Assert.Equal(3.14m, fraction);
        Assert.Equal(-5m, negative);
        Assert.Equal(2369m, fullWidth);
        Assert.Equal(2369m, simplified);
        Assert.False(twenty);
        Assert.False(thirty);
        Assert.False(simplifiedTwo);

        // 格式
        Assert.Equal(expectedFormats, formatted);
        Assert.Equal(expectedConstants, constants);
        Assert.Equal("拾", ten);
        Assert.Equal("一千〇五", zeroLower);
        Assert.Equal("壹仟零伍", zeroUpper);
        Assert.Equal("壹萬零壹拾", zeroTenThousands);
        Assert.Equal("一百二十三點四五", fractionText);
        Assert.Equal("2,369.00", grouped);
        Assert.IsType<FormatException>(wrongCase);

        // 大寫金額
        Assert.Equal(expectedCurrency, currency);
        Assert.Equal("twd", dollarConstant);
        Assert.Equal("TWD", checkConstant);
        Assert.Equal(123.45m, parsedAmount);
        Assert.Equal(123m, parsedRound);
        Assert.False(withoutUnit);
        Assert.Equal("零元壹塵", smallestUnit);
        Assert.Equal("零元伍分", centsOnly);

        // 要注意
        Assert.Equal("拾萬", tenThousandsNumeral);
        Assert.Equal("壹拾萬元整", tenThousandsCheck);
        Assert.IsType<FormatException>(currencyAsNumeral);
        Assert.IsType<FormatException>(roundAsNumeral);
        Assert.IsType<FormatException>(dimesAsNumeral);
        Assert.IsType<FormatException>(exactAsNumeral);
        Assert.IsType<FormatException>(currencyWrongCase);
        Assert.IsType<FormatException>(withPrefix);
        Assert.IsType<FormatException>(withSymbol);
    }

    // site/content/profanity.md
    [Fact]
    public void ProfanityPage_Samples_MatchDocumentedResults()
    {
        // Arrange
        var text = "靠北，又塞車了";
        var direction = "車子靠北邊走";
        var playground = "今天在操場跑步三圈";
        var cadre = "幹部開會";
        var ambiguous = "這件事誰來幹";

        // Act
        var hit = ChineseProfanity.Contains(text);
        var masked = ChineseProfanity.Replace(text);
        var stars = ChineseProfanity.Replace(text, '*');
        var fullWidthStars = ChineseProfanity.Replace(text, ProfanityReplacementCharacters.FullWidthAsterisk);
        var road = ChineseProfanity.Contains(direction);
        var field = ChineseProfanity.Contains(playground);

        // 會偵測哪些寫法
        var homophone = ChineseProfanity.Contains("靠杯喔");
        var spaced = ChineseProfanity.Contains("靠.北");
        var spacedMasked = ChineseProfanity.Replace("靠 北啦");
        var cadreHit = ChineseProfanity.Contains(cadre);
        var zhuyin = ChineseProfanity.Contains("靠ㄅㄟ");
        var fullWidthEnglish = ChineseProfanity.Contains("ｆｕｃｋ");
        var accusation = ChineseProfanity.Contains("瘋子");
        var addressedAccusation = ChineseProfanity.Contains("你這個瘋子");
        var insultWithoutProfanity = ChineseProfanity.Contains("你很沒用");
        var livestockStrict = ChineseProfanity.Contains("母豬價格上漲");
        var livestockLenient = ChineseProfanity.Contains("母豬價格上漲", ChineseProfanityMode.Lenient);
        var unchanged = ChineseProfanity.Replace(playground);

        // 兩種模式
        var strict = ChineseProfanity.Contains(ambiguous);
        var lenient = ChineseProfanity.Contains(ambiguous, ChineseProfanityMode.Lenient);
        var both = ChineseProfanity.Contains("幹，好煩", ChineseProfanityMode.Lenient);
        var strictMasked = ChineseProfanity.Replace(ambiguous);
        var lenientMasked = ChineseProfanity.Replace(ambiguous, ChineseProfanityMode.Lenient);

        // 要注意
        var fromNull = ChineseProfanity.Contains(null);
        var replaceNull = ChineseProfanity.Replace(null);
        var undefinedMode = Record.Exception(() => ChineseProfanity.Contains(text, (ChineseProfanityMode)2));
        var parsedNumber = Enum.TryParse<ChineseProfanityMode>("2", out var parsedMode);
        var parsedIsDefined = Enum.IsDefined(typeof(ChineseProfanityMode), parsedMode);

        // 跟其他做法比較
        var naivePlayground = playground.Contains('操');
        var naiveCadre = cadre.Contains('幹');

        // Assert
        Assert.True(hit);
        Assert.Equal("○○，又塞車了", masked);
        Assert.Equal("**，又塞車了", stars);
        Assert.Equal("＊＊，又塞車了", fullWidthStars);
        Assert.False(road);
        Assert.False(field);

        // 會偵測哪些寫法
        Assert.True(homophone);
        Assert.True(spaced);
        Assert.Equal("○○○啦", spacedMasked);
        Assert.False(cadreHit);
        Assert.False(zhuyin);
        Assert.True(fullWidthEnglish);
        Assert.False(accusation);
        Assert.True(addressedAccusation);
        Assert.False(insultWithoutProfanity);
        Assert.True(livestockStrict);
        Assert.False(livestockLenient);
        Assert.Same(playground, unchanged);

        // 兩種模式
        Assert.True(strict);
        Assert.False(lenient);
        Assert.True(both);
        Assert.Equal("這件事誰來○", strictMasked);
        Assert.Equal(ambiguous, lenientMasked);

        // 要注意
        Assert.False(fromNull);
        Assert.Null(replaceNull);
        Assert.IsType<ArgumentOutOfRangeException>(undefinedMode);
        Assert.True(parsedNumber);
        Assert.False(parsedIsDefined);

        // 跟其他做法比較
        Assert.True(naivePlayground);
        Assert.True(naiveCadre);
    }
}
