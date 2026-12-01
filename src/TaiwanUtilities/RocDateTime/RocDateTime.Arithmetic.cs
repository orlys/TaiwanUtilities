namespace TaiwanUtilities;

using System;

#if NET7_0_OR_GREATER
using System.Numerics;
#endif


partial struct RocDateTime
#if NET7_0_OR_GREATER
    : IAdditionOperators<RocDateTime, TimeSpan, RocDateTime>,
    ISubtractionOperators<RocDateTime, TimeSpan, RocDateTime>,
    ISubtractionOperators<RocDateTime, RocDateTime, TimeSpan>,
    ISubtractionOperators<RocDateTime, DateTime, TimeSpan>,
    ISubtractionOperators<RocDateTime, DateTimeOffset, TimeSpan>
#endif
{

    /// <summary>
    /// 加上一段時間間隔
    /// </summary>
    public static RocDateTime operator +(RocDateTime time, TimeSpan span) => time.Add(span);
    /// <summary>
    /// 減去一段時間間隔
    /// </summary>
    public static RocDateTime operator -(RocDateTime time, TimeSpan span) => time.Add(-span);
    /// <summary>
    /// 計算兩個時間點之間的間隔
    /// </summary>
    public static TimeSpan operator -(RocDateTime left, RocDateTime right) => left.GetRawValue() - right.GetRawValue();
    /// <summary>
    /// 計算兩個時間點之間的間隔
    /// </summary>
    public static TimeSpan operator -(RocDateTime left, DateTime right) => left.GetRawValue() - right;
    /// <summary>
    /// 計算兩個時間點之間的間隔
    /// </summary>
    public static TimeSpan operator -(RocDateTime left, DateTimeOffset right) => left.GetRawValue() - right;
}