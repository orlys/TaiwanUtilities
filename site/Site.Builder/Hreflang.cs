namespace Site.Builder;

/// <summary>
/// 中英文對應頁的配對：hreflang 標註、語言切換與翻譯檢查共用。
/// </summary>
internal static class Hreflang
{
    /// <summary>
    /// 取得頁面的 hreflang 標註；有對應頁的中英文頁回傳同一份：中文、英文、<c>x-default</c> 指向中文。
    /// API 頁、404 與沒有對應頁的頁面回傳空清單。<c>&lt;head&gt;</c> 與 sitemap 都只用這個函式，兩邊才會一致。
    /// </summary>
    public static IReadOnlyList<(string Hreflang, string Url)> For(ContentPage page, IReadOnlyList<ContentPage> pages)
    {
        if (Counterpart(page, pages) is not { } counterpart)
        {
            return [];
        }

        var (chinese, english) = page.Language is "en" ? (counterpart, page) : (page, counterpart);
        var chineseUrl = SiteUrls.ToAbsoluteUrl(chinese.SitePath);

        return
        [
            ("zh-Hant-TW", chineseUrl),
            ("en", SiteUrls.ToAbsoluteUrl(english.SitePath)),
            ("x-default", chineseUrl),
        ];
    }

    /// <summary>
    /// 取得指南頁的另一語言對應頁；API 頁、404 或找不到時回傳 null。
    /// </summary>
    public static ContentPage? Counterpart(ContentPage page, IReadOnlyList<ContentPage> pages)
    {
        if (page.Kind is not PageKind.Guide || CounterpartPath(page) is not { } path)
        {
            return null;
        }

        return pages
            .Where(candidate => candidate.Kind is PageKind.Guide)
            .Where(candidate => string.Equals(candidate.Language, page.Language, StringComparison.Ordinal) is false)
            .FirstOrDefault(candidate => string.Equals(candidate.SitePath, path, StringComparison.Ordinal));
    }

    /// <summary>
    /// 取得對應頁應有的網站路徑：<c>/zipcode</c> 對 <c>/en/zipcode</c>、<c>/</c> 對 <c>/en/</c>；英文頁不在 <c>/en/</c> 底下時回傳 null。
    /// </summary>
    public static string? CounterpartPath(ContentPage page)
    {
        const string ENGLISH_FOLDER = "/en";

        if (page.Language is not "en")
        {
            return ENGLISH_FOLDER + page.SitePath;
        }

        return page.SitePath.StartsWith(ENGLISH_FOLDER + "/", StringComparison.Ordinal)
            ? page.SitePath[ENGLISH_FOLDER.Length..]
            : null;
    }
}
