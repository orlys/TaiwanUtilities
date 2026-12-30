namespace TaiwanUtilities.UnitTests;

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
        Assert.Equal("110204", Assert.IsType<ZipCodeFoundResult>(roadOnly).ZipCode);
        Assert.Equal(PostalValidationFailureReason.NumberRuleMismatch, roadOnlyCheck.FailureReason);
        Assert.IsType<ZipCodeNotFoundResult>(noDistrict);
        Assert.Equal(PostalValidationFailureReason.RoadNotFound, noDistrictCheck.FailureReason);
        Assert.Equal("臺北市信義區富陽街", streetSuggestions[0].AddressText);
        Assert.Equal("110004", streetSuggestions[0].ZipCode);
        Assert.Empty(withoutCity);
        Assert.Empty(unknownRoad.Suggestions);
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
        Assert.Equal("No. 5, Muzha Vil., Wenshan Dist., Taipei City", village);
        Assert.Equal("No. 23, Zaixing, Alian Dist., Kaohsiung City", place);
        Assert.Null(noDistrict);
        Assert.Null(unknownRoad);
        Assert.Null(unknownRoadInVillage);
        Assert.Null(unknownVillage);
        Assert.Equal(
            "5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City 100231",
            $"{english} {Assert.IsType<ZipCodeFoundResult>(found).ZipCode}");

        // 「要注意」：不輸出的部分，以及不檢查門牌
        Assert.Equal("No. 1-2, Aly. 3, Ln. 217, Sec. 3, Zhongxiao E. Rd., Da'an Dist., Taipei City", basement);
        Assert.Equal("No. 15, Aly. 53, Ln. 243, Sec. 3, Longgang Rd., Zhongli Dist., Taoyuan City", subAlley);
        Assert.Equal("5F., No. 1, Shifu Rd., Xinyi Dist., Taipei City", room);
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
}
