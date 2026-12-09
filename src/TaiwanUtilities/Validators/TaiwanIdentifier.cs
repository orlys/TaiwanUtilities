namespace TaiwanUtilities;

using System;

using TaiwanUtilities.Internals;

/// <summary>
/// 台灣的一種證號：可以驗證，也可以產生測試用的號碼
/// </summary>
/// <remarks>
/// 各種證號由 <see cref="TaiwanIdentifiers"/> 取得；組件外無法繼承這個類別
/// </remarks>
public abstract class TaiwanIdentifier
{
#if !NET6_0_OR_GREATER
    private static readonly Random s_random = new();
#endif

    private protected TaiwanIdentifier()
    {
    }

    /// <summary>
    /// 驗證號碼是否符合這種證號的規則
    /// </summary>
    /// <remarks>
    /// 只看號碼本身（格式，以及有檢查碼的會驗檢查碼），不會查這個號碼是否真的存在
    /// </remarks>
    /// <param name="input">要驗證的號碼</param>
    /// <returns>符合規則時為 <see langword="true"/>；<see langword="null"/> 或空白一律為 <see langword="false"/></returns>
    public bool Validate(string? input)
    {
        return !string.IsNullOrWhiteSpace(input) && ValidateCore(input!);
    }

    /// <summary>
    /// 隨機產生一個符合規則的號碼
    /// </summary>
    /// <remarks>
    /// 產生的號碼一定能通過 <see cref="Validate(string?)"/>，供測試使用；號碼是隨機的，有可能剛好與真實存在的號碼相同
    /// </remarks>
    /// <returns>符合規則的號碼</returns>
    public string Generate()
    {
#if NET6_0_OR_GREATER
        return GenerateCore(Random.Shared);
#else
        // 舊框架沒有可跨執行緒共用的亂數來源
        lock (s_random)
        {
            return GenerateCore(s_random);
        }
#endif
    }

    /// <summary>
    /// 以指定的亂數來源產生一個符合規則的號碼
    /// </summary>
    /// <remarks>
    /// 傳入以固定種子建立的 <see cref="Random"/> 可以重現相同的號碼序列
    /// </remarks>
    /// <param name="random">亂數來源</param>
    /// <returns>符合規則的號碼</returns>
    /// <exception cref="ArgumentNullException"><paramref name="random"/> 為 <see langword="null"/></exception>
    public string Generate(Random random)
    {
        Guard.ThrowIfNull(random);

        return GenerateCore(random);
    }

    // input 已排除 null 與空白
    private protected abstract bool ValidateCore(string input);

    private protected abstract string GenerateCore(Random random);
}
