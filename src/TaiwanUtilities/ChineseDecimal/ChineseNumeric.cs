
namespace TaiwanUtilities;

using System;
using System.Runtime.CompilerServices;

public readonly partial struct ChineseNumeric
{
    private readonly decimal _value;


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private decimal GetRawValue()
    {
        return _value;
    }

    /// <summary>
    ///
    /// </summary>
    /// <param name="value"></param>
    public ChineseNumeric(decimal value)
    {
        _value = value;
    }

    /// <summary>
    /// 將 <see cref="decimal"/> 直接格式化為中文數字
    /// </summary>
    /// <param name="value">要格式化的數值</param>
    /// <param name="format">格式字串，見 <see cref="ChineseNumericFormats"/></param>
    /// <returns>格式化後的字串</returns>
    public static string ToString(decimal value, string format)
    {
        return new ChineseNumeric(value).ToString(format);
    }
}