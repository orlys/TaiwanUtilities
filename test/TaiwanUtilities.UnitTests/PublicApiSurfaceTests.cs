namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 固定住對外公開的型別清單：新增 public 型別是刻意的決定，必須同步更新這份清單
[Trait("Category", "Unit")]
public sealed class PublicApiSurfaceTests
{
    [Fact]
    public void ExportedTypes_Assembly_MatchesApprovedList()
    {
        // Arrange
        string[] approved =
        [
            // 中文數字
            "TaiwanUtilities.ChineseCurrency",
            "TaiwanUtilities.ChineseCurrencyFormats",
            "TaiwanUtilities.ChineseNumeric",
            "TaiwanUtilities.ChineseNumericFormats",

            // 髒話偵測
            "TaiwanUtilities.ChineseProfanity",
            "TaiwanUtilities.ChineseProfanityMode",
            "TaiwanUtilities.ProfanityReplacementCharacters",

            // 驗證器
            "TaiwanUtilities.CitizenDigitalCertificateNumber",
            "TaiwanUtilities.ElectronicInvoiceDonateCode",
            "TaiwanUtilities.ElectronicInvoiceMobileBarCode",
            "TaiwanUtilities.NationalIdentificationCardNumber",
            "TaiwanUtilities.TaiwanIdentifier",
            "TaiwanUtilities.TaiwanIdentifiers",
            "TaiwanUtilities.UnifiedBusinessNumber",

            // 郵遞區號與地址：入口只有 ZipCode 與 PostalAddress，其餘是它們的結果型別
            "TaiwanUtilities.GeneratedPostalAddress",
            "TaiwanUtilities.PostalAddress",
            "TaiwanUtilities.PostalAddressGenerator",
            "TaiwanUtilities.PostalAddressSuggestion",
            "TaiwanUtilities.PostalAddressValidation",
            "TaiwanUtilities.PostalDatabaseVersionInfo",
            "TaiwanUtilities.PostalValidationFailureReason",
            "TaiwanUtilities.PostalValidationResult",
            "TaiwanUtilities.ZipCode",
            "TaiwanUtilities.ZipCodeFoundResult",
            "TaiwanUtilities.ZipCodeNotFoundResult",
            "TaiwanUtilities.ZipCodeResult",

            // 民國日期
            "TaiwanUtilities.RocDateTime",
            "TaiwanUtilities.RocDateTimeFormats",
            "TaiwanUtilities.RocHoliday",
            "TaiwanUtilities.RocHolidayDataSet",
            "TaiwanUtilities.RocHolidayRole",
        ];

        // Act
        var exported = typeof(ZipCode)
            .Assembly
            .GetExportedTypes()
            .Select(type => type.FullName)
            .OrderBy(name => name, StringComparer.Ordinal);

        // Assert
        Assert.Equal(approved.OrderBy(name => name, StringComparer.Ordinal), exported);
    }

    [Fact]
    public void PublicMembers_AnySignature_DoNotMentionDeliveryRuleTypes()
    {
        // Arrange
        string[] hidden = ["PostalRule", "PostalDeliveryRule", "ZipCodeDeliveryRule", "PostalRuleType", "PostalNumberParity", "PostalGenerationSource"];

        // Act
        var leaks = typeof(ZipCode)
            .Assembly
            .GetExportedTypes()
            .SelectMany(type => type.GetMembers())
            .Where(member => hidden.Any(name => member.ToString()!.Contains(name, StringComparison.Ordinal)))
            .Select(member => $"{member.DeclaringType!.Name}.{member.Name}");

        // Assert
        Assert.Empty(leaks);
    }
}
