namespace TaiwanUtilities.Benchmarks;

using System.Text.Json;

using BenchmarkDotNet.Attributes;

using TaiwanUtilities;

/// <summary>
/// 民國日期的解析、格式化、假日查詢與 JSON
/// </summary>
[MemoryDiagnoser]
public class RocDateTimeBenchmarks
{
    private readonly RocDateTime _date = new(115, 11, 29, 13, 45, 30);
    private string _json = default!;

    [GlobalSetup]
    public void Setup()
    {
        _json = JsonSerializer.Serialize(_date);
    }

    [Benchmark]
    public RocDateTime Parse_Slashes()
    {
        return RocDateTime.Parse("115/11/29");
    }

    [Benchmark]
    public RocDateTime Parse_ChineseUnits()
    {
        return RocDateTime.Parse("民國115年11月29日");
    }

    [Benchmark]
    public RocDateTime Parse_ChineseNumerals()
    {
        return RocDateTime.Parse("民國一百一十五年十一月二十九日");
    }

    [Benchmark]
    public bool TryParse_Invalid()
    {
        return RocDateTime.TryParse("abc", out _);
    }

    [Benchmark]
    public string ToString_Default()
    {
        return _date.ToString();
    }

    [Benchmark]
    public string ToString_LongDate()
    {
        return _date.ToString(RocDateTimeFormats.LongDate);
    }

    [Benchmark]
    public RocHoliday Holiday()
    {
        return _date.Holiday;
    }

    [Benchmark]
    public string JsonSerialize()
    {
        return JsonSerializer.Serialize(_date);
    }

    [Benchmark]
    public RocDateTime JsonDeserialize()
    {
        return JsonSerializer.Deserialize<RocDateTime>(_json);
    }
}
