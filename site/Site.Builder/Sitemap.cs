using System.Net;
using System.Text;

namespace Site.Builder;

/// <summary>
/// 產生 <c>sitemap.xml</c>。
/// </summary>
internal static class Sitemap
{
    /// <summary>
    /// 列出所有要收錄的頁面（不含 404 頁）與最後修改日期。
    /// </summary>
    public static string Create(IReadOnlyList<ContentPage> pages)
    {
        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        builder.Append("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">\n");

        foreach (var page in pages.Where(p => p.Kind is not PageKind.NotFound).OrderBy(p => p.SitePath, StringComparer.Ordinal))
        {
            var url = WebUtility.HtmlEncode(SiteUrls.ToAbsoluteUrl(page.SitePath));
            builder.Append($"<url><loc>{url}</loc><lastmod>{page.LastModified:yyyy-MM-dd}</lastmod></url>\n");
        }

        builder.Append("</urlset>\n");

        return builder.ToString();
    }
}
