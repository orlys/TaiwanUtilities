using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Site.Builder.Api;

namespace Site.Builder;

/// <summary>
/// 組出頁面外框：佔位符填值、<c>&lt;head&gt;</c>、導覽、麵包屑、版本行與頁尾。
/// </summary>
internal static partial class PageLayout
{
    private const string LicensingUrl = "https://github.com/orlys/TaiwanUtilities/blob/main/docs/LICENSING.md";

    /// <summary>
    /// 取得頁面所屬語言的首頁網站路徑。
    /// </summary>
    public static string HomePath(ContentPage page)
    {
        return page.Language is "en" ? "/en/" : "/";
    }

    /// <summary>
    /// 把模板中的 <c>{{名稱}}</c> 換成值；缺值時擲出 <see cref="InvalidOperationException"/>。
    /// </summary>
    public static string Fill(string template, IReadOnlyDictionary<string, string> values)
    {
        return PlaceholderPattern().Replace(template, match =>
        {
            var name = match.Groups[1].Value;

            return values.TryGetValue(name, out var value)
                ? value
                : throw new InvalidOperationException($"模板的佔位符 {{{{{name}}}}} 沒有給值。");
        });
    }

    /// <summary>
    /// 組出 <c>&lt;head&gt;</c> 的內容；有對應頁時加上 hreflang 標註。
    /// </summary>
    public static string BuildHead(ContentPage page, IReadOnlyList<ContentPage> pages, string versionPrefix)
    {
        var text = UiText.For(page.Language);
        var title = Encode(page.Title);
        var description = Encode(page.Description);
        var builder = new StringBuilder();
        builder.Append("<meta charset=\"utf-8\">\n");
        builder.Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">\n");
        builder.Append($"<title>{title}</title>\n");
        builder.Append($"<meta name=\"description\" content=\"{description}\">\n");

        if (page.Kind is PageKind.NotFound)
        {
            builder.Append("<meta name=\"robots\" content=\"noindex\">\n");
        }
        else
        {
            var url = Encode(SiteUrls.ToAbsoluteUrl(page.SitePath));
            builder.Append($"<link rel=\"canonical\" href=\"{url}\">\n");
            builder.Append($"<link rel=\"alternate\" type=\"text/markdown\" href=\"{Encode(SiteUrls.ToTwinUrl(page.SitePath))}\">\n");
        }

        foreach (var (hreflang, alternateUrl) in Hreflang.For(page, pages))
        {
            builder.Append($"<link rel=\"alternate\" hreflang=\"{hreflang}\" href=\"{Encode(alternateUrl)}\">\n");
        }

        builder.Append($"<link rel=\"icon\" type=\"image/svg+xml\" href=\"{SiteUrls.BasePath}/favicon.svg\">\n");
        builder.Append($"<link rel=\"icon\" type=\"image/png\" href=\"{SiteUrls.BasePath}/favicon.png\">\n");
        builder.Append($"<meta property=\"og:title\" content=\"{title}\">\n");
        builder.Append($"<meta property=\"og:description\" content=\"{description}\">\n");
        builder.Append($"<meta property=\"og:url\" content=\"{Encode(SiteUrls.ToAbsoluteUrl(page.SitePath))}\">\n");
        builder.Append("<meta property=\"og:type\" content=\"website\">\n");
        builder.Append($"<meta property=\"og:locale\" content=\"{text.OgLocale}\">\n");
        builder.Append($"<meta property=\"og:image\" content=\"{SiteUrls.BaseUrl}/{text.OgImage}\">\n");
        builder.Append("<meta property=\"og:image:width\" content=\"1200\">\n");
        builder.Append("<meta property=\"og:image:height\" content=\"630\">\n");
        builder.Append($"<meta property=\"og:image:alt\" content=\"{Encode(text.OgImageAlt)}\">\n");
        builder.Append("<meta name=\"twitter:card\" content=\"summary_large_image\">\n");
        builder.Append($"<link rel=\"stylesheet\" href=\"{SiteUrls.BasePath}/assets/site.css\">\n");
        builder.Append($"<script src=\"{SiteUrls.BasePath}/assets/copy.js\" defer></script>\n");
        builder.Append($"<script src=\"{SiteUrls.BasePath}/assets/search.js\" defer></script>\n");

        var jsonLd = JsonLd.ForPage(page, versionPrefix);

        if (jsonLd.Length > 0)
        {
            builder.Append($"<script type=\"application/ld+json\">{jsonLd}</script>\n");
        }

        return builder.ToString();
    }

    /// <summary>
    /// 組出版頭的語言切換：中文頁連到對應的英文頁，英文頁連到對應的中文頁；沒有對應頁（API 頁、404）就連到另一語言的首頁。
    /// 只是一般連結，不依瀏覽器語言自動轉址。
    /// </summary>
    public static string BuildLanguageSwitch(ContentPage page, IReadOnlyList<ContentPage> pages)
    {
        var (language, label, home) = page.Language is "en" ? ("zh-Hant-TW", "中文", "/") : ("en", "English", "/en/");
        var target = Hreflang.Counterpart(page, pages)?.SitePath ?? home;

        return $"<a class=\"lang\" href=\"{Encode(SiteUrls.ToHref(target))}\" hreflang=\"{language}\" lang=\"{language}\">{label}</a>";
    }

    /// <summary>
    /// 組出版頭的搜尋區塊：預設 <c>hidden</c>，由 search.js 顯示；索引跟著頁面語言，介面文字放在 data 屬性給 search.js 用。
    /// </summary>
    /// <remarks>
    /// 結果清單會在框內捲動，瀏覽器會把可捲動的區塊排進 Tab 順序；<c>tabindex="-1"</c> 讓 Tab 直接離開搜尋區塊，選項用方向鍵選。
    /// </remarks>
    public static string BuildSearch(ContentPage page)
    {
        var text = UiText.For(page.Language);
        var index = SiteUrls.ToHref(HomePath(page)) + "search-index.json";

        return $"<div role=\"search\" class=\"search\" hidden data-index=\"{index}\""
            + $" data-count=\"{Encode(text.SearchResultCountFormat)}\" data-one=\"{Encode(text.SearchSingleResult)}\" data-none=\"{Encode(text.SearchNoResults)}\">\n"
            + $"<label for=\"search-input\">{Encode(text.SearchLabel)}</label>\n"
            + "<input id=\"search-input\" type=\"search\" role=\"combobox\" aria-expanded=\"false\" aria-controls=\"search-results\" aria-autocomplete=\"list\" autocomplete=\"off\">\n"
            + $"<ul id=\"search-results\" role=\"listbox\" aria-label=\"{Encode(text.SearchResultsLabel)}\" tabindex=\"-1\" hidden></ul>\n"
            + "<p class=\"sr-only\" aria-live=\"polite\"></p>\n"
            + "</div>\n";
    }

    /// <summary>
    /// 組出主選單：同語言、有導覽文字的頁面，依 <see cref="ContentPage.Order"/> 排序。
    /// </summary>
    public static string BuildNav(IReadOnlyList<ContentPage> pages, ContentPage current)
    {
        var text = UiText.For(current.Language);
        var builder = new StringBuilder();
        builder.Append($"<nav aria-label=\"{Encode(text.MainNavLabel)}\">\n<ul>\n");

        foreach (var page in pages.Where(p => p.NavLabel is not null && p.Language == current.Language).OrderBy(p => p.Order))
        {
            var currentAttribute = page.SitePath == current.SitePath ? " aria-current=\"page\"" : string.Empty;
            builder.Append($"<li><a href=\"{Encode(SiteUrls.ToHref(page.SitePath))}\"{currentAttribute}>{Encode(page.NavLabel!)}</a></li>\n");
        }

        builder.Append("</ul>\n</nav>\n");

        return builder.ToString();
    }

    /// <summary>
    /// 組出麵包屑；首頁與 404 頁回傳空字串。
    /// </summary>
    public static string BuildBreadcrumb(ContentPage page)
    {
        if (page.Kind is PageKind.NotFound || page.SitePath == HomePath(page))
        {
            return string.Empty;
        }

        var trail = BreadcrumbTrail(page);
        var builder = new StringBuilder();
        builder.Append($"<nav aria-label=\"{Encode(UiText.For(page.Language).BreadcrumbLabel)}\">\n<ol>\n");

        foreach (var (name, sitePath) in trail.SkipLast(1))
        {
            builder.Append($"<li><a href=\"{Encode(SiteUrls.ToHref(sitePath))}\">{Encode(name)}</a></li>\n");
        }

        builder.Append($"<li><span aria-current=\"page\">{Encode(trail[^1].Name)}</span></li>\n");
        builder.Append("</ol>\n</nav>\n");

        return builder.ToString();
    }

    /// <summary>
    /// 取得麵包屑的每一層（名稱與網站路徑），最後一層是目前的頁面；頁面上的麵包屑與 JSON-LD 共用。
    /// 功能頁是「首頁 › 頁面標題」，API 頁是「首頁 › API 參考 › 型別名稱」。
    /// </summary>
    public static IReadOnlyList<(string Name, string SitePath)> BreadcrumbTrail(ContentPage page)
    {
        var text = UiText.For(page.Language);
        var trail = new List<(string Name, string SitePath)> { (text.Home, HomePath(page)) };

        if (page.Kind is not PageKind.Api)
        {
            trail.Add((page.Title, page.SitePath));
        }
        else if (page.SitePath == ApiPages.OverviewPath)
        {
            trail.Add((text.ApiReference, page.SitePath));
        }
        else
        {
            // 型別頁的 Types 只有該型別
            trail.Add((text.ApiReference, ApiPages.OverviewPath));
            trail.Add((page.Types[0], page.SitePath));
        }

        return trail;
    }

    /// <summary>
    /// 組出「適用版本、最後更新」行。
    /// </summary>
    public static string BuildMetaLine(ContentPage page, string majorVersion)
    {
        var text = UiText.For(page.Language);
        var date = page.LastModified.ToString("yyyy-MM-dd");
        var time = $"<time datetime=\"{date}\">{date}</time>";

        return $"<p class=\"meta\">{string.Format(text.MetaLineFormat, Encode(majorVersion), time)}</p>";
    }

    /// <summary>
    /// 把版本行插在 <c>&lt;/h1&gt;</c> 之後第一個 <c>&lt;/p&gt;</c> 的後面；沒有段落就插在 <c>&lt;/h1&gt;</c> 後面。
    /// </summary>
    public static string InsertMetaLine(string contentHtml, string metaLineHtml)
    {
        const string H1End = "</h1>";
        const string ParagraphEnd = "</p>";

        var h1 = contentHtml.IndexOf(H1End, StringComparison.Ordinal);

        if (h1 < 0)
        {
            return metaLineHtml + "\n" + contentHtml;
        }

        var afterH1 = h1 + H1End.Length;
        var paragraph = contentHtml.IndexOf(ParagraphEnd, afterH1, StringComparison.Ordinal);
        var insertAt = paragraph < 0 ? afterH1 : paragraph + ParagraphEnd.Length;

        return contentHtml.Insert(insertAt, "\n" + metaLineHtml);
    }

    /// <summary>
    /// 組出頁尾：網址路徑、版本與授權說明。
    /// </summary>
    public static string BuildFooter(ContentPage page, string versionPrefix)
    {
        var text = UiText.For(page.Language);
        var path = SiteUrls.ToAbsoluteUrl(page.SitePath)["https://".Length..];

        return $"<p><span>{Encode(path)}</span> <span>v{Encode(versionPrefix)}</span></p>\n"
            + $"<p>{Encode(text.LicenseLine)} <a href=\"{LicensingUrl}\">{Encode(text.LicenseLinkText)}</a>{Encode(text.ChineseLinkMarker)}</p>\n";
    }

    private static string Encode(string value)
    {
        return WebUtility.HtmlEncode(value);
    }

    [GeneratedRegex(@"\{\{([a-z-]+)\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderPattern();
}
