using System.Text;
using System.Text.RegularExpressions;

namespace Site.Builder;

/// <summary>
/// 產生頁面的 Markdown 副本：加上網址與版本行，拿掉容器標記與標題錨點，站內連結改成絕對副本網址。
/// </summary>
internal static partial class MarkdownTwin
{
    /// <summary>
    /// 產生副本全文。
    /// </summary>
    /// <param name="page">頁面。</param>
    /// <param name="majorVersion">適用的主版本，例如 <c>3.x</c>。</param>
    public static string Create(ContentPage page, string majorVersion)
    {
        var text = UiText.For(page.Language);
        var lines = page.Markdown.Split('\n');
        var h1Index = Array.FindIndex(lines, line => line.StartsWith("# ", StringComparison.Ordinal));
        var builder = new StringBuilder();

        builder.Append(h1Index < 0 ? $"# {page.Title}" : lines[h1Index]).Append("\n\n");
        builder.Append(text.TwinUrlLabel).Append(SiteUrls.ToAbsoluteUrl(page.SitePath)).Append('\n');
        builder.Append(string.Format(text.MetaLineFormat, majorVersion, page.LastModified.ToString("yyyy-MM-dd"))).Append("\n\n");

        var inFence = false;
        var started = false;

        for (var i = h1Index + 1; i < lines.Length; i++)
        {
            var line = lines[i];

            if (started is false && line.Length is 0)
            {
                continue;
            }

            started = true;

            if (IsFence(line))
            {
                inFence = inFence is false;
                builder.Append(line).Append('\n');
                continue;
            }

            if (inFence)
            {
                builder.Append(line).Append('\n');
                continue;
            }

            if (ContainerMarkerPattern().IsMatch(line))
            {
                continue;
            }

            if (line.StartsWith('#'))
            {
                line = HeadingIdPattern().Replace(line, string.Empty);
            }

            builder.Append(RewriteLinks(line)).Append('\n');
        }

        return builder.ToString().TrimEnd('\n') + "\n";
    }

    private static bool IsFence(string line)
    {
        var trimmed = line.TrimStart();

        return trimmed.StartsWith("```", StringComparison.Ordinal) || trimmed.StartsWith("~~~", StringComparison.Ordinal);
    }

    // shortcut: 以單一反引號切分行內程式碼，不處理雙反引號包住反引號的寫法；內容出現時再改成真正的解析。
    private static string RewriteLinks(string line)
    {
        var parts = line.Split('`');

        for (var i = 0; i < parts.Length; i += 2)
        {
            parts[i] = InternalLinkPattern().Replace(parts[i], ToTwinLink);
        }

        return string.Join('`', parts);
    }

    private static string ToTwinLink(Match match)
    {
        var target = match.Groups[1].Value;
        var anchorIndex = target.IndexOf('#');
        var path = anchorIndex < 0 ? target : target[..anchorIndex];
        var anchor = anchorIndex < 0 ? string.Empty : target[anchorIndex..];

        return $"]({SiteUrls.ToTwinUrl(path)}{anchor})";
    }

    [GeneratedRegex(@"^:::[^\s:]*\s*$")]
    private static partial Regex ContainerMarkerPattern();

    [GeneratedRegex(@"\s*\{#[^}]*\}\s*$")]
    private static partial Regex HeadingIdPattern();

    [GeneratedRegex(@"\]\((/[^)\s]*)\)")]
    private static partial Regex InternalLinkPattern();
}
