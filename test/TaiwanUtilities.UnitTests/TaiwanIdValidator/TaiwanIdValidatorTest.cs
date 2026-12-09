// transpile from https://github.com/enylin/taiwan-id-validator/commit/6a673c608e5ec2287a58457a6dc2317f7a03f338
// license: MIT

namespace TaiwanUtilities.UnitTests;

using Xunit; 

[Trait("Category", "Unit")]
public partial class TaiwanIdValidatorTest
{
    [Fact]
    public static void 營利事業統一編號()
    {
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate(null, applyOldRules: false));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("", applyOldRules: false));

        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345670", applyOldRules: false));
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345671", applyOldRules: false));
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675", applyOldRules: false));
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345676", applyOldRules: false));
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("04595257", applyOldRules: false));

        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("1234567", applyOldRules: false));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("123456769", applyOldRules: false));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345678", applyOldRules: false));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345672", applyOldRules: false));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("04595253", applyOldRules: false));

        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate(null, applyOldRules: true));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("", applyOldRules: true));

        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675", applyOldRules: true));
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345676", applyOldRules: true));
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("04595257", applyOldRules: true));

        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("1234567", applyOldRules: true));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("123456769", applyOldRules: true));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345678", applyOldRules: true));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345670", applyOldRules: true));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345671", applyOldRules: true));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate("04595252", applyOldRules: true));
    }

    [Fact]
    public static void 自然人憑證號碼()
    {
        Assert.False(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate(null));
        Assert.False(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate(""));
        Assert.False(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AB123456789012345"));
        Assert.False(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AB1234567890123")); ;

        Assert.True(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AB12345678901234"));
        Assert.True(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("RP47809425348791"));
        Assert.True(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("ab12345678901234"));

        Assert.False(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("A112345678901234"));
        Assert.False(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("9B12345678901234"));
        Assert.False(TaiwanIdentifiers.CitizenDigitalCertificateNumber.Validate("AA123456789012J4"));
    }


    [Fact]
    public static void 電子發票捐贈碼()
    {
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate(null));
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate(""));

        Assert.True(TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("123"));
        Assert.True(TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("10001"));
        Assert.True(TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("2134567"));

        Assert.False(TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("00"));
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("12345678"));
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceDonateCode.Validate("ab3456"));
    }


    [Fact]
    public static void 電子發票手機條碼()
    {
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate(null));
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate(""));
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("3030101"));
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/ABCD1234"));
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/ABCD12"));

        Assert.True(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/+.-++.."));
        Assert.True(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/AAA33AA"));
        Assert.True(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/P4SV.-I"));
        Assert.True(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/O0O01I1"));
        Assert.True(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/ab12345"));

        Assert.False(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/ABCD12;"));
        Assert.False(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/ABCD$12"));
    }
     

    [Fact]
    public void 身分證號碼測試()
    {
        // 正確的身分證號碼
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y190290172"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("F131104093"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("O158238845"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("N116247806"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("L122544270"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("C180661564"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y123456788"));

        // 錯誤的身分證號碼
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A12345678"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("y190290172"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A123456788"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("F131104091"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("O158238842"));
    }

    [Fact]
    public void 舊式統一證號測試()
    {
        // 正確的舊式統一證號
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("AB23456789", true));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("AA00000009", true));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("AB00207171", true));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("AC03095424", true));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("BD01300667", true));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("CC00151114", true));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("HD02717288", true));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("TD00251124", true));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("AD30196818", true));

        // 錯誤的舊式統一證號
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("AA1234567", true));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("aa00000009", true));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("AA00000000", true));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("FG31104091", true));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("OY58238842", true));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("AE23456785", true));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("2123456789", true));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("1A23456789", true));
    }

    [Fact]
    public void 新式統一證號測試()
    {
        // 正確的新式統一證號
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A800000014"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A900207177"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A803095426"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("B801300667"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("C800151116"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("H802717288"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("T900251126"));
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A930196810"));

        // 各類別新式統一證號
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A800000014")); // 外國人或無國籍人士
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A870000015")); // 無國籍居民
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A880000018")); // 港澳居民
        Assert.True(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A890000011")); // 中國大陸居民

        // 錯誤的新式統一證號
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("a800000009"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A800000000"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("F931104091"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("O958238842"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A8923456"));
    }

    [Fact]
    public void 非法輸入測試()
    {
        // 非字串格式或長度不符
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A1234567899"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A12345678"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("1234567890"));

        // 字首非英文字母
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("2123456789"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("1123456789"));

        // 第二位數字不在[1, 2, 8, 9]範圍內
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A323456789"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A423456789"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A523456789"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A623456789"));
        Assert.False(TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("A723456789"));
    }
}
