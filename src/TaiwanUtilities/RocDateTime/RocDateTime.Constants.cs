namespace TaiwanUtilities;

using System;
using System.Diagnostics;

#if NET7_0_OR_GREATER
using System.Numerics;
using System.Runtime.Serialization;
#endif

partial struct RocDateTime
#if NET7_0_OR_GREATER
    : IMinMaxValue<RocDateTime>
#endif
{
    static RocDateTime()
    {
        TimeZoneOffset = TimeSpan.FromHours(+8);
        s_rawEra = new DateTimeOffset(ticks: 603052128000000000L, TimeZoneOffset);
        s_rawMaxValue = new DateTimeOffset(ticks: 918306719999999999L, TimeZoneOffset);
        s_rawMinValue = new DateTimeOffset(ticks: 287797536000000001L, TimeZoneOffset);
    }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static readonly DateTimeOffset s_rawEra;
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static readonly DateTimeOffset s_rawMaxValue;
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static readonly DateTimeOffset s_rawMinValue;

    /// <summary>
    /// 設定時間提供者
    /// </summary>
    /// <remarks>
    /// 影響整個行程內所有 <see cref="Now"/> 與 <see cref="Today"/> 的結果，主要供測試替換時間
    /// </remarks>
    /// <param name="timeProvider">新的時間提供者</param>
    /// <exception cref="ArgumentNullException" />
    public static void SetTimeProvider(TimeProvider timeProvider)
    {
        Guard.ThrowIfNull(timeProvider);
        s_timeProvider = timeProvider;
    }

    /// <summary>
    /// 取得時間提供者
    /// </summary>
    public static TimeProvider TimeProvider => s_timeProvider ??= TimeProvider.System;
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static volatile TimeProvider? s_timeProvider;

    /// <summary>
    /// 設定預設的格式字串
    /// </summary>
    /// <remarks>
    /// 影響整個行程內所有未指定格式的 <see cref="ToString()"/> 呼叫
    /// </remarks>
    /// <param name="format">格式字串，見 <see cref="RocDateTimeFormats"/></param>
    /// <exception cref="ArgumentException"><paramref name="format"/> 為 <see langword="null"/> 或空白</exception>
    public static void SetDefaultFormat(string format)
    {
        if (string.IsNullOrWhiteSpace(format))
        {
            throw new ArgumentException("Format cannot be null or whitespace.", nameof(format));
        }
        s_defaultFormat = format;
    }

    /// <summary>
    /// 未指定格式時 <see cref="ToString()"/> 使用的格式字串
    /// </summary>
    /// <remarks>
    /// 預設為 <see cref="RocDateTimeFormats.LongGeneral"/>，可用 <see cref="SetDefaultFormat"/> 變更
    /// </remarks>
    public static string DefaultFormat => s_defaultFormat ??= "G";
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private static volatile string? s_defaultFormat;

    /// <summary>
    /// 民國年物件支援的最大值
    /// </summary>
    /// <remarks>
    /// 這個值是西元 2910/12/31 23:59:59.9999999
    /// </remarks>
    /// 
    public static RocDateTime MaxValue { get; } = new(s_rawMaxValue);

    /// <summary>
    /// 民國年物件支援的最小值
    /// </summary>
    /// <remarks>
    /// 這個值是西元 0912/12/30 12:00:00 0000001
    /// </remarks> 
    public static RocDateTime MinValue { get; } = new(s_rawMinValue);

    /// <summary>
    /// 取得時區偏移量
    /// </summary>
    /// <remarks>
    /// 這個值是 8 小時
    /// </remarks> 
    public static TimeSpan TimeZoneOffset { get; }

    /// <summary>
    /// 民國元年
    /// </summary>
    /// <remarks>
    /// 這個值是西元 1912/01/01 00:00:00 0000000
    /// </remarks> 
    public static RocDateTime Era { get; } = new(s_rawEra);

    /// <summary>
    /// 表示現在時間
    /// </summary>
    public static RocDateTime Now => TimeProvider.GetUtcNow();

    /// <summary>
    /// 表示今日
    /// </summary>
    public static RocDateTime Today => Now.Date;

    /// <summary>
    /// 表示民國年物件的前綴符號。
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private const string BEFORE_ERA_SYMBOL = "^";
    /// <summary>
    /// 數字格式中表示民國前的前綴符號
    /// </summary>
    public static string BeforeEraSymbol => BEFORE_ERA_SYMBOL;
}