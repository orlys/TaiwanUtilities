using System.Net;
using System.Text;

namespace Site.Builder;

/// <summary>
/// 產生 <c>sitemap.xml</c>。
/// </summary>
internal static class Sitemap
{
    /// <summary>
    /// 列出所有要收錄的頁面（不含 404 頁）、最後修改日期與 hreflang 對應頁。
    /// </summary>
    public static string Create(IReadOnlyList<ContentPage> pages)
    {
        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        builder.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\" xmlns:xhtml=\"http://www.w3.org/1999/xhtml\">\n");

        foreach (var page in pages.Where(p => p.Kind is not PageKind.NotFound).OrderBy(p => p.SitePath, StringComparer.Ordinal))
        {
            var url = WebUtility.HtmlEncode(SiteUrls.ToAbsoluteUrl(page.SitePath));
            builder.Append($"<url><loc>{url}</loc><lastmod>{page.LastModified:yyyy-MM-dd}</lastmod>");

            foreach (var (hreflang, alternateUrl) in Hreflang.For(page, pages))
            {
                builder.Append($"<xhtml:link rel=\"alternate\" hreflang=\"{hreflang}\" href=\"{WebUtility.HtmlEncode(alternateUrl)}\"/>");
            }

            builder.Append("</url>\n");
        }

        builder.Append("</urlset>\n");

        return builder.ToString();
    }
}
