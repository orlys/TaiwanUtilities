namespace TaiwanUtilities.Benchmarks;

using BenchmarkDotNet.Attributes;

using TaiwanUtilities;

/// <summary>
/// 郵遞區號查詢、地址解析與自動完成
/// </summary>
[MemoryDiagnoser]
public class PostalBenchmarks
{
    private PostalAddress _address = default!;

    [GlobalSetup]
    public void Setup()
    {
        _address = PostalAddress.Parse("臺北市信義區市府路1號5樓之3");
    }

    [Benchmark]
    public ZipCodeResult Find_Found()
    {
        return ZipCode.Find("臺北市信義區市府路1號");
    }

    [Benchmark]
    public ZipCodeResult Find_NumberOutsideAnyRule()
    {
        return ZipCode.Find("台北市大安區忠孝東路四段100巷5號3樓之2");
    }

    [Benchmark]
    public ZipCodeResult Find_DistrictOnly()
    {
        return ZipCode.Find("臺北市信義區");
    }

    [Benchmark]
    public ZipCodeResult Find_NotAnAddress()
    {
        return ZipCode.Find("這不是地址");
    }

    [Benchmark]
    public PostalValidationResult ValidateAddress()
    {
        return ZipCode.ValidateAddress("臺北市信義區市府路1號");
    }

    [Benchmark]
    public IReadOnlyList<PostalAddressSuggestion> GetSuggestions_OneMatch()
    {
        return ZipCode.GetSuggestions("台北市信義區市府", 5);
    }

    [Benchmark]
    public IReadOnlyList<PostalAddressSuggestion> GetSuggestions_ManyMatches()
    {
        return ZipCode.GetSuggestions("台北市信義區", 10);
    }

    [Benchmark]
    public IReadOnlyList<PostalAddressSuggestion> GetSuggestions_NoMatch()
    {
        return ZipCode.GetSuggestions("火星市不存在區", 5);
    }

    [Benchmark]
    public string? ToEnglishAddress()
    {
        return PostalAddress.Parse("臺北市中正區忠孝東路一段1號5樓").ToEnglish();
    }

    [Benchmark]
    public PostalAddress Parse()
    {
        return PostalAddress.Parse("臺北市信義區市府路1號5樓之3");
    }

    [Benchmark]
    public bool TryParse_NotAnAddress()
    {
        return PostalAddress.TryParse("hello world", out _);
    }

    [Benchmark]
    public PostalAddressValidation ValidateComponents()
    {
        return _address.ValidateComponents();
    }

    [Benchmark]
    public string? ToEnglish()
    {
        return _address.ToEnglish();
    }
}
