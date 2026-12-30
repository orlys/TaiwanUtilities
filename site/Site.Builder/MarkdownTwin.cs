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

        // 開啟圍欄的字元與長度，0 表示不在圍欄內
        var fenceChar = '\0';
        var fenceLength = 0;
        var started = false;

        for (var i = h1Index + 1; i < lines.Length; i++)
        {
            var line = lines[i];

            if (started is false && line.Length is 0)
            {
                continue;
            }

            started = true;

            if (fenceLength > 0)
            {
                // 只有同字元、至少同長度、後面沒有其他文字的圍欄才會關閉
                if (TryGetFence(line, out var closeChar, out var closeLength, out var rest) && closeChar == fenceChar && closeLength >= fenceLength && rest.Trim().Length is 0)
                {
                    fenceLength = 0;
                }

                builder.Append(line).Append('\n');
                continue;
            }

            if (TryGetFence(line, out var openChar, out var openLength, out _))
            {
                fenceChar = openChar;
                fenceLength = openLength;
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

    // 圍欄行：縮排至多 3 格，後接 3 個以上相同的 ` 或 ~。
    private static bool TryGetFence(string line, out char fenceChar, out int length, out string rest)
    {
        var trimmed = line.TrimStart(' ');
        fenceChar = trimmed.Length > 0 ? trimmed[0] : '\0';
        length = 0;
        rest = string.Empty;

        if (line.Length - trimmed.Length > 3 || fenceChar is not ('`' or '~'))
        {
            return false;
        }

        while (length < trimmed.Length && trimmed[length] == fenceChar)
        {
            length++;
        }

        rest = trimmed[length..];

        // 反引號圍欄的資訊字串不能含反引號，否則是行內程式碼
        return length >= 3 && (fenceChar is '~' || rest.Contains('`') is false);
    }

    // 行內程式碼：長度相同的反引號串成對才算；找不到配對的反引號串是普通文字。
    private static string RewriteLinks(string line)
    {
        var builder = new StringBuilder();
        var plainStart = 0;
        var i = 0;

        while (i < line.Length)
        {
            if (line[i] != '`')
            {
                i++;
                continue;
            }

            var runStart = i;

            while (i < line.Length && line[i] == '`')
            {
                i++;
            }

            var runLength = i - runStart;
            var closeEnd = FindClosingRun(line, i, runLength);

            if (closeEnd < 0)
            {
                continue;
            }

            builder.Append(InternalLinkPattern().Replace(line[plainStart..runStart], ToTwinLink));
            builder.Append(line, runStart, closeEnd - runStart);
            plainStart = closeEnd;
            i = closeEnd;
        }

        builder.Append(InternalLinkPattern().Replace(line[plainStart..], ToTwinLink));

        return builder.ToString();
    }

    // 從 from 起找長度剛好是 length 的反引號串，回傳它的結尾位置；找不到回傳 -1。
    private static int FindClosingRun(string line, int from, int length)
    {
        var i = from;

        while (i < line.Length)
        {
            if (line[i] != '`')
            {
                i++;
                continue;
            }

            var start = i;

            while (i < line.Length && line[i] == '`')
            {
                i++;
            }

            if (i - start == length)
            {
                return i;
            }
        }

        return -1;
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
