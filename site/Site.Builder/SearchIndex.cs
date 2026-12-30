using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Site.Builder;

/// <summary>
/// 搜尋索引：把頁面與段落攤平成一份給瀏覽器搜尋用的 JSON 陣列。
/// </summary>
internal static class SearchIndex
{
    // 保留中文原字不轉成 \uXXXX，引號與 < > & 也不跳脫成 \uXXXX 以縮小檔案；索引只用 fetch 讀成 JSON，不會內嵌進 HTML
    private static readonly JsonSerializerOptions s_options = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// 建立索引。指南頁與 API 頁都是一筆頁面本身（內文是頁面說明），再加指南頁每個 <c>##</c> 段落、API 頁每個 <c>###</c> 成員各一筆。
    /// </summary>
    public static string Create(IReadOnlyList<(ContentPage Page, RenderedPage Rendered)> pages)
    {
        var entries = new List<Entry>();

        foreach (var (page, rendered) in pages)
        {
            if (page.Kind is not (PageKind.Guide or PageKind.Api))
            {
                continue;
            }

            // 頁面本身排在段落前面，查型別名稱時型別頁會是第一筆
            var href = SiteUrls.ToHref(page.SitePath);
            entries.Add(new Entry(page.Title, string.Empty, href, page.Description));
            entries.AddRange(ToEntries(page, href, rendered, page.Kind is PageKind.Guide ? 2 : 3));
        }

        return JsonSerializer.Serialize(entries, s_options);
    }

    private static IEnumerable<Entry> ToEntries(ContentPage page, string href, RenderedPage rendered, int level)
    {
        return rendered.Sections
            .Where(section => section.Level == level)
            .Select(section => new Entry(page.Title, section.Heading, section.Id.Length is 0 ? href : $"{href}#{section.Id}", section.Text));
    }

    private sealed record Entry(
        [property: JsonPropertyName("p")] string Page,
        [property: JsonPropertyName("h")] string Heading,
        [property: JsonPropertyName("u")] string Url,
        [property: JsonPropertyName("x")] string Text);
}
