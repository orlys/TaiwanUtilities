namespace Site.Builder;

/// <summary>
/// 解析 Markdown 開頭以 <c>---</c> 包起來的頁首資料（每行 <c>key: value</c>）。
/// </summary>
internal static class FrontMatter
{
    private const string Delimiter = "---";

    /// <summary>
    /// 拆出頁首欄位與內文；內文的換行一律正規化成 <c>\n</c>。
    /// </summary>
    /// <exception cref="FormatException">缺少開頭或結尾的 <c>---</c>，或某行沒有 <c>: </c>。</exception>
    public static (IReadOnlyDictionary<string, string> Fields, string Body) Parse(string text)
    {
        var lines = text.Replace("\r\n", "\n").Split('\n');

        if (lines[0] != Delimiter)
        {
            throw new FormatException("頁首資料必須以 --- 開頭。");
        }

        var end = Array.IndexOf(lines, Delimiter, 1);

        if (end < 0)
        {
            throw new FormatException("頁首資料缺少結尾的 ---。");
        }

        var fields = new Dictionary<string, string>();

        for (var i = 1; i < end; i++)
        {
            var line = lines[i];

            if (line.Length == 0)
            {
                continue;
            }

            var separator = line.IndexOf(": ", StringComparison.Ordinal);

            if (separator < 0)
            {
                throw new FormatException($"頁首資料第 {i + 1} 行缺少「: 」：{line}");
            }

            fields[line[..separator]] = line[(separator + 2)..];
        }

        return (fields, string.Join('\n', lines[(end + 1)..]));
    }
}
