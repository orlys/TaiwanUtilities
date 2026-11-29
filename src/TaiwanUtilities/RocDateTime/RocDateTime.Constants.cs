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
        // 屬性初始化式會比這個建構式的本體先執行，所以相依於這些欄位的屬性一律在這裡指派
        TimeZoneOffset = TimeSpan.FromHours(+8);

        // 民國元年 1 月 1 日
        s_rawEra = new DateTimeOffset(1912, 1, 1, 0, 0, 0, TimeZoneOffset);

        // 民國 999 年的最後一刻
        s_rawMaxValue = new DateTimeOffset(2911, 1, 1, 0, 0, 0, TimeZoneOffset).AddTicks(-1);

        // 民國前 999 年 1 月 1 日
        s_rawMinValue = new DateTimeOffset(913, 1, 1, 0, 0, 0, TimeZoneOffset);

        Era = new RocDateTime(s_rawEra);
        MaxValue = new RocDateTime(s_rawMaxValue);
        MinValue = new RocDateTime(s_rawMinValue);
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
    public static RocDateTime MaxValue { get; }

    /// <summary>
    /// 民國年物件支援的最小值
    /// </summary>
    /// <remarks>
    /// 這個值是西元 0913/01/01 00:00:00（民國前 999 年 1 月 1 日）
    /// </remarks>
    public static RocDateTime MinValue { get; }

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
    public static RocDateTime Era { get; }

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