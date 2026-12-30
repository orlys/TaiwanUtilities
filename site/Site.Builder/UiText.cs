namespace Site.Builder;

/// <summary>
/// 依頁面語言取用的介面文字。
/// </summary>
internal sealed class UiText
{
    /// <summary>
    /// 繁體中文文字。
    /// </summary>
    public static UiText Zh { get; } = new()
    {
        CodeLabelPrefix = "程式碼：",
        TwinUrlLabel = "網址：",
        MetaLineFormat = "適用 TaiwanUtilities {0} · 最後更新 {1}",
    };

    /// <summary>
    /// 英文文字。
    /// </summary>
    public static UiText En { get; } = new()
    {
        CodeLabelPrefix = "Code: ",
        TwinUrlLabel = "URL: ",
        MetaLineFormat = "For TaiwanUtilities {0} · Last updated {1}",
    };

    /// <summary>
    /// 程式碼區塊 aria-label 的前綴。
    /// </summary>
    public string CodeLabelPrefix { get; private init; } = string.Empty;

    /// <summary>
    /// Markdown 副本的網址行標籤。
    /// </summary>
    public string TwinUrlLabel { get; private init; } = string.Empty;

    /// <summary>
    /// Markdown 副本的版本與日期行格式，{0} 為主版本、{1} 為日期。
    /// </summary>
    public string MetaLineFormat { get; private init; } = string.Empty;

    /// <summary>
    /// 依頁面語言取得文字：<c>en</c> 用英文，其餘用繁體中文。
    /// </summary>
    public static UiText For(string language)
    {
        return language is "en" ? En : Zh;
    }
}
