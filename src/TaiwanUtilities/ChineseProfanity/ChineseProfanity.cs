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
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var matches = ProfanityAnalyzer.Analyze(text.AsSpan());
        return matches.Count > 0;
    }

    /// <summary>
    /// 將文字中的髒話以 <see cref="ProfanityReplacementCharacters.WhiteCircle"/> 替換
    /// </summary>
    /// <param name="text"></param>
    /// <returns></returns>
    public static string? Replace(string? text)
    {
        return Replace(text, ProfanityReplacementCharacters.WhiteCircle);
    }

    /// <summary>
    /// 將文字中的髒話以指定字元替換
    /// </summary>
    /// <param name="text"></param>
    /// <param name="replaceWith">要替換髒話的字元</param>
    /// <returns></returns>
    public static string? Replace(string? text, char replaceWith)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        var matches = ProfanityAnalyzer.Analyze(text.AsSpan());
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
}