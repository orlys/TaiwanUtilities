using System.Net;
using System.Text;
using System.Text.RegularExpressions;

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
    /// 組出 <c>&lt;head&gt;</c> 的內容。
    /// </summary>
    public static string BuildHead(ContentPage page, string versionPrefix)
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

        var jsonLd = JsonLd.ForPage(page, versionPrefix);

        if (jsonLd.Length > 0)
        {
            builder.Append($"<script type=\"application/ld+json\">{jsonLd}</script>\n");
        }

        return builder.ToString();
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

        var text = UiText.For(page.Language);

        return $"<nav aria-label=\"{Encode(text.BreadcrumbLabel)}\">\n<ol>\n"
            + $"<li><a href=\"{Encode(SiteUrls.ToHref(HomePath(page)))}\">{Encode(text.Home)}</a></li>\n"
            + $"<li><span aria-current=\"page\">{Encode(page.Title)}</span></li>\n"
            + "</ol>\n</nav>\n";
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
            + $"<p>{Encode(text.LicenseLine)} <a href=\"{LicensingUrl}\">{Encode(text.LicenseLinkText)}</a></p>\n";
    }

    private static string Encode(string value)
    {
        return WebUtility.HtmlEncode(value);
    }

    [GeneratedRegex(@"\{\{([a-z-]+)\}\}", RegexOptions.CultureInvariant)]
    private static partial Regex PlaceholderPattern();
}
