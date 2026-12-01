namespace TaiwanUtilities.Benchmarks;

using BenchmarkDotNet.Attributes;

using TaiwanUtilities;

/// <summary>
/// 中文數字與中文貨幣的解析、格式化
/// </summary>
[MemoryDiagnoser]
public class ChineseDecimalBenchmarks
{
    private readonly ChineseNumeric _number = new(123456789m);
    private readonly ChineseNumeric _fraction = new(1234.5678m);
    private readonly ChineseCurrency _amount = new(1234.5m);

    [Benchmark]
    public ChineseNumeric NumericParse_SeventeenCharacters()
    {
        return ChineseNumeric.Parse("壹億貳仟參佰肆拾伍萬陸仟柒佰捌拾玖");
    }

    [Benchmark]
    public ChineseNumeric NumericParse_FiveCharacters()
    {
        return ChineseNumeric.Parse("壹佰貳拾參");
    }

    [Benchmark]
    public bool NumericTryParse_Invalid()
    {
        return ChineseNumeric.TryParse("abc", out _);
    }

    [Benchmark]
    public string NumericToString_TraditionalUppercase()
    {
        return _number.ToString(ChineseNumericFormats.TraditionalUppercase);
    }

    [Benchmark]
    public string NumericToString_WithFraction()
    {
        return _fraction.ToString(ChineseNumericFormats.TraditionalLowercase);
    }

    [Benchmark]
    public string NumericToString_FullWidth()
    {
        return _fraction.ToString(ChineseNumericFormats.FullWidth);
    }

    [Benchmark]
    public ChineseCurrency CurrencyParse()
    {
        return ChineseCurrency.Parse("壹仟貳佰參拾肆元伍角整");
    }

    [Benchmark]
    public string CurrencyToString_Dollar()
    {
        return _amount.ToString(ChineseCurrencyFormats.Dollar);
    }

    [Benchmark]
    public string CurrencyToString_Check()
    {
        return _amount.ToString(ChineseCurrencyFormats.Check);
    }
}
