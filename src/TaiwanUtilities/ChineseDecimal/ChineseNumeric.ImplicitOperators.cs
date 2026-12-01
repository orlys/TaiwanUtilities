namespace TaiwanUtilities;

partial struct ChineseNumeric
{
    /// <summary>
    /// 將 <see cref="ChineseNumeric"/> 隱含轉換為 <see cref="decimal"/>
    /// </summary>
    public static implicit operator decimal(ChineseNumeric chineseNumeric)
    {
        return chineseNumeric.GetRawValue();
    }

    /// <summary>
    /// 將 <see cref="decimal"/> 隱含轉換為 <see cref="ChineseNumeric"/>
    /// </summary>
    public static implicit operator ChineseNumeric(decimal value)
    {
        return new(value);
    }

}