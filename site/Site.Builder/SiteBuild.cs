using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Xml;
using Site.Builder.Api;

namespace Site.Builder;

/// <summary>
/// 整條建置流程：讀內容、檢查、轉換、寫出檔案、檢查輸出。只有這裡與 <see cref="Program"/> 碰檔案與 git。
/// </summary>
internal static class SiteBuild
{
    private static readonly UTF8Encoding s_utf8 = new(false);

    private static readonly string[] s_textExtensions = [".html", ".md", ".xml", ".txt", ".js"];

    /// <summary>
    /// 建置網站；回傳結束碼（0 成功、1 有錯誤）。呼叫端須先確認輸出目錄可以清空。
    /// </summary>
    public static int Run(string repositoryRoot, string outputDirectory, TextWriter log, TimeProvider timeProvider)
    {
        // 清空輸出目錄之前先擋下不安全的位置
        if (IsSafeOutputDirectory(repositoryRoot, outputDirectory) is false)
        {
            log.WriteLine($"錯誤：輸出目錄必須在 {Path.Combine(repositoryRoot, "artifacts")} 底下：{outputDirectory}");

            return 2;
        }

        var siteRoot = Path.Combine(repositoryRoot, "site");
        var contentRoot = Path.Combine(siteRoot, "content");
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);

        var versionPrefix = VersionInfo.ReadPrefix(File.ReadAllText(Path.Combine(repositoryRoot, "Directory.Build.props")));
        var majorLabel = VersionInfo.MajorLabel(versionPrefix);
        var template = File.ReadAllText(Path.Combine(siteRoot, "templates", "layout.html"));

        // File.ReadAllText 會去掉 UTF-8 BOM，開頭的 --- 才對得上
        var sources = Directory.EnumerateFiles(contentRoot, "*.md", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(file => new SourceFile(Path.GetRelativePath(contentRoot, file), File.ReadAllText(file)))
            .ToList();

        var contentPages = ContentLoader.Load(sources, relativePath => GetLastModified(repositoryRoot, "site/content/" + relativePath, today, log));
        var assembly = typeof(TaiwanUtilities.ZipCode).Assembly;
        var errors = new List<string>(SiteChecks.CheckTypeMapping(assembly, contentPages));

        // 缺檔或格式錯誤一律回報成建置錯誤，不讓例外直接炸出來
        string? intro = null;
        string? migrationTable = null;
        XmlDocs? docs = null;

        try
        {
            intro = File.ReadAllText(Path.Combine(contentRoot, "_llms-intro.md"));
            migrationTable = LlmsText.ExtractMigrationTable(File.ReadAllText(Path.Combine(repositoryRoot, "docs", "MIGRATION_3_0.md")));
            errors.AddRange(LlmsText.VerifyTypeTable(intro, assembly));

            // XML 文件檔隨 TaiwanUtilities.dll 一起複製到產生器的輸出目錄
            docs = XmlDocs.Load(File.ReadAllText(Path.ChangeExtension(assembly.Location, ".xml")), assembly);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or XmlException)
        {
            errors.Add(exception.Message);
        }

        // API 頁的日期取程式庫原始碼最後一次 commit；缺註解只印警告
        var apiPages = docs is null
            ? []
            : ApiPages.Create(assembly, docs, contentPages, GetLastModified(repositoryRoot, "src/TaiwanUtilities", today, log), warning => log.WriteLine($"警告：{warning}"));
        IReadOnlyList<ContentPage> pages = [.. contentPages, .. apiPages];
        errors.AddRange(SiteChecks.CheckPages(pages));
        errors.AddRange(SiteChecks.CheckTranslations(pages));
        errors.AddRange(SiteChecks.CheckCodeParity(pages));

        if (errors.Count > 0)
        {
            return Fail(errors, log);
        }

        if (Directory.Exists(outputDirectory))
        {
            Directory.Delete(outputDirectory, true);
        }

        Directory.CreateDirectory(outputDirectory);

        var pipeline = MarkdownRendering.CreatePipeline();
        var renderedPages = new List<(ContentPage Page, RenderedPage Rendered)>();

        foreach (var page in pages)
        {
            var rendered = MarkdownRendering.Render(page, pipeline);
            errors.AddRange(rendered.Errors);
            renderedPages.Add((page, rendered));

            var content = page.Kind is PageKind.Guide
                ? PageLayout.InsertMetaLine(rendered.Html, PageLayout.BuildMetaLine(page, majorLabel))
                : rendered.Html;

            var text = UiText.For(page.Language);
            var html = PageLayout.Fill(template, new Dictionary<string, string>
            {
                ["lang"] = page.Language,
                ["head"] = PageLayout.BuildHead(page, pages, versionPrefix),
                ["skip-label"] = text.SkipLink,
                ["lang-switch"] = PageLayout.BuildLanguageSwitch(page, pages),
                ["nav"] = PageLayout.BuildNav(pages, page),
                ["search"] = PageLayout.BuildSearch(page),
                ["breadcrumb"] = PageLayout.BuildBreadcrumb(page),
                ["content"] = content,
                ["footer"] = PageLayout.BuildFooter(page, versionPrefix),
            });

            WriteText(outputDirectory, SiteUrls.ToOutputFile(page.SitePath), html);

            if (page.Kind is not PageKind.NotFound)
            {
                WriteText(outputDirectory, SiteUrls.ToTwinFile(page.SitePath), MarkdownTwin.Create(page, majorLabel));
            }
        }

        WriteText(outputDirectory, "sitemap.xml", Sitemap.Create(pages));

        // API 頁只有一份（中文），兩個語言的索引都收
        WriteText(outputDirectory, "search-index.json", SearchIndex.Create([.. renderedPages.Where(item => item.Page.Language is not "en")]));
        WriteText(outputDirectory, "en/search-index.json", SearchIndex.Create([.. renderedPages.Where(item => item.Page.Language is "en" || item.Page.Kind is PageKind.Api)]));

        var guidePages = pages
            .Where(page => page.Kind is PageKind.Guide && page.Language is "zh-Hant-TW")
            .OrderBy(page => page.Order)
            .ToList();

        var appliesLine = string.Format(
            UiText.Zh.MetaLineFormat,
            majorLabel,
            pages.Max(page => page.LastModified).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        WriteText(outputDirectory, "llms.txt", LlmsText.CreateIndex(intro!, appliesLine, migrationTable!, guidePages, apiPages, pages));
        WriteText(outputDirectory, "llms-full.txt", LlmsText.CreateFull([.. guidePages.Select(page => MarkdownTwin.Create(page, majorLabel)), SignatureIndex.Create(assembly, docs!)]));
        CopyFolder(Path.Combine(siteRoot, "assets"), Path.Combine(outputDirectory, "assets"));
        CopyFolder(Path.Combine(siteRoot, "static"), outputDirectory);

        var allFiles = Directory.EnumerateFiles(outputDirectory, "*", SearchOption.AllDirectories)
            .Select(file => ToSlashPath(Path.GetRelativePath(outputDirectory, file)))
            .ToHashSet(StringComparer.Ordinal);

        var textFiles = allFiles
            .Where(file => s_textExtensions.Any(extension => file.EndsWith(extension, StringComparison.Ordinal)))
            .ToDictionary(file => file, file => File.ReadAllText(Path.Combine(outputDirectory, file)), StringComparer.Ordinal);

        errors.AddRange(SiteChecks.CheckOutput(textFiles, allFiles));

        if (errors.Count > 0)
        {
            return Fail(errors, log);
        }

        log.WriteLine($"完成：{pages.Count} 頁");

        return 0;
    }

    /// <summary>
    /// 輸出目錄是否嚴格在 <c>&lt;repo 根目錄&gt;/artifacts/</c> 底下（不含 artifacts 本身）；只做字串比對。
    /// </summary>
    public static bool IsSafeOutputDirectory(string repositoryRoot, string outputDirectory)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(repositoryRoot));
        var output = Path.TrimEndingDirectorySeparator(Path.GetFullPath(outputDirectory));
        var artifacts = Path.Combine(root, "artifacts") + Path.DirectorySeparatorChar;

        return output.StartsWith(artifacts, StringComparison.Ordinal) && output.Length > artifacts.Length;
    }

    private static int Fail(IEnumerable<string> errors, TextWriter log)
    {
        foreach (var error in errors)
        {
            log.WriteLine($"錯誤：{error}");
        }

        return 1;
    }

    // path 是相對於 repo 根目錄、以 / 分隔的檔案或資料夾
    private static DateOnly GetLastModified(string repositoryRoot, string path, DateOnly today, TextWriter log)
    {
        var (date, isFallback) = VersionInfo.ResolveLastModified(RunGitLog(repositoryRoot, path), today);

        if (isFallback)
        {
            log.WriteLine($"沒有 git 紀錄：{path}");
        }

        return date;
    }

    // git 不存在、失敗或沒有紀錄都回傳空字串
    private static string RunGitLog(string repositoryRoot, string path)
    {
        var info = new ProcessStartInfo("git")
        {
            WorkingDirectory = repositoryRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        info.ArgumentList.Add("log");
        info.ArgumentList.Add("-1");
        info.ArgumentList.Add("--format=%cs");
        info.ArgumentList.Add("--");
        info.ArgumentList.Add(path);

        try
        {
            using var process = Process.Start(info)!;
            var errorTask = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            errorTask.GetAwaiter().GetResult();

            return process.ExitCode is 0 ? output : string.Empty;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return string.Empty;
        }
    }

    private static void WriteText(string outputDirectory, string relativePath, string text)
    {
        var path = Path.Combine(outputDirectory, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text.Replace("\r\n", "\n"), s_utf8);
    }

    // 來源資料夾不存在就略過
    private static void CopyFolder(string source, string destination)
    {
        if (Directory.Exists(source) is false)
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(destination, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, true);
        }
    }

    private static string ToSlashPath(string path)
    {
        return path.Replace('\\', '/');
    }
}
