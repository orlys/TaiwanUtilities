namespace TaiwanUtilities;

/// <summary>
/// 台灣各種證號的入口：驗證號碼，或產生測試用的號碼
/// </summary>
/// <example>
/// <code>
/// bool valid = TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y190290172");
/// string fake = TaiwanIdentifiers.UnifiedBusinessNumber.Generate();
/// </code>
/// </example>
public static class TaiwanIdentifiers
{
    /// <summary>
    /// 身分證字號與外來人口統一證號
    /// </summary>
    public static NationalIdentificationCardNumber NationalIdentificationCardNumber { get; } = new();

    /// <summary>
    /// 營利事業統一編號
    /// </summary>
    public static UnifiedBusinessNumber UnifiedBusinessNumber { get; } = new();

    /// <summary>
    /// 自然人憑證號碼
    /// </summary>
    public static CitizenDigitalCertificateNumber CitizenDigitalCertificateNumber { get; } = new();

    /// <summary>
    /// 電子發票手機條碼
    /// </summary>
    public static ElectronicInvoiceMobileBarCode ElectronicInvoiceMobileBarCode { get; } = new();

    /// <summary>
    /// 電子發票捐贈碼
    /// </summary>
    public static ElectronicInvoiceDonateCode ElectronicInvoiceDonateCode { get; } = new();
}
