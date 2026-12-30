namespace Site.Builder;

/// <summary>
/// 把來源檔的文字轉成 <see cref="ContentPage"/>；不碰檔案系統與 git。
/// </summary>
internal static class ContentLoader
{
    /// <summary>
    /// 載入所有內容頁，略過檔名以 <c>_</c> 開頭的檔案。
    /// </summary>
    /// <exception cref="FormatException">必填欄位缺漏或 <c>order</c> 不是整數，訊息含檔名。</exception>
    public static IReadOnlyList<ContentPage> Load(IEnumerable<SourceFile> files, Func<string, DateOnly> lastModified)
    {
        var pages = new List<ContentPage>();

        foreach (var file in files)
        {
            var relativePath = file.RelativePath.Replace('\\', '/');

            if (Path.GetFileName(relativePath).StartsWith('_'))
            {
                continue;
            }

            pages.Add(LoadPage(file, relativePath, lastModified(relativePath)));
        }

        return pages;
    }

    private static ContentPage LoadPage(SourceFile file, string relativePath, DateOnly modified)
    {
        IReadOnlyDictionary<string, string> fields;
        string body;

        try
        {
            (fields, body) = FrontMatter.Parse(file.Text);
        }
        catch (FormatException ex)
        {
            throw new FormatException($"{relativePath}：{ex.Message}", ex);
        }

        var path = Required(fields, "path", relativePath);

        if (int.TryParse(Required(fields, "order", relativePath), out var order) is false)
        {
            throw new FormatException($"{relativePath}：order 必須是整數。");
        }

        var types = fields.TryGetValue("types", out var typeList)
            ? typeList.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : [];

        return new ContentPage(
            path,
            relativePath.StartsWith("en/", StringComparison.Ordinal) ? "en" : "zh-Hant-TW",
            path == "/404" ? PageKind.NotFound : PageKind.Guide,
            Required(fields, "title", relativePath),
            Required(fields, "description", relativePath),
            order,
            fields.GetValueOrDefault("nav"),
            types,
            body,
            relativePath,
            modified);
    }

    private static string Required(IReadOnlyDictionary<string, string> fields, string key, string relativePath)
    {
        return fields.TryGetValue(key, out var value)
            ? value
            : throw new FormatException($"{relativePath}：缺少必填欄位 {key}。");
    }
}
