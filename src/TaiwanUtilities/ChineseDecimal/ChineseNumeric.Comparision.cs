namespace TaiwanUtilities;

using System;
using System.Diagnostics.CodeAnalysis;
/// <summary>
/// 可解析與格式化中文數字的數值型別
/// </summary>
/// <remarks>
/// 內部以 <see cref="decimal"/> 儲存，可與 <see cref="decimal"/> 隱含互轉；格式字串見 <see cref="ChineseNumericFormats"/>
/// </remarks>
partial struct ChineseNumeric :
    IEquatable<ChineseNumeric>,
    IComparable<ChineseNumeric>,
    IComparable
{
    /// <inheritdoc/>
    public override int GetHashCode()
    {
        return HashCode.Combine(typeof(ChineseNumeric), GetRawValue());
    }

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] object? obj)
    {
        return obj is ChineseNumeric cn ? Equals(cn) : base.Equals(obj);
    }



    /// <inheritdoc/>
    public bool Equals(ChineseNumeric other)
    {
        return GetRawValue() == other.GetRawValue();
    }

    /// <inheritdoc/>
    public int CompareTo(ChineseNumeric other)
    {
        return GetRawValue().CompareTo(other.GetRawValue());
    }

    /// <inheritdoc/>
    public int CompareTo(object? obj)
    {
        Guard.ThrowIfNull(obj);

        if (obj is not ChineseNumeric cn)
        {
            throw new ArgumentException($"{nameof(obj)} is not a {nameof(ChineseNumeric)}", nameof(obj));
        }

        return CompareTo(cn);
    }

}