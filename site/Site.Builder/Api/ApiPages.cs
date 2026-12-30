using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Site.Builder.Api;

/// <summary>
/// 把組件的公開型別與 XML 註解組成 API 頁的 Markdown：每個公開的非巢狀型別一頁，加上 <c>/api/</c> 總覽。
/// 內文跟一般頁面一樣交給 <see cref="MarkdownRendering"/> 轉 HTML，站內連結也在那裡改寫與檢查。
/// </summary>
internal static class ApiPages
{
    /// <summary>
    /// API 總覽頁的網站路徑。
    /// </summary>
    public const string OverviewPath = "/api/";

    private const string Language = "zh-Hant-TW";

    private const string OverviewTitle = "TaiwanUtilities API 參考：公開型別與成員（C#）";

    private const string OverviewDescription = "TaiwanUtilities 全部公開型別的 API 參考，依郵遞區號、地址、證號、民國日期、中文數字與髒話過濾等功能分組。每個型別一頁，列出建構式、屬性、方法與列舉值的 C# 簽章，以及 XML 文件註解裡的說明、參數、回傳值與例外。";

    // 成員段落的順序；沒有成員的段落不輸出
    private static readonly (string Heading, string Id)[] s_sections =
    [
        ("建構式", "constructors"),
        ("屬性", "properties"),
        ("方法", "methods"),
        ("欄位", "fields"),
        ("列舉值", "values"),
        ("事件", "events"),
    ];

    private static readonly Regex s_markdownLink = new(@"\[([^\]]*)\]\([^)]*\)", RegexOptions.CultureInvariant);
    private static readonly Regex s_whitespace = new(@"\s+", RegexOptions.CultureInvariant);
    private static readonly Regex s_headingPunctuation = new(@"([\\`*_<>\[\]])", RegexOptions.CultureInvariant);

    // XmlDocs 把 <code> 轉成不帶標籤的 ```csharp，簽章區塊則一定帶標籤
    private static readonly Regex s_unlabelledExample = new(@"^```csharp$", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    /// <summary>
    /// 產生總覽頁與每個公開非巢狀型別的頁面；巢狀型別寫在外層型別的頁面裡。成員缺註解時只呼叫 <paramref name="warn"/>。
    /// </summary>
    /// <param name="assembly">要產生 API 頁的組件。</param>
    /// <param name="docs">組件的 XML 文件註解。</param>
    /// <param name="guidePages">所有頁面；只用中文指南頁的 <see cref="ContentPage.Types"/> 決定型別的介紹頁。</param>
    /// <param name="lastModified">API 頁的最後修改日期。</param>
    /// <param name="warn">接收警告訊息。</param>
    public static IReadOnlyList<ContentPage> Create(Assembly assembly, XmlDocs docs, IReadOnlyList<ContentPage> guidePages, DateOnly lastModified, Action<string> warn)
    {
        var guides = guidePages
            .Where(page => page.Kind is PageKind.Guide && page.Language is Language)
            .OrderBy(page => page.Order)
            .ToList();
        var types = PublicTypes(assembly);
        var pages = new List<ContentPage> { CreateOverview(types, guides, docs, lastModified) };

        foreach (var type in types)
        {
            var guide = guides.FirstOrDefault(page => page.Types.Contains(type.Name));
            pages.Add(CreateTypePage(type, docs, guide, lastModified, warn));
        }

        return pages;
    }

    /// <summary>
    /// 取得型別頁的說明：summary 的第一句；沒有 summary 時用固定句型。
    /// </summary>
    public static string DescribeType(string typeName, string? summary)
    {
        return summary is null ? $"TaiwanUtilities 的 {typeName} 型別：公開成員的簽章與說明。" : FirstSentence(summary);
    }

    /// <summary>
    /// 取得第一句（到第一個「。」或「. 」為止，含標點），Markdown 連結與行內程式碼換成純文字。
    /// </summary>
    public static string FirstSentence(string markdown)
    {
        var text = s_whitespace.Replace(s_markdownLink.Replace(markdown, "$1").Replace("`", string.Empty), " ").Trim();
        var ends = new[] { text.IndexOf('。'), text.IndexOf(". ", StringComparison.Ordinal) }.Where(index => index >= 0).ToList();

        return ends.Count is 0 ? text : text[..(ends.Min() + 1)];
    }

    /// <summary>
    /// 取得組件公開的非巢狀型別，依名稱排序。
    /// </summary>
    public static IReadOnlyList<Type> PublicTypes(Assembly assembly)
    {
        return assembly.GetExportedTypes()
            .Where(type => type.IsNested is false)
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// 取得型別名稱；巢狀型別前面接外層型別，例如 <c>Outer.Inner</c>。
    /// </summary>
    public static string NestedName(Type type)
    {
        return type.DeclaringType is { } declaringType ? $"{NestedName(declaringType)}.{type.Name}" : type.Name;
    }

    private static ContentPage CreateOverview(IReadOnlyList<Type> types, IReadOnlyList<ContentPage> guides, XmlDocs docs, DateOnly lastModified)
    {
        var byName = types.ToDictionary(type => type.Name);
        var builder = new StringBuilder();
        builder.Append("# API 參考\n\n");
        builder.Append("TaiwanUtilities 的每個公開型別都有一頁，列出公開成員的 C# 簽章，以及 XML 文件註解裡的說明、參數、回傳值與例外。下面依介紹型別的功能頁分組，每組先連到功能頁，再列出型別與第一句說明。\n\n");

        foreach (var guide in guides.Where(page => page.Types.Count > 0))
        {
            var heading = GuideHeading(guide);
            builder.Append($"## {heading} {{#{guide.SitePath.Trim('/')}}}\n\n");
            builder.Append($"介紹頁：[{heading}]({guide.SitePath})\n\n");

            foreach (var name in guide.Types.Where(byName.ContainsKey))
            {
                var type = byName[name];
                builder.Append($"- [{name}](/api/{ApiSlug.For(type)})：{DescribeType(name, docs.Get(XmlDocId.For(type))?.Summary)}\n");
            }

            builder.Append('\n');
        }

        return new ContentPage(OverviewPath, Language, PageKind.Api, OverviewTitle, OverviewDescription, 0, null, [], builder.ToString().TrimEnd() + "\n", "src/TaiwanUtilities", lastModified);
    }

    private static ContentPage CreateTypePage(Type type, XmlDocs docs, ContentPage? guide, DateOnly lastModified, Action<string> warn)
    {
        var doc = GetDoc(type, docs, warn);

        // 段落錨點先佔住，成員錨點撞名時改加序號
        var anchors = new HashSet<string>(s_sections.Select(section => section.Id), StringComparer.Ordinal);
        var builder = new StringBuilder();
        builder.Append($"# {type.Name} {KindLabel(type)}\n\n");
        AppendBlock(builder, doc?.Summary);
        builder.Append($"命名空間：{type.Namespace} · 組件：{type.Assembly.GetName().Name}\n\n");

        // 頁面只列自己宣告的成員，繼承來的方法要連到基底型別的頁面才看得到
        if (type.BaseType is { IsPublic: true } baseType && baseType.Assembly == type.Assembly)
        {
            builder.Append($"繼承：[{baseType.Name}](/api/{ApiSlug.For(baseType)})\n\n");
        }

        if (guide is not null)
        {
            builder.Append($"介紹頁：[{GuideHeading(guide)}]({guide.SitePath})\n\n");
        }

        AppendBlock(builder, doc?.Remarks);
        AppendBlock(builder, doc?.Example);
        AppendMembers(builder, type, docs, anchors, warn, true);
        AppendNestedTypes(builder, type, docs, anchors, warn);

        // 範例程式碼的標籤依頁內順序編號，同一頁不重複
        var exampleCount = 0;
        var markdown = s_unlabelledExample.Replace(builder.ToString().TrimEnd() + "\n", _ => $"```csharp 範例 {++exampleCount}");

        return new ContentPage(
            $"/api/{ApiSlug.For(type)}",
            Language,
            PageKind.Api,
            $"{type.Name}（C#）｜TaiwanUtilities API",
            DescribeType(type.Name, doc?.Summary),
            0,
            null,
            [type.Name],
            markdown,
            XmlDocId.For(type),
            lastModified);
    }

    private static void AppendNestedTypes(StringBuilder builder, Type type, XmlDocs docs, HashSet<string> anchors, Action<string> warn)
    {
        foreach (var nested in type.GetNestedTypes(BindingFlags.Public).OrderBy(nested => nested.Name, StringComparer.Ordinal))
        {
            var doc = GetDoc(nested, docs, warn);
            builder.Append($"## {NestedName(nested)} {KindLabel(nested)} {{#{UniqueAnchor(ApiSlug.For(nested), anchors)}}}\n\n");
            AppendBlock(builder, doc?.Summary);
            AppendBlock(builder, doc?.Remarks);
            AppendBlock(builder, doc?.Example);
            AppendMembers(builder, nested, docs, anchors, warn, false);
            AppendNestedTypes(builder, nested, docs, anchors, warn);
        }
    }

    private static void AppendMembers(StringBuilder builder, Type type, XmlDocs docs, HashSet<string> anchors, Action<string> warn, bool withSectionHeadings)
    {
        var members = ApiMembers.For(type);

        foreach (var (heading, id) in s_sections)
        {
            var sectionMembers = members.Where(member => SectionOf(member) == id).ToList();

            if (sectionMembers.Count is 0)
            {
                continue;
            }

            if (withSectionHeadings)
            {
                builder.Append($"## {heading} {{#{id}}}\n\n");
            }

            foreach (var member in sectionMembers)
            {
                AppendMember(builder, member, docs, anchors, warn);
            }
        }
    }

    private static void AppendMember(StringBuilder builder, MemberInfo member, XmlDocs docs, HashSet<string> anchors, Action<string> warn)
    {
        var name = CSharpSignature.DisplayName(member);
        var doc = GetDoc(member, docs, warn);

        builder.Append($"### {s_headingPunctuation.Replace(name, @"\$1")} {{#{MemberAnchor(member, anchors)}}}\n\n");
        builder.Append($"```csharp 簽章：{name}\n{CSharpSignature.For(member)}\n```\n\n");

        if (doc is null)
        {
            return;
        }

        AppendBlock(builder, doc.Summary);

        if (doc.Parameters.Count > 0)
        {
            builder.Append("| 參數 | 說明 |\n|---|---|\n");

            foreach (var (parameter, text) in doc.Parameters)
            {
                builder.Append($"| `{parameter}` | {TableCell(text)} |\n");
            }

            builder.Append('\n');
        }

        if (doc.Returns is not null)
        {
            builder.Append($"回傳：{doc.Returns}\n\n");
        }

        if (doc.Exceptions.Count > 0)
        {
            builder.Append("例外：\n\n");

            foreach (var (exception, text) in doc.Exceptions)
            {
                builder.Append($"- `{exception}`：{s_whitespace.Replace(text, " ")}\n");
            }

            builder.Append('\n');
        }

        AppendBlock(builder, doc.Remarks);
        AppendBlock(builder, doc.Example);
    }

    // 缺 summary 時警告；只寫 <inheritdoc/> 而找不到來源的（BCL 的 ToString 這類）每個欄位都是空的，不警告
    private static MemberDoc? GetDoc(MemberInfo member, XmlDocs docs, Action<string> warn)
    {
        var id = XmlDocId.For(member);
        var doc = docs.Get(id);
        var isEmpty = doc is { Summary: null, Remarks: null, Returns: null, Example: null, Parameters.Count: 0, Exceptions.Count: 0 };

        if (doc?.Summary is null && isEmpty is false)
        {
            warn($"API 註解缺少 summary：{id}");
        }

        return doc;
    }

    // kebab(名稱) 加上各參數型別的 kebab，例如 find-string
    private static string MemberAnchor(MemberInfo member, HashSet<string> anchors)
    {
        var (name, parameters) = member switch
        {
            ConstructorInfo constructor => (constructor.DeclaringType!.Name, constructor.GetParameters()),
            MethodInfo method => (method.Name, method.GetParameters()),
            PropertyInfo property => (property.Name, property.GetIndexParameters()),
            _ => (member.Name, Array.Empty<ParameterInfo>()),
        };
        var parts = parameters.Select(parameter => ApiSlug.Kebab(CSharpSignature.TypeName(parameter.ParameterType))).Prepend(ApiSlug.Kebab(name));

        return UniqueAnchor(string.Join('-', parts), anchors);
    }

    // 錨點重複時加 -2、-3……
    private static string UniqueAnchor(string anchor, HashSet<string> anchors)
    {
        var unique = anchor;

        for (var number = 2; anchors.Add(unique) is false; number++)
        {
            unique = $"{anchor}-{number}";
        }

        return unique;
    }

    private static string SectionOf(MemberInfo member)
    {
        return member switch
        {
            ConstructorInfo => "constructors",
            PropertyInfo => "properties",
            MethodInfo => "methods",
            FieldInfo field when field.DeclaringType!.IsEnum => "values",
            FieldInfo => "fields",
            _ => "events",
        };
    }

    private static string KindLabel(Type type)
    {
        if (type.IsEnum)
        {
            return "列舉";
        }

        if (type.IsInterface)
        {
            return "介面";
        }

        // record 的判斷沿用 C# 宣告的寫法，頁面標題跟簽章一致
        if (CSharpSignature.For(type).Split(' ').Contains("record"))
        {
            return "記錄";
        }

        return type.IsValueType ? "結構" : "類別";
    }

    // 指南頁的 H1；沒有 H1 時用標題
    private static string GuideHeading(ContentPage guide)
    {
        var line = guide.Markdown.Split('\n').FirstOrDefault(line => line.StartsWith("# ", StringComparison.Ordinal));

        return line is null ? guide.Title : line[2..].Trim();
    }

    private static void AppendBlock(StringBuilder builder, string? markdown)
    {
        if (markdown is not null)
        {
            builder.Append(markdown).Append("\n\n");
        }
    }

    // 表格的一格只能有一行，| 要跳脫
    private static string TableCell(string markdown)
    {
        return s_whitespace.Replace(markdown, " ").Replace("|", "\\|");
    }
}
