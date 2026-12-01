namespace TaiwanUtilities;
#if NET7_0_OR_GREATER
using System.Numerics;
#endif

partial struct ChineseNumeric
#if NET7_0_OR_GREATER
    : IMinMaxValue<ChineseNumeric>
#endif
{
    /// <summary>
    /// 數值 0
    /// </summary>
    public static ChineseNumeric Zero { get; } = new(0m);

    /// <summary>
    /// 可表示的最大值，等於 <see cref="decimal.MaxValue"/>
    /// </summary>
    public static ChineseNumeric MaxValue { get; } = new(decimal.MaxValue);
    /// <summary>
    /// 可表示的最小值，等於 <see cref="decimal.MinValue"/>
    /// </summary>
    public static ChineseNumeric MinValue { get; } = new(decimal.MinValue);
}