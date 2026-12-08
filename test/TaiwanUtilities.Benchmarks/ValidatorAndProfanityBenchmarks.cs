namespace TaiwanUtilities.Benchmarks;

using BenchmarkDotNet.Attributes;

using TaiwanUtilities;

/// <summary>
/// 識別碼驗證器與髒話偵測
/// </summary>
[MemoryDiagnoser]
public class ValidatorAndProfanityBenchmarks
{
    private const string CleanSentence = "今天在操場跑步三圈，程式寫這樣乾脆別寫了，晚點再去買晚餐然後回家休息";
    private const string ProfaneSentence = "幹你娘都是說說的而已";

    [Benchmark]
    public bool NationalId_Validate()
    {
        return TaiwanIdentifiers.NationalIdentificationCardNumber.Validate("Y190290172");
    }

    [Benchmark]
    public bool UnifiedBusinessNumber_Validate()
    {
        return TaiwanIdentifiers.UnifiedBusinessNumber.Validate("12345675");
    }

    [Benchmark]
    public bool MobileBarCode_Validate()
    {
        return TaiwanIdentifiers.ElectronicInvoiceMobileBarCode.Validate("/2134567");
    }

    [Benchmark]
    public bool Profanity_Contains_CleanSentence()
    {
        return ChineseProfanity.Contains(CleanSentence);
    }

    [Benchmark]
    public bool Profanity_Contains_ProfaneSentence()
    {
        return ChineseProfanity.Contains(ProfaneSentence);
    }

    [Benchmark]
    public string? Profanity_Replace()
    {
        return ChineseProfanity.Replace(ProfaneSentence, ProfanityReplacementCharacters.HalfWidthAsterisk);
    }
}
