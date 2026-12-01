namespace TaiwanUtilities;

/// <summary>
/// 有歧義的用語（可以是髒話，也可以是一般用法）在看不出是哪一種時怎麼處理
/// </summary>
/// <remarks>
/// 只影響有歧義的用語；明確的髒話與明確的一般用法在兩種模式下結果相同。
/// <see cref="Strict"/> 命中的範圍一定包含 <see cref="Lenient"/> 命中的範圍
/// </remarks>
public enum ChineseProfanityMode
{
    /// <summary>
    /// 寧可錯殺：看不出來時當成髒話。漏掉的少，但會遮到一些正常句子（例如「這件事誰來幹」）
    /// </summary>
    Strict,

    /// <summary>
    /// 寬鬆：有證據顯示是髒話才遮蔽。遮到正常句子的機會低，但會漏掉沒有明顯標記的罵法
    /// </summary>
    Lenient,
}
