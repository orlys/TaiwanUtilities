namespace TaiwanUtilities;

using System;
using System.Text;

using TaiwanUtilities.Internals;

/// <summary>
/// 中文髒話
/// </summary>
public static class ChineseProfanity
{
    /// <summary>
    /// 判斷文字是否包含髒話
    /// </summary>
    /// <remarks>
    /// 只偵測、不修改文字；要遮蔽請用 <see cref="Replace(string?)"/>
    /// </remarks>
    /// <param name="text">要檢查的文字</param>
    /// <returns>包含髒話時為 <see langword="true"/>；<see langword="null"/> 或空白一律為 <see langword="false"/></returns>
    public static bool Contains(string? text)
    {
        return Contains(text, ChineseProfanityMode.Strict);
    }

    /// <summary>
    /// 以指定的模式判斷文字是否包含髒話
    /// </summary>
    /// <param name="text">要檢查的文字</param>
    /// <param name="mode">有歧義的用語怎麼處理</param>
    /// <returns>包含髒話時為 <see langword="true"/>；<see langword="null"/> 或空白一律為 <see langword="false"/></returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="mode"/> 不是已定義的值</exception>
    public static bool Contains(string? text, ChineseProfanityMode mode)
    {
        ThrowIfUndefined(mode);
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var matches = ProfanityAnalyzer.Analyze(text.AsSpan(), mode);
        return matches.Count > 0;
    }

    /// <summary>
    /// 將文字中的髒話以 <see cref="ProfanityReplacementCharacters.WhiteCircle"/> 替換
    /// </summary>
    /// <param name="text">要處理的文字</param>
    /// <returns>遮蔽後的文字，長度與原文相同；輸入為 <see langword="null"/> 時回傳 <see langword="null"/></returns>
    public static string? Replace(string? text)
    {
        return Replace(text, ProfanityReplacementCharacters.WhiteCircle);
    }

    /// <summary>
    /// 將文字中的髒話以指定字元替換
    /// </summary>
    /// <param name="text">要處理的文字</param>
    /// <param name="replaceWith">用來遮蔽髒話的字元，可用 <see cref="ProfanityReplacementCharacters"/></param>
    /// <returns>遮蔽後的文字，長度與原文相同；輸入為 <see langword="null"/> 時回傳 <see langword="null"/></returns>
    public static string? Replace(string? text, char replaceWith)
    {
        return Replace(text, replaceWith, ChineseProfanityMode.Strict);
    }

    /// <summary>
    /// 以指定的模式，將文字中的髒話以 <see cref="ProfanityReplacementCharacters.WhiteCircle"/> 替換
    /// </summary>
    /// <param name="text">要處理的文字</param>
    /// <param name="mode">有歧義的用語怎麼處理</param>
    /// <returns>遮蔽後的文字，長度與原文相同；輸入為 <see langword="null"/> 時回傳 <see langword="null"/></returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="mode"/> 不是已定義的值</exception>
    public static string? Replace(string? text, ChineseProfanityMode mode)
    {
        return Replace(text, ProfanityReplacementCharacters.WhiteCircle, mode);
    }

    /// <summary>
    /// 以指定的模式，將文字中的髒話以指定字元替換
    /// </summary>
    /// <param name="text">要處理的文字</param>
    /// <param name="replaceWith">用來遮蔽髒話的字元，可用 <see cref="ProfanityReplacementCharacters"/></param>
    /// <param name="mode">有歧義的用語怎麼處理</param>
    /// <returns>遮蔽後的文字，長度與原文相同；輸入為 <see langword="null"/> 時回傳 <see langword="null"/></returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="mode"/> 不是已定義的值</exception>
    public static string? Replace(string? text, char replaceWith, ChineseProfanityMode mode)
    {
        ThrowIfUndefined(mode);
        if (string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        var matches = ProfanityAnalyzer.Analyze(text.AsSpan(), mode);
        if (matches.Count == 0)
        {
            return text;
        }

        var sb = new StringBuilder(text);

        // 從後往前替換，避免 index 位移
        for (var i = matches.Count - 1; i >= 0; i--)
        {
            var (index, length) = matches[i];
            sb.Remove(index, length);
            sb.Insert(index, new string(replaceWith, length));
        }

        return sb.ToString();
    }

    private static void ThrowIfUndefined(ChineseProfanityMode mode)
    {
        if (mode is not (ChineseProfanityMode.Strict or ChineseProfanityMode.Lenient))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }
    }
}