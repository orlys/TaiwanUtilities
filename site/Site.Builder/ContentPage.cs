namespace Site.Builder;

/// <summary>
/// 頁面種類。
/// </summary>
internal enum PageKind
{
    Guide,
    Api,
    NotFound,
}

/// <summary>
/// 一頁內容：頁首資料加上去掉頁首的 Markdown 內文。
/// </summary>
/// <param name="SitePath">網站路徑，例如 <c>/zipcode</c>。</param>
/// <param name="Language"><c>zh-Hant-TW</c> 或 <c>en</c>。</param>
/// <param name="Kind">頁面種類。</param>
/// <param name="Title">標題。</param>
/// <param name="Description">頁面說明。</param>
/// <param name="Order">導覽排序。</param>
/// <param name="NavLabel">導覽文字，沒有則為 null。</param>
/// <param name="Types">頁面涵蓋的公開型別。</param>
/// <param name="Markdown">去掉頁首資料的內文。</param>
/// <param name="SourceFile">以 <c>/</c> 分隔的相對來源路徑。</param>
/// <param name="LastModified">最後修改日期。</param>
internal sealed record ContentPage(
    string SitePath,
    string Language,
    PageKind Kind,
    string Title,
    string Description,
    int Order,
    string? NavLabel,
    IReadOnlyList<string> Types,
    string Markdown,
    string SourceFile,
    DateOnly LastModified);

/// <summary>
/// 已讀入的來源檔。
/// </summary>
/// <param name="RelativePath">相對於內容根目錄的路徑。</param>
/// <param name="Text">檔案文字。</param>
internal sealed record SourceFile(string RelativePath, string Text);
