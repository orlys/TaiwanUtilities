namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

[Trait("Category", "Unit")]
public sealed class TaiwanIdentifierGenerationTests
{
    private const int SAMPLES = 2_000;

    public static TheoryData<string> Kinds()
    {
        return
        [
            nameof(TaiwanIdentifiers.NationalIdentificationCardNumber),
            nameof(TaiwanIdentifiers.UnifiedBusinessNumber),
            nameof(TaiwanIdentifiers.CitizenDigitalCertificateNumber),
            nameof(TaiwanIdentifiers.ElectronicInvoiceMobileBarCode),
            nameof(TaiwanIdentifiers.ElectronicInvoiceDonateCode),
        ];
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Generate_ManyTimes_EveryResultPassesValidate(string kind)
    {
        // Arrange
        var identifier = Resolve(kind);
        var random = new Random(20261209);

        // Act
        var invalid = Enumerable
            .Range(0, SAMPLES)
            .Select(_ => identifier.Generate(random))
            .Where(x => !identifier.Validate(x))
            .ToList();

        // Assert
        Assert.Empty(invalid);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Generate_SameSeed_ProducesTheSameSequence(string kind)
    {
        // Arrange
        var identifier = Resolve(kind);
        var first = new Random(42);
        var second = new Random(42);

        // Act
        var firstRun = Enumerable.Range(0, 20).Select(_ => identifier.Generate(first)).ToList();
        var secondRun = Enumerable.Range(0, 20).Select(_ => identifier.Generate(second)).ToList();

        // Assert
        Assert.Equal(firstRun, secondRun);
        Assert.True(firstRun.Distinct().Count() > 1);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Generate_WithoutRandom_ReturnsValidValue(string kind)
    {
        // Arrange
        var identifier = Resolve(kind);

        // Act
        var value = identifier.Generate();

        // Assert
        Assert.True(identifier.Validate(value));
    }

    [Fact]
    public void Generate_NullRandom_Throws()
    {
        // Act
        var act = () => TaiwanIdentifiers.UnifiedBusinessNumber.Generate(null!);

        // Assert
        Assert.Throws<ArgumentNullException>(act);
    }

    [Fact]
    public void Generate_UnifiedBusinessNumber_PassesOldRulesToo()
    {
        // Arrange
        var random = new Random(7);

        // Act
        var rejected = Enumerable
            .Range(0, SAMPLES)
            .Select(_ => TaiwanIdentifiers.UnifiedBusinessNumber.Generate(random))
            .Where(x => !TaiwanIdentifiers.UnifiedBusinessNumber.Validate(x, applyOldRules: true))
            .ToList();

        // Assert
        Assert.Empty(rejected);
    }

    [Fact]
    public void Generate_NationalIdentificationCardNumber_IsCitizenFormatCoveringBothGenders()
    {
        // Arrange
        var random = new Random(7);

        // Act
        var values = Enumerable
            .Range(0, SAMPLES)
            .Select(_ => TaiwanIdentifiers.NationalIdentificationCardNumber.Generate(random))
            .ToList();

        // Assert
        Assert.All(values, x => Assert.Matches(@"^[A-Z][12][0-9]{8}\z", x));
        Assert.Equal(['1', '2'], values.Select(x => x[1]).Distinct().OrderBy(x => x));
        Assert.Equal(26, values.Select(x => x[0]).Distinct().Count());
    }

    [Fact]
    public void Generate_DonateCode_CoversEveryAllowedLength()
    {
        // Arrange
        var random = new Random(7);

        // Act
        var lengths = Enumerable
            .Range(0, SAMPLES)
            .Select(_ => TaiwanIdentifiers.ElectronicInvoiceDonateCode.Generate(random).Length)
            .Distinct()
            .OrderBy(x => x);

        // Assert
        Assert.Equal([3, 4, 5, 6, 7], lengths);
    }

    [Fact]
    public void Generate_MobileBarCode_UsesEveryAllowedCharacter()
    {
        // Arrange
        var random = new Random(7);

        // Act
        var characters = Enumerable
            .Range(0, SAMPLES)
            .SelectMany(_ => TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Generate(random).Substring(1))
            .Distinct()
            .Count();

        // Assert：10 個數字、26 個字母，加上 . - +
        Assert.Equal(39, characters);
    }

    [Fact]
    public void Validate_BaseAndRuleOverloads_AgreeOnDefaultRules()
    {
        // Arrange：只符合新規則（可被 5 整除、不可被 10 整除）的統一編號
        const string NEW_RULE_ONLY = "00000011";

        // Act & Assert
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate(NEW_RULE_ONLY));
        Assert.True(TaiwanIdentifiers.UnifiedBusinessNumber.Validate(NEW_RULE_ONLY, applyOldRules: false));
        Assert.False(TaiwanIdentifiers.UnifiedBusinessNumber.Validate(NEW_RULE_ONLY, applyOldRules: true));
    }

    [Fact]
    public void Identifiers_AccessedThroughBaseType_ValidateTheSame()
    {
        // Arrange
        TaiwanIdentifier identifier = TaiwanIdentifiers.NationalIdentificationCardNumber;

        // Act & Assert
        Assert.True(identifier.Validate("Y190290172"));
        Assert.False(identifier.Validate("Y190290173"));
        Assert.False(identifier.Validate(null));
    }

    private static TaiwanIdentifier Resolve(string kind)
    {
        return (TaiwanIdentifier)typeof(TaiwanIdentifiers).GetProperty(kind)!.GetValue(null)!;
    }
}
