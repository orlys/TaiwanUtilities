namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// README.md 範例裡用註解寫出的結果，必須與實際行為一致
[Trait("Category", "Unit")]
public sealed class ReadmeSampleTests
{
    [Fact]
    public void Postal_Samples_MatchDocumentedResults()
    {
        // Act
        var result = ZipCode.Find("台北市信義區市府路1號");
        var address = PostalAddress.Parse("台北市信義區市府路1號5樓之3");
        var english = PostalAddress.Parse("臺北市中正區忠孝東路一段1號5樓").ToEnglish();
        var validation = ZipCode.ValidateAddress("台北市信義區市府路1號");
        var invalid = ZipCode.ValidateAddress("台北市信義區不存在路1號");
        var suggestions = ZipCode.GetSuggestions("台北市信義區市府", maxResults: 5);
        var parsed = PostalAddress.TryParse("Hello World", out var none);

        // Assert
        var found = Assert.IsType<ZipCodeFoundResult>(result);
        Assert.Equal("110204", found.ZipCode);
        Assert.Equal("110", found.ZipCode3);
        Assert.Equal("臺北市信義區市府路1號", found.NormalizedAddress);
        Assert.IsType<ZipCodeNotFoundResult>(ZipCode.Find("這不是地址"));
        Assert.Equal("臺北市", address.City);
        Assert.Equal("信義區", address.District);
        Assert.Equal("市府路", address.Road);
        Assert.Equal(1, address.Number);
        Assert.Equal("5樓", address.Floor);
        Assert.Equal(3, address.SubFloor);
        Assert.Equal("臺北市信義區市府路1號5樓之3", address.NormalizedAddress);
        Assert.Equal("臺北市信義區市府路1號5樓", PostalAddress.Parse("台北市信義區市府路１號５樓").NormalizedAddress);
        Assert.False(parsed);
        Assert.Null(none);
        Assert.Throws<FormatException>(() => PostalAddress.Parse("Hello World"));
        Assert.Equal("5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City", english);
        Assert.True(validation.IsValid);
        Assert.Equal("110204", validation.ZipCode);
        Assert.False(invalid.IsValid);
        Assert.Equal(PostalValidationFailureReason.RoadNotFound, invalid.FailureReason);
        Assert.Equal("臺北市信義區市府路", suggestions[0].AddressText);
        Assert.Equal("110204", suggestions[0].ZipCode);
    }

    // docs/QUICKSTART.md 裡 README 沒有的範例
    [Fact]
    public void Quickstart_Samples_MatchDocumentedResults()
    {
        // Arrange
        var address = PostalAddress.Parse("臺北市信義區市府路1之2號3樓");
        RocDateTime roc = new DateTime(2025, 10, 24);
        ChineseNumeric number = 2369m;

        // Act & Assert
        Assert.IsType<ZipCodeNotFoundResult>(ZipCode.Find("臺北市信義區"));
        Assert.Equal("3樓", address.Floor);
        Assert.Equal("1之2號", address.GetFullNumber());
        Assert.Equal("臺北市信義區市府路", address.GetBaseAddress());
        Assert.Equal("臺北市信義區市府路1號", PostalAddress.Parse("台北市，信義區，市府路１號").NormalizedAddress);
        Assert.Equal(2369m, (decimal)ChineseNumeric.Parse("貳千參佰陸拾玖"));
        Assert.Equal("貳仟參佰陸拾玖", number.ToString("TW"));
        Assert.Equal("114/10/24", roc.ToString("d"));
        Assert.Equal("一百一十四年十月二十四日", roc.ToString("日期"));
    }

    // docs/API.md 裡寫出的結果
    [Fact]
    public void ApiReference_Samples_MatchDocumentedResults()
    {
        // Arrange
        var address = PostalAddress.Parse("臺北市大安區忠孝東路三段217巷3弄1之2號地下1樓之3");
        var simple = PostalAddress.Parse("臺北市信義區市府路1號");
        var converter = System.ComponentModel.TypeDescriptor.GetConverter(typeof(PostalAddress));

        // Act
        // rall1 信義區富陽街只到「單  91號以下」「雙  94號以下」，之後的門牌在大安區
        var outOfRange = ZipCode.ValidateAddress("臺北市信義區富陽街200號");
        var suggestions = ZipCode.GetSuggestions("臺北市中正區中", maxResults: 5);
        var components = PostalAddress.Parse("臺北市信義區不存在路1號").ValidateComponents();
        var json = System.Text.Json.JsonSerializer.Serialize(simple);
        var fromJson = System.Text.Json.JsonSerializer.Deserialize<PostalAddress>(json);

        // Assert
        Assert.False(outOfRange.IsValid);
        Assert.Equal(string.Empty, outOfRange.ZipCode);
        Assert.Equal(PostalValidationFailureReason.NumberOutOfRange, outOfRange.FailureReason);
        Assert.Equal("門牌號碼不在任何投遞規則範圍內", outOfRange.Messages[0]);
        Assert.Empty(outOfRange.Suggestions);
        Assert.IsType<ZipCodeNotFoundResult>(ZipCode.Find("臺北市信義區市府路"));
        Assert.Equal("817001", Assert.IsType<ZipCodeFoundResult>(ZipCode.Find("高雄市旗津區東沙")).ZipCode);
        Assert.IsType<ZipCodeNotFoundResult>(ZipCode.Find("臺北市信義區"));
        Assert.Equal("臺北市中正區中山北路一段", suggestions[0].AddressText);
        Assert.Equal("100009", suggestions[0].ZipCode);
        Assert.Empty(ZipCode.GetSuggestions("火星市", maxResults: 5));

        Assert.Equal("大安區", address.District);
        Assert.Equal("忠孝東路", address.Road);
        Assert.Equal("三段", address.Section);
        Assert.Equal("217巷", address.Lane);
        Assert.Equal(217, address.LaneNumber);
        Assert.Equal("3弄", address.Alley);
        Assert.Equal(1, address.Number);
        Assert.Equal([2], address.SubNumbers);
        Assert.True(address.IsBasement);
        Assert.Equal("地下1樓", address.Floor);
        Assert.Equal(3, address.SubFloor);

        Assert.Throws<ArgumentNullException>(() => PostalAddress.Parse(null!));
        Assert.False(PostalAddress.TryParse(null, out var none));
        Assert.Null(none);
        Assert.True(PostalAddress.TryParse("火星市某區某路1號", out _));
        Assert.Equal("臺北市信義區市府路1號", simple.ToAddressString());
        Assert.Equal(simple.ToAddressString(), simple.ToString());

        Assert.True(components.IsValidCity);
        Assert.True(components.IsValidDistrict);
        Assert.False(components.IsValidRoad);
        Assert.False(components.IsValid);
        Assert.Equal("路街「不存在路」在「臺北市信義區」中不存在", components.Messages[0]);

        Assert.Equal("臺北市信義區市府路1號", System.Text.Json.JsonSerializer.Deserialize<string>(json));
        Assert.Equal("市府路", fromJson!.Road);
        Assert.Equal("null", System.Text.Json.JsonSerializer.Serialize(new PostalAddress()));
        Assert.Equal("臺北市信義區市府路1號", converter.ConvertToString(simple));
        Assert.Equal("市府路", ((PostalAddress)converter.ConvertFromString("臺北市信義區市府路1號")!).Road);
    }

    [Theory]
    [InlineData("", PostalValidationFailureReason.InvalidFormat)]
    [InlineData("市府路1號", PostalValidationFailureReason.InvalidFormat)]
    [InlineData("火星市某區某路1號", PostalValidationFailureReason.AddressNotFound)]
    [InlineData("Hello World", PostalValidationFailureReason.AddressNotFound)]
    [InlineData("臺北市不存在區市府路1號", PostalValidationFailureReason.DistrictNotFound)]
    [InlineData("臺北市信義區不存在路1號", PostalValidationFailureReason.RoadNotFound)]
    [InlineData("臺北市信義區", PostalValidationFailureReason.RoadNotFound)]
    [InlineData("臺北市信義區富陽街200號", PostalValidationFailureReason.NumberOutOfRange)]
    [InlineData("臺北市中正區三元街", PostalValidationFailureReason.NumberRuleMismatch)]
    public void ApiReference_FailureReasons_MatchDocumentedInputs(
        string address,
        PostalValidationFailureReason expected)
    {
        // Act
        var result = ZipCode.ValidateAddress(address);

        // Assert
        Assert.False(result.IsValid);
        Assert.Equal(expected, result.FailureReason);
    }

    [Fact]
    public void ChineseDecimal_Samples_MatchDocumentedResults()
    {
        // Arrange
        var value = ChineseNumeric.Parse("貳千參陸九");
        var price = (ChineseCurrency)123.45m;

        // Act
        var upper = value.ToString("TW");
        var lower = value.ToString("tw");
        var twd = price.ToString("twd");
        var check = price.ToString(ChineseCurrencyFormats.Check);

        // Assert
        Assert.Equal(2369m, (decimal)value);
        Assert.Equal("貳仟參佰陸拾玖", upper);
        Assert.Equal("二千三百六十九", lower);
        Assert.Equal("壹佰貳拾參元肆角伍分", twd);
        Assert.Equal("壹佰貳拾參元整", check);
        Assert.Equal("贰仟参佰陆拾玖", value.ToString("CN"));
        Assert.Equal("２３６９", value.ToString("FW"));
        Assert.Equal("貳仟參佰陸拾玖", value.ToString(ChineseNumericFormats.TraditionalUppercase));
    }

    [Fact]
    public void RocDateTime_Samples_MatchDocumentedResults()
    {
        // Arrange
        RocDateTime a = new DateTime(2025, 10, 24);
        RocDateTime b = new DateTime(1908, 6, 9);

        // Act
        var holiday = a.Holiday;

        // Assert
        Assert.Equal("114年10月24日", a.ToString("D"));
        Assert.Equal("114/10/24", a.ToString("g"));
        Assert.Equal("民前4年6月9日", b.ToString("D"));
        Assert.Equal("民國一百一十四年十月二十四日", a.ToString("民國日期"));
        Assert.Equal(new DateTime(2025, 10, 24), (DateTime)RocDateTime.Parse("民國114年10月24日"));
        Assert.Equal(new RocDateTime(114, 10, 24), RocDateTime.ParseExact("1141024", "yyyMMdd"));
        Assert.True(holiday.IsHoliday);
        Assert.Equal("補假", holiday.Description);
    }

    [Theory]
    [InlineData("d", "112/03/05")]
    [InlineData("D", "112年3月5日")]
    [InlineData("t", "14:30:45")]
    [InlineData("T", "14時30分45秒")]
    [InlineData("f", "112/03/05 14:30:45")]
    [InlineData("F", "112年3月5日14時30分45秒")]
    [InlineData("g", "112/03/05 14:30:45")]
    [InlineData("G", "112年3月5日 14時30分45秒")]
    [InlineData(null, "112年3月5日 14時30分45秒")]
    [InlineData("m", "112/03")]
    [InlineData("M", "112年03月")]
    [InlineData("民國日期", "民國一百一十二年三月五日")]
    [InlineData("日期", "一百一十二年三月五日")]
    [InlineData("時間", "十四時三十分四十五秒")]
    [InlineData("民國年", "民國一百一十二年")]
    [InlineData("年", "一百一十二年")]
    [InlineData("月", "三月")]
    [InlineData("日", "五日")]
    [InlineData("時", "十四時")]
    [InlineData("分", "三十分")]
    [InlineData("秒", "四十五秒")]
    [InlineData("yyy", "112")]
    [InlineData("MM", "03")]
    [InlineData("dd", "05")]
    [InlineData("HH", "14")]
    [InlineData("mm", "30")]
    [InlineData("ss", "45")]
    public void RocDateTime_FormatTable_MatchesDocumentedResults(string format, string expected)
    {
        // Arrange
        RocDateTime value = new DateTime(2023, 3, 5, 14, 30, 45);

        // Act
        var text = (format is null) ? value.ToString() : value.ToString(format);

        // Assert
        Assert.Equal(expected, text);
    }

    [Fact]
    public void Validator_Samples_MatchDocumentedResults()
    {
        // Act & Assert
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y190290172"));
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675"));
        Assert.True(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AB12345678901234"));
        Assert.True(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/2134567"));
        Assert.True(TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("2134567"));
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("00000011"));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("00000011", applyOldRules: true));

        TaiwanIdentifier identifier = TaiwanIdentifiers.UnifiedBusinessNumber;
        Assert.True(identifier.Validate(identifier.Generate()));
    }

    [Fact]
    public void Profanity_Samples_MatchDocumentedResults()
    {
        // Act
        var masked = ChineseProfanity.Replace("幹你娘都是說說的而已", '*');

        // Assert
        Assert.True(ChineseProfanity.Contains("幹你娘都是說說的而已"));
        Assert.True(ChineseProfanity.Contains("干你娘"));
        Assert.True(ChineseProfanity.Contains("幹.你.娘"));
        Assert.True(ChineseProfanity.Contains("靠你媽的北"));
        Assert.Equal("○○○都是說說的而已", ChineseProfanity.Replace("幹你娘都是說說的而已"));
        Assert.Equal("***都是說說的而已", masked);
        Assert.False(ChineseProfanity.Contains("今天在操場跑步三圈"));
        Assert.False(ChineseProfanity.Contains("程式寫這樣乾脆別寫了"));
        Assert.False(ChineseProfanity.Contains("幹部開會"));
        Assert.True(ChineseProfanity.Contains("母狗趴下"));
        Assert.False(ChineseProfanity.Contains("母狗趴下", ChineseProfanityMode.Lenient));
        Assert.False(ChineseProfanity.Contains("我家母狗剛結紮"));
    }
}
