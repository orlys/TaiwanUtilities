namespace TaiwanUtilities;

using System;
using System.Diagnostics.CodeAnalysis;

#if NET7_0_OR_GREATER
using System.Numerics;
#endif

partial struct RocDateTime :
#if NET7_0_OR_GREATER
    IComparisonOperators<RocDateTime, RocDateTime, bool>,
    //IComparisonOperators<RocDateTime, DateTime, bool>,
    //IComparisonOperators<RocDateTime, DateTimeOffset, bool>,
    IEqualityOperators<RocDateTime, RocDateTime, bool>,
    //IEqualityOperators<RocDateTime, DateTime, bool>,
    //IEqualityOperators<RocDateTime, DateTimeOffset, bool>,
#endif
    IComparable<RocDateTime>,
    IEquatable<RocDateTime>,
    IComparable
{
    #region Comparable

    /// <inheritdoc/>
    public int CompareTo(object? obj)
    {
        return obj switch
        {
            RocDateTime rdt => CompareTo(rdt),
            DateTime dt => CompareTo(dt),
            DateTimeOffset dto => CompareTo(dto),
            _ => throw new ArgumentException($"{nameof(obj)} is not a {nameof(RocDateTime)}, {nameof(DateTime)} or {nameof(DateTimeOffset)}", nameof(obj))
        };
    }

    /// <inheritdoc/>
    public int CompareTo(RocDateTime other)
    {
        return GetRawValue().CompareTo(other.GetRawValue());
    }

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        return obj switch
        {
            RocDateTime rdt => Equals(rdt),
            DateTime dt => Equals(dt),
            DateTimeOffset dto => Equals(dto),
            _ => base.Equals(obj)
        };
    }

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return HashCode.Combine(GetRawValue());
    }

    /// <inheritdoc/>
    public bool Equals(RocDateTime other)
    {
        return GetRawValue() == other.GetRawValue();
    }

    #endregion



    /// <summary>
    /// 判斷左邊的民國日期時間是否大於右邊
    /// </summary>
    public static bool operator >(RocDateTime left, RocDateTime right) => left.GetRawValue() > right.GetRawValue();
    /// <summary>
    /// 判斷左邊的民國日期時間是否小於右邊
    /// </summary>
    public static bool operator <(RocDateTime left, RocDateTime right) => left.GetRawValue() < right.GetRawValue();
    /// <summary>
    /// 判斷左邊的民國日期時間是否小於或等於右邊
    /// </summary>
    public static bool operator <=(RocDateTime left, RocDateTime right) => left.GetRawValue() <= right.GetRawValue();
    /// <summary>
    /// 判斷左邊的民國日期時間是否大於或等於右邊
    /// </summary>
    public static bool operator >=(RocDateTime left, RocDateTime right) => left.GetRawValue() >= right.GetRawValue();

    //public static bool operator >(RocDateTime left, DateTime right) => left.GetRawValue() > right;
    //public static bool operator <(RocDateTime left, DateTime right) => left.GetRawValue() < right;
    //public static bool operator >=(RocDateTime left, DateTime right) => left.GetRawValue() >= right;
    //public static bool operator <=(RocDateTime left, DateTime right) => left.GetRawValue() <= right;

    //public static bool operator >(RocDateTime left, DateTimeOffset right) => left.GetRawValue() > right;
    //public static bool operator <(RocDateTime left, DateTimeOffset right) => left.GetRawValue() < right;
    //public static bool operator <=(RocDateTime left, DateTimeOffset right) => left.GetRawValue() <= right;
    //public static bool operator >=(RocDateTime left, DateTimeOffset right) => left.GetRawValue() >= right;

    /// <summary>
    /// 判斷兩個民國日期時間是否相等
    /// </summary>
    public static bool operator ==(RocDateTime left, RocDateTime right) => left.GetRawValue() == right.GetRawValue();
    /// <summary>
    /// 判斷兩個民國日期時間是否不相等
    /// </summary>
    public static bool operator !=(RocDateTime left, RocDateTime right) => left.GetRawValue() != right.GetRawValue();

    //public static bool operator ==(RocDateTime left, DateTime right) => left.GetRawValue() == right;
    //public static bool operator !=(RocDateTime left, DateTime right) => left.GetRawValue() != right;

    //public static bool operator ==(RocDateTime left, DateTimeOffset right) => left.GetRawValue() == right;
    //public static bool operator !=(RocDateTime left, DateTimeOffset right) => left.GetRawValue() != right;
}