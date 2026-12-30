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
        TableLabel = "表格",
        TwinUrlLabel = "網址：",
        MetaLineFormat = "適用 TaiwanUtilities {0} · 最後更新 {1}",
        SkipLink = "跳到主要內容",
        MainNavLabel = "主選單",
        BreadcrumbLabel = "麵包屑",
        Home = "首頁",
        ApiReference = "API 參考",
        LicenseLine = "程式碼採 MIT 授權；郵遞區號資料依中華郵政「3+3 郵遞區號」公開授權聲明；民國 106 年起的辦公日曆表採 OGDL-Taiwan-1.0。",
        LicenseLinkText = "授權說明",
        ChineseLinkMarker = string.Empty,
        SearchLabel = "搜尋",
        SearchResultsLabel = "搜尋結果",
        SearchResultCountFormat = "{0} 筆結果",
        SearchSingleResult = "1 筆結果",
        SearchNoResults = "沒有結果",
        OgLocale = "zh_TW",
        OgImage = "og-zh.png",
        OgSquareImage = "og-zh-square.png",
        OgImageAlt = "TaiwanUtilities：台灣在地資料的 .NET 工具庫",
    };

    /// <summary>
    /// 英文文字。
    /// </summary>
    public static UiText En { get; } = new()
    {
        CodeLabelPrefix = "Code: ",
        TableLabel = "Table",
        TwinUrlLabel = "URL: ",
        MetaLineFormat = "For TaiwanUtilities {0} · Last updated {1}",
        SkipLink = "Skip to main content",
        MainNavLabel = "Main menu",
        BreadcrumbLabel = "Breadcrumb",
        Home = "Home",
        ApiReference = "API reference",
        LicenseLine = "Code: MIT. Zip code data: Chunghwa Post's open license statement for 3+3 zip codes. Office calendar (2017 onward): OGDL-Taiwan-1.0.",
        LicenseLinkText = "License details",
        ChineseLinkMarker = " (Chinese)",
        SearchLabel = "Search",
        SearchResultsLabel = "Search results",
        SearchResultCountFormat = "{0} results",
        SearchSingleResult = "1 result",
        SearchNoResults = "No results",
        OgLocale = "en_US",
        OgImage = "og-en.png",
        OgSquareImage = "og-en-square.png",
        OgImageAlt = "TaiwanUtilities: Taiwan utilities for .NET",
    };

    /// <summary>
    /// 程式碼區塊 aria-label 的前綴。
    /// </summary>
    public string CodeLabelPrefix { get; private init; } = string.Empty;

    /// <summary>
    /// 可以橫向捲動的表格外框的 aria-label，後面接頁內的表格序號。
    /// </summary>
    public string TableLabel { get; private init; } = string.Empty;

    /// <summary>
    /// Markdown 副本的網址行標籤。
    /// </summary>
    public string TwinUrlLabel { get; private init; } = string.Empty;

    /// <summary>
    /// Markdown 副本的版本與日期行格式，{0} 為主版本、{1} 為日期。
    /// </summary>
    public string MetaLineFormat { get; private init; } = string.Empty;

    /// <summary>
    /// 跳到主要內容連結文字。
    /// </summary>
    public string SkipLink { get; private init; } = string.Empty;

    /// <summary>
    /// 主選單的 aria-label。
    /// </summary>
    public string MainNavLabel { get; private init; } = string.Empty;

    /// <summary>
    /// 麵包屑的 aria-label。
    /// </summary>
    public string BreadcrumbLabel { get; private init; } = string.Empty;

    /// <summary>
    /// 麵包屑的首頁文字。
    /// </summary>
    public string Home { get; private init; } = string.Empty;

    /// <summary>
    /// API 總覽頁在麵包屑裡的文字。
    /// </summary>
    public string ApiReference { get; private init; } = string.Empty;

    /// <summary>
    /// 頁尾授權說明。
    /// </summary>
    public string LicenseLine { get; private init; } = string.Empty;

    /// <summary>
    /// 頁尾授權連結文字。
    /// </summary>
    public string LicenseLinkText { get; private init; } = string.Empty;

    /// <summary>
    /// 連到只有中文的文件時接在連結後面的標註（在連結文字外）；中文頁是空字串。
    /// </summary>
    public string ChineseLinkMarker { get; private init; } = string.Empty;

    /// <summary>
    /// 搜尋框的標籤。
    /// </summary>
    public string SearchLabel { get; private init; } = string.Empty;

    /// <summary>
    /// 搜尋結果清單的 aria-label。
    /// </summary>
    public string SearchResultsLabel { get; private init; } = string.Empty;

    /// <summary>
    /// 搜尋結果筆數的宣告格式，{0} 為筆數；由 search.js 填入。
    /// </summary>
    public string SearchResultCountFormat { get; private init; } = string.Empty;

    /// <summary>
    /// 只有一筆搜尋結果時的宣告（英文的單數）。
    /// </summary>
    public string SearchSingleResult { get; private init; } = string.Empty;

    /// <summary>
    /// 沒有搜尋結果時的宣告。
    /// </summary>
    public string SearchNoResults { get; private init; } = string.Empty;

    /// <summary>
    /// og:locale 值。
    /// </summary>
    public string OgLocale { get; private init; } = string.Empty;

    /// <summary>
    /// 社群預覽圖的檔名。
    /// </summary>
    public string OgImage { get; private init; } = string.Empty;

    /// <summary>
    /// 正方形社群預覽圖的檔名（1200×1200，給 JSON-LD 的 image 與手動貼文用）。
    /// </summary>
    public string OgSquareImage { get; private init; } = string.Empty;

    /// <summary>
    /// 社群預覽圖的替代文字。
    /// </summary>
    public string OgImageAlt { get; private init; } = string.Empty;

    /// <summary>
    /// 依頁面語言取得文字：<c>en</c> 用英文，其餘用繁體中文。
    /// </summary>
    public static UiText For(string language)
    {
        return language is "en" ? En : Zh;
    }
}
