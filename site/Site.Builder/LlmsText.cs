using System.Reflection;
using System.Text;

namespace Site.Builder;

/// <summary>
/// 產生 <c>llms.txt</c> 與 <c>llms-full.txt</c>，並檢查 intro 裡的型別對照表；不碰檔案。
/// </summary>
internal static class LlmsText
{
    private const string AppliesToken = "{{applies}}";

    private const string LibraryNamespace = "TaiwanUtilities";

    private const BindingFlags MemberFlags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;

    private static readonly Dictionary<Type, string> s_keywords = new()
    {
        [typeof(bool)] = "bool",
        [typeof(byte)] = "byte",
        [typeof(char)] = "char",
        [typeof(decimal)] = "decimal",
        [typeof(double)] = "double",
        [typeof(float)] = "float",
        [typeof(int)] = "int",
        [typeof(long)] = "long",
        [typeof(object)] = "object",
        [typeof(short)] = "short",
        [typeof(string)] = "string",
        [typeof(void)] = "void",
    };

    /// <summary>
    /// 取出遷移文件 <c>## 改名與移除</c> 到下一個 <c>## </c> 之間以 <c>|</c> 開頭的行。
    /// </summary>
    /// <exception cref="InvalidOperationException">找不到該段或沒有表格。</exception>
    public static string ExtractMigrationTable(string migrationMarkdown)
    {
        var lines = migrationMarkdown.Replace("\r\n", "\n").Split('\n');
        var start = Array.FindIndex(lines, line => line.TrimEnd() is "## 改名與移除");

        if (start < 0)
        {
            throw new InvalidOperationException("遷移文件找不到「## 改名與移除」。");
        }

        var table = lines.Skip(start + 1)
            .TakeWhile(line => line.StartsWith("## ", StringComparison.Ordinal) is false)
            .Where(line => line.StartsWith('|'))
            .Select(line => line.TrimEnd())
            .ToList();

        return table.Count is 0
            ? throw new InvalidOperationException("「## 改名與移除」底下沒有表格。")
            : string.Join('\n', table);
    }

    /// <summary>
    /// 檢查 intro 型別對照表每一列的命名空間、呼叫與回傳是否對得上組件；回傳錯誤清單。
    /// </summary>
    public static IReadOnlyList<string> VerifyTypeTable(string introMarkdown, Assembly assembly)
    {
        var errors = new List<string>();
        var inTable = false;
        var foundHeader = false;

        foreach (var line in introMarkdown.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.StartsWith('|') is false)
            {
                inTable = false;

                continue;
            }

            var cells = line.Trim().Trim('|').Split('|').Select(cell => cell.Trim().Trim('`').Trim()).ToArray();

            if (cells.Length > 0 && cells[0] is "需求")
            {
                inTable = true;
                foundHeader = true;

                continue;
            }

            if (inTable is false || cells[0].StartsWith("---", StringComparison.Ordinal))
            {
                continue;
            }

            if (cells.Length != 4)
            {
                errors.Add($"型別對照表的列不是四欄：{line}");

                continue;
            }

            var error = VerifyRow(cells[1], cells[2], cells[3], assembly);

            if (error is not null)
            {
                errors.Add($"型別對照表：{cells[2]}：{error}");
            }
        }

        if (foundHeader is false)
        {
            errors.Add("型別對照表：找不到表頭「| 需求 | 命名空間 | 呼叫 | 回傳 |」，沒有東西可以檢查。");
        }

        return errors;
    }

    /// <summary>
    /// 產生 <c>llms.txt</c>。
    /// </summary>
    /// <param name="intro">intro 內文，其中的 <c>{{applies}}</c> 會換成 <paramref name="appliesLine"/>。</param>
    /// <param name="appliesLine">「適用 TaiwanUtilities 3.x · 最後更新 …」這一行。</param>
    /// <param name="migrationTable">改名對照表的行。</param>
    /// <param name="guidePages">所有頁面；只列中文指南頁，依 <see cref="ContentPage.Order"/>。</param>
    /// <param name="apiPages">API 頁；每個型別頁列一行，總覽頁不列。</param>
    /// <param name="englishPages">所有頁面；只列英文指南頁，依 <see cref="ContentPage.Order"/> 列在 <c>## Optional</c> 段。</param>
    public static string CreateIndex(string intro, string appliesLine, string migrationTable, IReadOnlyList<ContentPage> guidePages, IReadOnlyList<ContentPage> apiPages, IReadOnlyList<ContentPage> englishPages)
    {
        var builder = new StringBuilder();

        builder.Append("# TaiwanUtilities\n\n");
        builder.Append(intro.Replace("\r\n", "\n").Replace(AppliesToken, appliesLine).Trim()).Append("\n\n");
        builder.Append("## 3.0 改名對照\n\n");
        builder.Append("3.0 改了部分型別與方法名稱。下表左欄是 2.x 的寫法，右欄是 3.0 的寫法；舊名已不存在。表中提到的段落見完整的升級指南：https://github.com/orlys/TaiwanUtilities/blob/main/docs/MIGRATION_3_0.md\n\n");
        builder.Append(migrationTable).Append("\n\n");
        builder.Append("## 頁面\n\n");

        var pages = guidePages
            .Where(page => page.Kind is PageKind.Guide && page.Language is "zh-Hant-TW")
            .OrderBy(page => page.Order);

        foreach (var page in pages)
        {
            builder.Append($"- [{page.Title}]({SiteUrls.ToTwinUrl(page.SitePath)}): {page.Description}\n");
        }

        // 型別頁的 Types 只有該型別；總覽頁沒有型別
        var typePages = apiPages.Where(page => page.Kind is PageKind.Api && page.Types.Count > 0).ToList();

        if (typePages.Count > 0)
        {
            builder.Append("\n## API\n\n");
            builder.Append("每個公開型別一頁，內容是公開成員的 C# 簽章與 XML 文件註解。\n\n");

            foreach (var page in typePages)
            {
                builder.Append($"- [{page.Types[0]}]({SiteUrls.ToTwinUrl(page.SitePath)}): {page.Description}\n");
            }
        }

        var english = englishPages
            .Where(page => page.Kind is PageKind.Guide)
            .Where(page => page.Language is "en")
            .OrderBy(page => page.Order)
            .ToList();

        // llmstxt.org 的 Optional 段：內容跟上面的中文頁相同，需要精簡時可以略過
        if (english.Count > 0)
        {
            builder.Append("\n## Optional\n\n");
            builder.Append("英文版的指南頁，內容與程式碼範例對應上面的中文頁。\n\n");

            foreach (var page in english)
            {
                builder.Append($"- [{page.Title}]({SiteUrls.ToTwinUrl(page.SitePath)}): {page.Description}\n");
            }
        }

        return builder.ToString();
    }

    /// <summary>
    /// 依序串接各頁副本，中間空一行。
    /// </summary>
    public static string CreateFull(IReadOnlyList<string> twins)
    {
        return string.Join("\n\n", twins.Select(twin => twin.TrimEnd())) + "\n";
    }

    // 回傳 null 表示這一列沒問題
    private static string? VerifyRow(string namespaceName, string call, string returns, Assembly assembly)
    {
        var parenthesis = call.IndexOf('(', StringComparison.Ordinal);
        var path = (parenthesis < 0 ? call : call[..parenthesis]).Split('.');
        var type = assembly.GetType($"{LibraryNamespace}.{path[0]}");

        if (type is null || type.IsPublic is false)
        {
            return $"找不到公開型別 {path[0]}";
        }

        if (path.Length < 2)
        {
            return "呼叫要寫成「型別.成員」";
        }

        if (type.Namespace != namespaceName)
        {
            return $"命名空間應為 {type.Namespace}，表格寫 {namespaceName}";
        }

        // 中間各段是屬性，換成屬性的型別
        foreach (var name in path[1..^1])
        {
            var property = type.GetProperty(name, MemberFlags);

            if (property is null)
            {
                return $"{type.Name} 沒有公開屬性 {name}";
            }

            type = property.PropertyType;
        }

        var last = path[^1];
        string? actual;

        if (parenthesis < 0)
        {
            var property = type.GetProperty(last, MemberFlags);
            actual = property is null ? null : Format(property.PropertyType, new NullabilityInfoContext().Create(property));
        }
        else
        {
            var parameters = call[(parenthesis + 1)..].TrimEnd(')').Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var method = type.GetMethods(MemberFlags).FirstOrDefault(candidate => candidate.Name == last && ParametersMatch(candidate, parameters));
            actual = method is null ? null : Format(method.ReturnType, new NullabilityInfoContext().Create(method.ReturnParameter));
        }

        if (actual is null)
        {
            return $"{type.Name} 找不到 {last}";
        }

        return actual == returns ? null : $"回傳型別應為 {actual}，表格寫 {returns}";
    }

    // 參數的可為 null 標註不比對
    private static bool ParametersMatch(MethodInfo method, string[] expected)
    {
        var parameters = method.GetParameters();

        return parameters.Length == expected.Length
            && parameters.Select((parameter, index) => Format(parameter.ParameterType, null).TrimEnd('?') == expected[index].TrimEnd('?')).All(match => match);
    }

    private static string Format(Type type, NullabilityInfo? nullability)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return Format(underlying, null) + "?";
        }

        var name = s_keywords.TryGetValue(type, out var keyword) ? keyword : type.Name;

        return type.IsValueType is false && nullability?.ReadState is NullabilityState.Nullable ? name + "?" : name;
    }
}
