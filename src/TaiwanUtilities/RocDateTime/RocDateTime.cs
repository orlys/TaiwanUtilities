namespace TaiwanUtilities;

using System;
using System.Runtime.CompilerServices;

/// <summary>
/// 表示民國年日期時間結構。
/// </summary>
public readonly partial struct RocDateTime
{
    /// <summary>
    /// 已經偏移過後的民國年時間
    /// </summary>

    private readonly DateTimeOffset _value;

    private DateTimeOffset GetRawValue()
    {
        if (_value == default(DateTimeOffset))
        {
            return s_rawEra;
        }
        return _value;
    }

    #region Operations
    /// <summary>
    /// 回傳加上指定刻度數後的新值
    /// </summary>
    /// <param name="ticks">要加上的刻度數（100 奈秒為一刻度），可為負值</param>
    /// <returns>計算後的新 <see cref="RocDateTime"/></returns>
    public RocDateTime AddTicks(long ticks) => GetRawValue().AddTicks(ticks);
    /// <summary>
    /// 回傳加上指定毫秒數後的新值
    /// </summary>
    /// <param name="milliseconds">要加上的毫秒數，可為負值</param>
    /// <returns>計算後的新 <see cref="RocDateTime"/></returns>
    public RocDateTime AddMilliseconds(double milliseconds) => GetRawValue().AddMilliseconds(milliseconds);
    /// <summary>
    /// 回傳加上指定秒數後的新值
    /// </summary>
    /// <param name="seconds">要加上的秒數，可為負值</param>
    /// <returns>計算後的新 <see cref="RocDateTime"/></returns>
    public RocDateTime AddSeconds(double seconds) => GetRawValue().AddSeconds(seconds);
    /// <summary>
    /// 回傳加上指定分鐘數後的新值
    /// </summary>
    /// <param name="minutes">要加上的分鐘數，可為負值</param>
    /// <returns>計算後的新 <see cref="RocDateTime"/></returns>
    public RocDateTime AddMinutes(double minutes) => GetRawValue().AddMinutes(minutes);
    /// <summary>
    /// 回傳加上指定小時數後的新值
    /// </summary>
    /// <param name="hours">要加上的小時數，可為負值</param>
    /// <returns>計算後的新 <see cref="RocDateTime"/></returns>
    public RocDateTime AddHours(double hours) => GetRawValue().AddHours(hours);
    /// <summary>
    /// 回傳加上指定天數後的新值
    /// </summary>
    /// <param name="days">要加上的天數，可為負值</param>
    /// <returns>計算後的新 <see cref="RocDateTime"/></returns>
    public RocDateTime AddDays(double days) => GetRawValue().AddDays(days);
    /// <summary>
    /// 回傳加上指定月數後的新值
    /// </summary>
    /// <param name="months">要加上的月數，可為負值</param>
    /// <returns>計算後的新 <see cref="RocDateTime"/></returns>
    public RocDateTime AddMonths(int months) => GetRawValue().AddMonths(months);
    /// <summary>
    /// 回傳加上指定年數後的新值
    /// </summary>
    /// <param name="years">要加上的年數，可為負值</param>
    /// <returns>計算後的新 <see cref="RocDateTime"/></returns>
    public RocDateTime AddYears(int years) => GetRawValue().AddYears(years);
    /// <summary>
    /// 回傳加上指定時間間隔後的新值
    /// </summary>
    /// <param name="span">要加上的時間間隔，可為負值</param>
    /// <returns>計算後的新 <see cref="RocDateTime"/></returns>
    public RocDateTime Add(TimeSpan span) => GetRawValue().Add(span);

    #endregion


    /// <summary>
    /// 轉換為臺北時間（UTC+8）的 <see cref="DateTime"/>
    /// </summary>
    /// <returns>對應的西元日期時間</returns>
    public DateTime ToDateTime() => GetRawValue().DateTime;
    /// <summary>
    /// 轉換為位移 +08:00 的 <see cref="DateTimeOffset"/>
    /// </summary>
    /// <returns>對應的西元日期時間</returns>
    public DateTimeOffset ToDateTimeOffset() => GetRawValue();
    /// <summary>
    /// 由 <see cref="DateTime"/> 建立民國日期時間
    /// </summary>
    /// <param name="dt">西元日期時間</param>
    /// <returns>對應的民國日期時間</returns>
    public static RocDateTime From(DateTime dt) => new RocDateTime(dt);
    /// <summary>
    /// 由 <see cref="DateTimeOffset"/> 建立民國日期時間
    /// </summary>
    /// <param name="dto">西元日期時間</param>
    /// <returns>對應的民國日期時間</returns>
    public static RocDateTime From(DateTimeOffset dto) => new RocDateTime(dto);

    /// <summary>
    /// 由 <see cref="DateTime"/> 建立民國日期時間
    /// </summary>
    /// <param name="dt">西元日期時間；可為 <see langword="null"/></param>
    /// <returns>對應的民國日期時間；輸入為 <see langword="null"/> 時回傳 <see langword="null"/></returns>
    public static RocDateTime? From(DateTime? dt) => dt.HasValue ? new RocDateTime(dt.Value) : null;
    /// <summary>
    /// 由 <see cref="DateTimeOffset"/> 建立民國日期時間
    /// </summary>
    /// <param name="dto">西元日期時間；可為 <see langword="null"/></param>
    /// <returns>對應的民國日期時間；輸入為 <see langword="null"/> 時回傳 <see langword="null"/></returns>
    public static RocDateTime? From(DateTimeOffset? dto) => dto.HasValue ? new RocDateTime(dto.Value) : null;

    #region Properties



    /// <summary>
    /// 日期時間是否為民國元年前。
    /// </summary>
    public bool IsBeforeEra
    {
        get
        {
            return GetRawValue() < Era.GetRawValue();
        }
    }


    /// <summary>
    /// 民國年；民國前為負值（民國前 1 年為 <c>-1</c>），沒有 0 年
    /// </summary>
    /// <remarks>
    /// 與建構式的 <c>year</c> 參數一致，可直接用 <see cref="Year"/>、<see cref="Month"/>、<see cref="Day"/> 重建同一天
    /// </remarks>
    public int Year
    {
        get
        {
            return IsBeforeEra ? -YearMagnitude : YearMagnitude;
        }
    }

    // 不帶正負號的年數，格式化時搭配「民前」等前綴使用
    private int YearMagnitude
    {
        get
        {
            return YearConversion.EraToMinguo(GetRawValue().Year);
        }
    }
    /// <summary>
    /// 月份（1 至 12）
    /// </summary>
    public int Month => GetRawValue().Month;
    /// <summary>
    /// 日（1 至 31）
    /// </summary>
    public int Day => GetRawValue().Day;
    /// <summary>
    /// 時（0 至 23）
    /// </summary>
    public int Hour => GetRawValue().Hour;
    /// <summary>
    /// 分（0 至 59）
    /// </summary>
    public int Minute => GetRawValue().Minute;
    /// <summary>
    /// 秒（0 至 59）
    /// </summary>
    public int Second => GetRawValue().Second;
    /// <summary>
    /// 毫秒（0 至 999）
    /// </summary>
    public int Millisecond => GetRawValue().Millisecond;

    /// <summary>
    /// 以西元紀年計算的刻度數，與 <see cref="DateTimeOffset.Ticks"/> 相同
    /// </summary>
    public long Ticks => GetRawValue().Ticks;

    /// <summary>
    /// 表示今日。
    /// </summary>
    public RocDateTime Date => GetRawValue().Date;

    /// <summary>
    /// 表示一週中的星期名稱。
    /// </summary>
    public DayOfWeek DayOfWeek => GetRawValue().DayOfWeek;

    /// <summary>
    /// 表示一天的時間
    /// </summary>
    public TimeSpan TimeOfDay => GetRawValue().TimeOfDay;

    /// <summary>
    /// 取得該日期的國定假日資訊
    /// </summary>
    public RocHoliday Holiday => RocHolidayDataSet.GetHoliday(this);


    #endregion



    #region Constructors


    /// <summary>
    /// 透過年月日建立新的民國年物件實體。
    /// </summary>
    /// <param name="year">民國年。此值介於 -999 至 999。此值基於 1，故不支援 0。</param>
    /// <param name="month">月份。此值介於 1 至 12。</param>
    /// <param name="day">日期。此值介於 1 至 31。</param>
    /// <exception cref="ArgumentOutOfRangeException" />
    public RocDateTime(int year, int month, int day)
        : this(year, month, day, 0, 0, 0, 0)
    {
    }

    /// <summary>
    /// 透過年月日以及時分秒建立新的民國年物件實體。
    /// </summary>
    /// <param name="year">民國年。此值介於 -999 至 999。此值基於 1，故不支援 0。</param>
    /// <param name="month">月份。此值介於 1 至 12。</param>
    /// <param name="day">日期。此值介於 1 至 31。</param>
    /// <param name="hour">時刻。此值介於 0 至 23。</param>
    /// <param name="minute">分鐘。此值介於 0 至 59。</param>
    /// <param name="second">秒數。此值介於 0 至 59。</param>
    /// <exception cref="ArgumentOutOfRangeException" />
    public RocDateTime(int year, int month, int day, int hour, int minute, int second)
        : this(year, month, day, hour, minute, second, 0)
    {
    }

    /// <summary>
    /// </summary>
    /// <param name="year">民國年。此值介於 -999 至 999。此值基於 1，故不支援 0。</param>
    /// <param name="month">月份。此值介於 1 至 12。</param>
    /// <param name="day">日期。此值介於 1 至 31。</param>
    /// <param name="hour">時刻。此值介於 0 至 23。</param>
    /// <param name="minute">分鐘。此值介於 0 至 59。</param>
    /// <param name="second">秒數。此值介於 0 至 59。</param>
    /// <param name="millisecond">毫秒數。此值介於 0 至 999。</param>
    /// <exception cref="ArgumentOutOfRangeException" />
    public RocDateTime(int year, int month, int day, int hour, int minute, int second, int millisecond)
    {
        if (year == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(year), year, "民國年不支援 0，此值基於 1。");
        }

        ThrowIfOutOfRange(-999, 999, year);
        ThrowIfOutOfRange(1, 12, month);
        ThrowIfOutOfRange(1, 31, day);
        ThrowIfOutOfRange(0, 23, hour);
        ThrowIfOutOfRange(0, 59, minute);
        ThrowIfOutOfRange(0, 59, second);
        ThrowIfOutOfRange(0, 999, millisecond);

        try
        {
            _value = new DateTimeOffset(
                year: YearConversion.MinguoToEra(minGuoYear: year),
                month,
                day,
                hour,
                minute,
                second,
                millisecond,
                offset: TimeZoneOffset);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw;
        }


        static void ThrowIfOutOfRange(int min, int max, int value, [CallerArgumentExpression(nameof(value))] string? paramName = default)
        {
            if (value < min || value > max)
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"The {paramName} must be between '{min}' and '{max}'.");
            }
        }
    }


    /// <summary>
    /// 直接透過西元年建立新的民國年物件實體。
    /// </summary>
    /// <param name="dt">西元年。</param>
    /// <exception cref="ArgumentOutOfRangeException" />
    private RocDateTime(DateTime dt)
        : this(Normalize(dt))
    {
    }

    // RocDateTime 一律是臺北時間（UTC+8）：
    // Utc 與 Local 先換算成絕對時間；Unspecified 沒有時區資訊，直接當成臺北的牆上時間，
    // 不讀執行機器的時區，否則同一段程式在 UTC 的伺服器上會得到不同的日期
    private static DateTimeOffset Normalize(DateTime dt)
    {
        return dt.Kind switch
        {
            DateTimeKind.Utc => new DateTimeOffset(dt).ToOffset(TimeZoneOffset),
            DateTimeKind.Local => new DateTimeOffset(dt.ToUniversalTime()).ToOffset(TimeZoneOffset),
            _ => new DateTimeOffset(dt.Ticks, TimeZoneOffset),
        };
    }
    /// <summary>
    /// 建立新的民國年物件實體。
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException" />
    private RocDateTime(DateTimeOffset dateTimeOffset)
    {
        var dt = dateTimeOffset.ToUniversalTime().ToOffset(TimeZoneOffset);

        ThrowIfOutOfRange(s_rawMinValue, s_rawMaxValue, dt);

        _value = dt;

        static void ThrowIfOutOfRange(DateTimeOffset min, DateTimeOffset max, DateTimeOffset value, [CallerArgumentExpression(nameof(value))] string? paramName = default)
        {
            if (value < min || value > max)
            {
                throw new ArgumentOutOfRangeException(paramName, value, $"The {paramName} must be between '{min}' and '{max}'.");
            }
        }
    }
    //private static DateTimeOffset Normalize(DateTimeOffset dt)
    //{
    //    if (dt is DateTimeKind.Local)
    //    {
    //        return new DateTimeOffset(dt.ToUniversalTime(), TimeZoneOffset);
    //    }
    //    else if (dt.Kind is DateTimeKind.Utc)
    //    {
    //        return new DateTimeOffset(dt, TimeZoneOffset);
    //    }
    //    else
    //    {
    //        return new DateTimeOffset(dt, TimeZoneOffset);
    //    }
    //}
    #endregion



    private static class YearConversion
    {

        private const int ERA_YEAR_OFFSET = 1911;

        public static int EraToMinguo(int eraYear)
        {
            var value = eraYear > ERA_YEAR_OFFSET
                ? eraYear - ERA_YEAR_OFFSET
                : 1 + ERA_YEAR_OFFSET - eraYear;
            return value;
        }
        public static int MinguoToEra(int minGuoYear)
        {
            // 民國前一年為 1911, 民國一(元)年為 1912
            var value = minGuoYear + ERA_YEAR_OFFSET + (minGuoYear < 1 ? 1 : 0);
            return value;
        }


    }
}