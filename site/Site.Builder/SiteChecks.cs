namespace Site.Builder;

/// <summary>
/// 建置前的內容檢查，回傳錯誤訊息（空的表示通過）。
/// </summary>
internal static class SiteChecks
{
    /// <summary>
    /// 檢查路徑合法、路徑唯一，且同語言內標題與說明不重複。
    /// </summary>
    public static IReadOnlyList<string> CheckPages(IReadOnlyList<ContentPage> pages)
    {
        var errors = new List<string>();

        foreach (var page in pages.Where(p => SiteUrls.IsValidSitePath(p.SitePath) is false))
        {
            errors.Add($"{page.SourceFile}：網站路徑不合法：{page.SitePath}");
        }

        foreach (var group in pages.GroupBy(p => p.SitePath).Where(g => g.Count() > 1))
        {
            errors.Add($"網站路徑重複：{group.Key}（{string.Join("、", group.Select(p => p.SourceFile))}）");
        }

        foreach (var group in pages.GroupBy(p => (p.Language, p.Title)).Where(g => g.Count() > 1))
        {
            errors.Add($"同一語言內標題重複：{group.Key.Title}（{string.Join("、", group.Select(p => p.SourceFile))}）");
        }

        foreach (var group in pages.GroupBy(p => (p.Language, p.Description)).Where(g => g.Count() > 1))
        {
            errors.Add($"同一語言內說明重複：{group.Key.Description}（{string.Join("、", group.Select(p => p.SourceFile))}）");
        }

        return errors;
    }
}
