namespace TaiwanUtilities;

using System;
using System.Data.SqlTypes;

partial struct RocDateTime
{

    /// <summary>
    /// 將 <see cref="DateTimeOffset"/> 隱含轉換為 <see cref="RocDateTime"/>
    /// </summary>
    public static implicit operator RocDateTime(DateTimeOffset dateTimeOffset) => new(dateTimeOffset);
    /// <summary>
    /// 將 <see cref="RocDateTime"/> 隱含轉換為 <see cref="DateTimeOffset"/>
    /// </summary>
    public static implicit operator DateTimeOffset(RocDateTime rocDateTime) => rocDateTime.GetRawValue();

    /// <summary>
    /// 將 <see cref="DateTime"/> 隱含轉換為 <see cref="RocDateTime"/>
    /// </summary>
    public static implicit operator RocDateTime(DateTime dateTime) => new(dateTime);
    /// <summary>
    /// 將 <see cref="RocDateTime"/> 隱含轉換為 <see cref="DateTime"/>
    /// </summary>
    public static implicit operator DateTime(RocDateTime rocDateTime) => rocDateTime.GetRawValue().DateTime;

    /// <summary>
    /// 將 <see cref="SqlDateTime"/> 隱含轉換為 <see cref="RocDateTime"/>
    /// </summary>
    public static implicit operator RocDateTime(SqlDateTime sqlDateTime) => new(sqlDateTime.Value);
    /// <summary>
    /// 將 <see cref="RocDateTime"/> 隱含轉換為 <see cref="SqlDateTime"/>
    /// </summary>
    public static implicit operator SqlDateTime(RocDateTime rocDateTime) => new(rocDateTime);



#if NET6_0_OR_GREATER
    /// <summary>
    /// 解構為西元日期與時間
    /// </summary>
    /// <param name="date">西元日期</param>
    /// <param name="time">時間</param>
    public void Deconstruct(out DateOnly date, out TimeOnly time)
    {
#if NET8_0_OR_GREATER
        (date, time) = GetRawValue().DateTime;
#else
        var dt = GetRawValue();
        date = new DateOnly(dt.Year, dt.Month, dt.Day);
        time = new TimeOnly(dt.Hour, dt.Minute, dt.Second, dt.Millisecond);
#endif
    }
#endif
}