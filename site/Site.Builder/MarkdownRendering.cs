using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.CustomContainers;
using Markdig.Extensions.Tables;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace Site.Builder;

/// <summary>
/// 標題。
/// </summary>
/// <param name="Level">層級。</param>
/// <param name="Id">明確指定的錨點，沒有則為空字串。</param>
/// <param name="Text">標題文字。</param>
internal sealed record Heading(int Level, string Id, string Text);

/// <summary>
/// 一個 <c>##</c> 或 <c>###</c> 段落，給搜尋索引用。
/// </summary>
/// <param name="Level">層級（2 或 3）。</param>
/// <param name="Id">明確指定的錨點，沒有則為空字串。</param>
/// <param name="Heading">標題文字。</param>
/// <param name="Text">標題之後、下一個同級或更高級標題之前的純文字，空白合併成一個空格。</param>
internal sealed record Section(int Level, string Id, string Heading, string Text);

/// <summary>
/// 轉換結果。
/// </summary>
/// <param name="Html">內文 HTML。</param>
/// <param name="H1">頁面的 H1 文字。</param>
/// <param name="Headings">所有標題。</param>
/// <param name="Sections">每個 <c>##</c>、<c>###</c> 段落的純文字。</param>
/// <param name="Links">內文裡的站內連結（改寫前，含錨點）。</param>
/// <param name="Errors">內容檢查的錯誤，每筆含頁面路徑。</param>
internal sealed record RenderedPage(
    string Html,
    string H1,
    IReadOnlyList<Heading> Headings,
    IReadOnlyList<Section> Sections,
    IReadOnlyList<string> Links,
    IReadOnlyList<string> Errors);

/// <summary>
/// Markdown 轉 HTML，同時檢查內容規則。
/// </summary>
internal static partial class MarkdownRendering
{
    private static readonly HashSet<string> s_containers = new(StringComparer.Ordinal) { "stats", "checksum", "cards" };

    /// <summary>
    /// 建立管線：pipe tables、generic attributes、custom containers，不產生自動識別碼。
    /// </summary>
    public static MarkdownPipeline CreatePipeline()
    {
        return new MarkdownPipelineBuilder()
            .UsePipeTables()
            .UseGenericAttributes()
            .UseCustomContainers()
            .Build();
    }

    /// <summary>
    /// 轉換頁面並回報內容規則的錯誤。
    /// </summary>
    public static RenderedPage Render(ContentPage page, MarkdownPipeline pipeline)
    {
        var document = Markdown.Parse(page.Markdown, pipeline);
        var errors = new List<string>();
        var links = new List<string>();
        var headings = new List<Heading>();

        CheckStructure(page, document, errors, headings);
        CheckBlocks(page, document, errors);
        var sections = BuildSections(document);
        RewriteLinks(document, links);

        var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        var text = UiText.For(page.Language);
        pipeline.Setup(renderer);
        renderer.ObjectRenderers.ReplaceOrAdd<CodeBlockRenderer>(new LabelledCodeBlockRenderer(text));
        renderer.ObjectRenderers.ReplaceOrAdd<HtmlTableRenderer>(new ScrollableTableRenderer(text));
        renderer.Render(document);
        writer.Flush();

        var h1 = headings.FirstOrDefault(heading => heading.Level is 1)?.Text ?? string.Empty;

        return new RenderedPage(writer.ToString(), h1, headings, sections, links, errors);
    }

    private static void CheckStructure(ContentPage page, MarkdownDocument document, List<string> errors, List<Heading> headings)
    {
        foreach (var block in document.Descendants<HeadingBlock>())
        {
            var id = block.TryGetAttributes()?.Id ?? string.Empty;
            var text = GetText(block.Inline);
            headings.Add(new Heading(block.Level, id, text));

            if (block.Level is 2 && id.Length is 0)
            {
                errors.Add($"{page.SitePath}: 「## {text}」沒有 {{#id}} 錨點");
            }
        }

        var h1Count = headings.Count(heading => heading.Level is 1);
        var firstIsH1 = document.FirstOrDefault() is HeadingBlock { Level: 1 };

        if (firstIsH1 is false)
        {
            errors.Add($"{page.SitePath}: 內文第一個區塊必須是「# 」標題");
        }

        if (h1Count > 1)
        {
            errors.Add($"{page.SitePath}: 「# 」標題有 {h1Count} 個，只能有一個");
        }
    }

    private static List<Section> BuildSections(MarkdownDocument document)
    {
        var sections = new List<Section>();
        var blocks = document.ToList();

        for (var index = 0; index < blocks.Count; index++)
        {
            if (blocks[index] is not HeadingBlock { Level: 2 or 3 } heading)
            {
                continue;
            }

            var builder = new StringBuilder();

            for (var next = index + 1; next < blocks.Count; next++)
            {
                if (blocks[next] is HeadingBlock follower && follower.Level <= heading.Level)
                {
                    break;
                }

                AppendPlainText(blocks[next], builder);
            }

            var text = WhitespacePattern().Replace(builder.ToString(), " ").Trim();
            sections.Add(new Section(heading.Level, heading.TryGetAttributes()?.Id ?? string.Empty, GetText(heading.Inline), text));
        }

        return sections;
    }

    private static void AppendPlainText(Block block, StringBuilder builder)
    {
        var leaves = block is LeafBlock leaf ? [leaf] : block.Descendants<LeafBlock>().ToList();

        foreach (var item in leaves)
        {
            if (item is CodeBlock code)
            {
                builder.Append(code.Lines.ToString());
            }
            else
            {
                builder.Append(GetText(item.Inline));
            }

            builder.Append(' ');
        }
    }

    private static void CheckBlocks(ContentPage page, MarkdownDocument document, List<string> errors)
    {
        var labels = new HashSet<string>(StringComparer.Ordinal);

        foreach (var block in document.Descendants())
        {
            switch (block)
            {
                case CustomContainer container when s_containers.Contains(container.Info ?? string.Empty) is false:
                    errors.Add($"{page.SitePath}: 不允許的自訂容器「{container.Info}」");
                    break;

                case CodeBlock code:
                    var label = (code as FencedCodeBlock)?.Arguments?.Trim() ?? string.Empty;

                    if (label.Length is 0)
                    {
                        errors.Add($"{page.SitePath}: 程式碼區塊沒有標籤（寫在語言後面，例如 ```csharp 範例）");
                    }
                    else if (labels.Add(label) is false)
                    {
                        errors.Add($"{page.SitePath}: 程式碼區塊標籤「{label}」重複");
                    }

                    break;

                case HtmlBlock html when HasHiddenAttribute(html.Lines.ToString()):
                    errors.Add($"{page.SitePath}: HTML 帶有 style 或 hidden 屬性");
                    break;
            }
        }

        // generic attributes（{style=...}、{hidden}）不經過原始 HTML，要另外檢查
        foreach (var node in document.Descendants())
        {
            var properties = node.TryGetAttributes()?.Properties;

            if (properties is null)
            {
                continue;
            }

            foreach (var property in properties.Where(property => property.Key is "style" or "hidden"))
            {
                errors.Add($"{page.SitePath}: 屬性「{property.Key}」不允許（style、hidden 會隱藏內容）");
            }
        }

        foreach (var inline in document.Descendants<HtmlInline>())
        {
            if (HasHiddenAttribute(inline.Tag))
            {
                errors.Add($"{page.SitePath}: HTML 帶有 style 或 hidden 屬性");
            }
        }
    }

    private static void RewriteLinks(MarkdownDocument document, List<string> links)
    {
        foreach (var link in document.Descendants<LinkInline>())
        {
            var url = link.Url;

            if (url is null || url.StartsWith('/') is false || url.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            links.Add(url);
            var anchorIndex = url.IndexOf('#');
            var path = anchorIndex < 0 ? url : url[..anchorIndex];
            var anchor = anchorIndex < 0 ? string.Empty : url[anchorIndex..];
            link.Url = SiteUrls.ToHref(path) + anchor;
        }
    }

    private static string GetText(ContainerInline? container)
    {
        var builder = new StringBuilder();

        if (container is null)
        {
            return string.Empty;
        }

        foreach (var inline in container.Descendants())
        {
            switch (inline)
            {
                case LiteralInline literal:
                    builder.Append(literal.Content.ToString());
                    break;
                case CodeInline code:
                    builder.Append(code.Content);
                    break;
            }
        }

        return builder.ToString().Trim();
    }

    private static bool HasHiddenAttribute(string html)
    {
        return HiddenAttributePattern().IsMatch(html);
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespacePattern();

    [GeneratedRegex(@"\s(style|hidden)(\s*=|[\s/>])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HiddenAttributePattern();

    private sealed class LabelledCodeBlockRenderer : HtmlObjectRenderer<CodeBlock>
    {
        private readonly UiText _text;

        public LabelledCodeBlockRenderer(UiText text)
        {
            _text = text;
        }

        protected override void Write(HtmlRenderer renderer, CodeBlock obj)
        {
            var fenced = obj as FencedCodeBlock;
            var label = WebUtility.HtmlEncode(fenced?.Arguments?.Trim() ?? string.Empty);
            var language = WebUtility.HtmlEncode(fenced?.Info ?? string.Empty);

            renderer.EnsureLine();
            // 沒有 role 的 pre 不能用 aria-label 命名；group 能命名又不算地標，API 頁每個成員一個簽章區塊也不會塞滿地標清單
            renderer.Write($"<pre tabindex=\"0\" role=\"group\" aria-label=\"{_text.CodeLabelPrefix}{label}\" data-label=\"{label}\"><code");

            if (language.Length > 0)
            {
                renderer.Write($" class=\"language-{language}\"");
            }

            renderer.Write('>');
            renderer.WriteLeafRawLines(obj, true, true);
            renderer.WriteLine("</code></pre>");
        }
    }

    /// <summary>
    /// 表格外面包一層可以橫向捲動、能用鍵盤聚焦的區塊，手機上表格捲動而整頁不捲動。
    /// 每頁建一個新的渲染器，標籤依頁內順序編號，同一頁的標籤不重複。
    /// </summary>
    private sealed class ScrollableTableRenderer : HtmlTableRenderer
    {
        private readonly UiText _text;
        private int _count;

        public ScrollableTableRenderer(UiText text)
        {
            _text = text;
        }

        protected override void Write(HtmlRenderer renderer, Table table)
        {
            renderer.EnsureLine();
            // 跟程式碼區塊一樣用 group：能命名又不算地標，API 頁幾十個參數表不會塞滿地標清單
            renderer.WriteLine($"<div class=\"table-scroll\" tabindex=\"0\" role=\"group\" aria-label=\"{_text.TableLabel} {++_count}\">");
            base.Write(renderer, table);
            renderer.EnsureLine();
            renderer.WriteLine("</div>");
        }
    }
}
