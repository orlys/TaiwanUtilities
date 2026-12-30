using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Syntax;
using Site.Builder.Api;

namespace Site.Builder;

/// <summary>
/// 建置前的內容檢查，回傳錯誤訊息（空的表示通過）。
/// </summary>
internal static partial class SiteChecks
{
    private const int ScriptBudgetBytes = 5120;
    private const int LlmsFullBudgetBytes = 204_800;

    // 程式碼區塊的語言；這種區塊是各語言自己寫的提示詞，不做中英對照檢查
    private const string PromptLanguage = "prompt";

    private static readonly string[] s_aiDirectives =
    [
        "ignore previous",
        "ignore all previous",
        "disregard previous",
        "AI 助手請",
        "AI助手請",
        "給 AI 的指示",
        "as an AI",
        "you are an AI",
        "system prompt",
    ];

    /// <summary>
    /// 檢查路徑合法、路徑唯一，且同語言內標題與說明不重複。
    /// </summary>
    public static IReadOnlyList<string> CheckPages(IReadOnlyList<ContentPage> pages)
    {
        var errors = new List<string>();

        foreach (var page in pages.Where(p => SiteUrls.IsValidSitePath(p.SitePath) is false))
        {
            errors.Add($"{page.SourceFile}：網站路徑不合法：{page.SitePath}");
        }

        foreach (var page in pages.Where(p => string.IsNullOrWhiteSpace(p.Title) || string.IsNullOrWhiteSpace(p.Description)))
        {
            errors.Add($"{page.SourceFile}：缺少標題或說明");
        }

        foreach (var group in pages.GroupBy(p => p.SitePath).Where(g => g.Count() > 1))
        {
            errors.Add($"網站路徑重複：{group.Key}（{string.Join("、", group.Select(p => p.SourceFile))}）");
        }

        foreach (var group in pages.GroupBy(p => (p.Language, p.Title)).Where(g => g.Count() > 1))
        {
            errors.Add($"同一語言內標題重複：{group.Key.Title}（{string.Join("、", group.Select(p => p.SourceFile))}）");
        }

        foreach (var group in pages.GroupBy(p => (p.Language, p.Description)).Where(g => g.Count() > 1))
        {
            errors.Add($"同一語言內說明重複：{group.Key.Description}（{string.Join("、", group.Select(p => p.SourceFile))}）");
        }

        return errors;
    }

    /// <summary>
    /// 檢查型別對照：每個公開的非巢狀型別剛好出現在一個中文指南頁的 <c>types</c>，<c>types</c> 裡的每個名稱都是公開型別。
    /// </summary>
    public static IReadOnlyList<string> CheckTypeMapping(Assembly assembly, IReadOnlyList<ContentPage> guidePages)
    {
        var errors = new List<string>();
        var typeNames = ApiPages.PublicTypes(assembly).Select(type => type.Name).ToList();
        var guides = guidePages.Where(p => p.Kind is PageKind.Guide && p.Language is "zh-Hant-TW").ToList();

        foreach (var page in guides)
        {
            foreach (var name in page.Types.Where(name => typeNames.Contains(name) is false))
            {
                errors.Add($"{page.SourceFile}：types 裡的 {name} 不是 TaiwanUtilities 的公開型別");
            }
        }

        foreach (var name in typeNames)
        {
            var mapped = guides.Where(p => p.Types.Contains(name)).ToList();

            if (mapped.Count is 0)
            {
                errors.Add($"型別 {name} 沒有出現在任何中文指南頁的 types，API 頁連不回介紹頁");
            }
            else if (mapped.Count > 1)
            {
                errors.Add($"型別 {name} 出現在多個中文指南頁的 types：{string.Join("、", mapped.Select(p => p.SourceFile))}");
            }
        }

        return errors;
    }

    /// <summary>
    /// 檢查翻譯：每個中文指南頁都有英文頁、每個英文頁都有中文頁（404 與 API 頁除外）。
    /// </summary>
    public static IReadOnlyList<string> CheckTranslations(IReadOnlyList<ContentPage> pages)
    {
        var errors = new List<string>();

        foreach (var page in pages.Where(p => p.Kind is PageKind.Guide))
        {
            if (Hreflang.Counterpart(page, pages) is not null)
            {
                continue;
            }

            if (Hreflang.CounterpartPath(page) is not { } path)
            {
                errors.Add($"{page.SourceFile}：英文頁的網站路徑要放在 /en/ 底下：{page.SitePath}");
            }
            else if (page.Language is "en")
            {
                errors.Add($"{page.SourceFile}：英文頁 {page.SitePath} 沒有對應的中文頁 {path}");
            }
            else
            {
                errors.Add($"{page.SourceFile}：中文頁 {page.SitePath} 沒有對應的英文頁 {path}");
            }
        }

        return errors;
    }

    /// <summary>
    /// 檢查每對中英文頁的程式碼區塊：數量相同，且每個區塊去掉每行 <c>//</c> 之後的部分後內容相同，
    /// 這樣 <c>SiteSampleTests</c> 一份斷言就涵蓋兩種語言。
    /// 語言為 <c>prompt</c> 的區塊是給人複製的提示詞，各語言本來就不同，不比對也不計數。
    /// </summary>
    public static IReadOnlyList<string> CheckCodeParity(IReadOnlyList<ContentPage> pages)
    {
        var errors = new List<string>();
        var pipeline = MarkdownRendering.CreatePipeline();

        foreach (var english in pages.Where(p => p.Kind is PageKind.Guide).Where(p => p.Language is "en"))
        {
            // 沒有對應頁由 CheckTranslations 回報
            if (Hreflang.Counterpart(english, pages) is not { } chinese)
            {
                continue;
            }

            var expected = CodeWithoutComments(chinese.Markdown, pipeline);
            var actual = CodeWithoutComments(english.Markdown, pipeline);

            if (actual.Count != expected.Count)
            {
                errors.Add($"{english.SourceFile}：程式碼區塊有 {actual.Count} 個，{chinese.SourceFile} 有 {expected.Count} 個");

                continue;
            }

            for (var index = 0; index < actual.Count; index++)
            {
                if (string.Equals(actual[index], expected[index], StringComparison.Ordinal) is false)
                {
                    errors.Add($"{english.SourceFile}：第 {index + 1} 個程式碼區塊去掉 // 註解後跟 {chinese.SourceFile} 不同");
                }
            }
        }

        return errors;
    }

    /// <summary>
    /// 檢查輸出：連結與錨點、自家網址、對 AI 下指令的句子、JavaScript 與 llms-full.txt 的大小。
    /// </summary>
    /// <param name="textFiles">文字檔內容，key 是以 <c>/</c> 分隔的輸出相對路徑。</param>
    /// <param name="allFiles">輸出的所有檔案路徑。</param>
    public static IReadOnlyList<string> CheckOutput(IReadOnlyDictionary<string, string> textFiles, IReadOnlySet<string> allFiles)
    {
        var errors = new List<string>();

        foreach (var (path, text) in textFiles.OrderBy(f => f.Key, StringComparer.Ordinal))
        {
            CheckOwnUrls(path, text, errors);

            foreach (var directive in s_aiDirectives.Where(d => text.Contains(d, StringComparison.OrdinalIgnoreCase)))
            {
                errors.Add($"{path}：出現對 AI 下指令的句子：{directive}");
            }

            if (path.EndsWith(".html", StringComparison.Ordinal))
            {
                CheckLinks(path, text, textFiles, allFiles, errors);
            }
        }

        var scriptBytes = textFiles
            .Where(f => f.Key.StartsWith("assets/", StringComparison.Ordinal) && f.Key.EndsWith(".js", StringComparison.Ordinal))
            .Sum(f => Encoding.UTF8.GetByteCount(f.Value));

        if (scriptBytes > ScriptBudgetBytes)
        {
            errors.Add($"assets/ 底下的 JavaScript 共 {scriptBytes} bytes，超過 {ScriptBudgetBytes}");
        }

        if (textFiles.TryGetValue("llms-full.txt", out var llmsFull) && Encoding.UTF8.GetByteCount(llmsFull) > LlmsFullBudgetBytes)
        {
            errors.Add($"llms-full.txt 超過 {LlmsFullBudgetBytes} bytes");
        }

        return errors;
    }

    // 每個程式碼區塊的每一行去掉 // 之後的部分與行尾空白
    private static List<string> CodeWithoutComments(string markdown, MarkdownPipeline pipeline)
    {
        return Markdown.Parse(markdown, pipeline)
            .Descendants<CodeBlock>()
            .Where(block => block is not FencedCodeBlock { Info: PromptLanguage })
            .Select(block => string.Join('\n', block.Lines.ToString().Split("\n", StringSplitOptions.None).Select(StripComment)))
            .ToList();
    }

    private static string StripComment(string line)
    {
        var comment = line.IndexOf("//", StringComparison.Ordinal);

        return (comment < 0 ? line : line[..comment]).TrimEnd();
    }

    private static void CheckOwnUrls(string path, string text, List<string> errors)
    {
        foreach (Match match in OwnUrlPattern().Matches(text))
        {
            if (match.Value.StartsWith(SiteUrls.BaseUrl, StringComparison.Ordinal) is false)
            {
                errors.Add($"{path}：自家網址不是 {SiteUrls.BaseUrl} 開頭（大小寫須相同）：{match.Value}");
            }
        }
    }

    private static void CheckLinks(string path, string html, IReadOnlyDictionary<string, string> textFiles, IReadOnlySet<string> allFiles, List<string> errors)
    {
        const string Prefix = SiteUrls.BasePath + "/";

        foreach (Match match in LinkAttributePattern().Matches(html))
        {
            var link = WebUtility.HtmlDecode(match.Groups[1].Value);

            if (link.StartsWith('/') is false)
            {
                continue;
            }

            if (link.StartsWith(Prefix, StringComparison.Ordinal) is false)
            {
                errors.Add($"{path}：根相對連結沒有以 {Prefix} 開頭：{link}");
                continue;
            }

            var hash = link.IndexOf('#');
            var anchor = hash < 0 ? string.Empty : link[(hash + 1)..];
            var target = ToOutputPath(hash < 0 ? link[Prefix.Length..] : link[Prefix.Length..hash]);

            if (allFiles.Contains(target) is false)
            {
                errors.Add($"{path}：連結指到不存在的檔案：{link}");
            }
            else if (anchor.Length > 0 && (textFiles.TryGetValue(target, out var targetHtml) is false || targetHtml.Contains($"id=\"{anchor}\"", StringComparison.Ordinal) is false))
            {
                errors.Add($"{path}：連結的錨點不存在：{link}");
            }
        }
    }

    // 結尾是 / 對應資料夾的 index.html，沒有副檔名的對應 .html，其他照原檔名
    private static string ToOutputPath(string relative)
    {
        if (relative.Length is 0 || relative.EndsWith('/'))
        {
            return relative + "index.html";
        }

        return relative[(relative.LastIndexOf('/') + 1)..].Contains('.') ? relative : relative + ".html";
    }

    [GeneratedRegex(@"https?://orlys\.github\.io[^\s""'<>)\]]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OwnUrlPattern();

    [GeneratedRegex(@"\b(?:href|src)=""([^""]*)""", RegexOptions.CultureInvariant)]
    private static partial Regex LinkAttributePattern();
}
