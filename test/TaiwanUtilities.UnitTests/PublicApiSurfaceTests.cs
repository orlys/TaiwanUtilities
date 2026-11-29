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
            "ChineseCurrency",
            "ChineseCurrencyFormats",
            "ChineseNumeric",
            "ChineseNumericFormats",

            // 髒話偵測
            "ChineseProfanity",
            "ProfanityReplacementCharacters",

            // 驗證器
            "CitizenDigitalCertificateNumber",
            "ElectronicInvoiceDonateCode",
            "ElectronicInvoiceMobileBarCode",
            "NationalIdentificationCardNumber",
            "UnifiedBusinessNumber",

            // 郵遞區號與地址：入口只有 ZipCode 與 PostalAddress，其餘是它們的結果型別
            "GeneratedPostalAddress",
            "PostalAddress",
            "PostalAddressGenerator",
            "PostalAddressSuggestion",
            "PostalAddressValidation",
            "PostalDatabaseVersionInfo",
            "PostalValidationFailureReason",
            "PostalValidationResult",
            "ZipCode",
            "ZipCodeResult",
            "ZipCodeResultType",

            // 民國日期
            "RocDateTime",
            "RocDateTimeFormats",
            "RocHoliday",
            "RocHolidayDataSet",
            "RocHolidayRole",
        ];

        // Act
        var exported = typeof(ZipCode)
            .Assembly
            .GetExportedTypes()
            .Select(type => type.Name)
            .OrderBy(name => name, StringComparer.Ordinal);

        // Assert
        Assert.Equal(approved.OrderBy(name => name, StringComparer.Ordinal), exported);
    }

    [Fact]
    public void PublicMembers_AnySignature_DoNotMentionDeliveryRuleTypes()
    {
        // Arrange
        string[] hidden = ["PostalRule", "PostalDeliveryRule", "ZipCodeDeliveryRule", "PostalRuleType", "PostalGenerationSource"];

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
