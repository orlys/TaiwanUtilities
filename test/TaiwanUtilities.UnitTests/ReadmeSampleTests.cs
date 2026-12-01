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
        var suggestions = ZipCode.GetSuggestions("台北市信義區市府", maxResults: 5);

        // Assert
        var found = Assert.IsType<ZipCodeFoundResult>(result);
        Assert.Equal("110204", found.ZipCode);
        Assert.Equal("110", found.ZipCode3);
        Assert.Equal("臺北市", address.City);
        Assert.Equal("信義區", address.District);
        Assert.Equal("市府路", address.Road);
        Assert.Equal(1, address.Number);
        Assert.Equal("5樓", address.Floor);
        Assert.Equal(3, address.SubFloor);
        Assert.Equal("5F., No. 1, Sec. 1, Zhongxiao E. Rd., Zhongzheng Dist., Taipei City", english);
        Assert.True(validation.IsValid);
        Assert.NotEmpty(suggestions);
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

        // Assert
        Assert.Equal(2369m, (decimal)value);
        Assert.Equal("貳仟參佰陸拾玖", upper);
        Assert.Equal("二千三百六十九", lower);
        Assert.Equal("壹佰貳拾參元肆角伍分", twd);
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
        Assert.True(holiday.IsHoliday);
        Assert.Equal("補假", holiday.Description);
    }

    [Fact]
    public void Validator_Samples_MatchDocumentedResults()
    {
        // Act & Assert
        Assert.True(NationalIdentificationCardNumber.Validate("Y190290172"));
        Assert.True(UnifiedBusinessNumber.Validate("12345675"));
        Assert.True(CitizenDigitalCertificateNumber.Validate("AB12345678901234"));
        Assert.True(ElectronicInvoiceMobileBarCode.Validate("/2134567"));
        Assert.True(ElectronicInvoiceDonateCode.Validate("2134567"));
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
        Assert.Equal("***都是說說的而已", masked);
        Assert.False(ChineseProfanity.Contains("今天在操場跑步三圈"));
        Assert.False(ChineseProfanity.Contains("程式寫這樣乾脆別寫了"));
    }
}
