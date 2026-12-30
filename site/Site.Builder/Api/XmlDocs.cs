using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Site.Builder.Api;

/// <summary>
/// 讀取編譯器產生的 XML 文件檔，並把註解標記轉成 Markdown。
/// </summary>
internal sealed class XmlDocs
{
    private const int MaxInheritDepth = 8;

    private static readonly Regex s_whitespace = new(@"\s+", RegexOptions.CultureInvariant);
    private static readonly Regex s_arityMarks = new(@"`+\d+", RegexOptions.CultureInvariant);
    private static readonly Regex s_genericArguments = new(@"\{[^}]*\}", RegexOptions.CultureInvariant);
    private static readonly Regex s_extraBlankLines = new(@"\n{3,}", RegexOptions.CultureInvariant);

    // 緊鄰全形標點的換行。兩個漢字之間的換行不算：本程式庫的註解常用換行分隔兩句話，直接接起來會變成「執行緒安全資料」
    private static readonly Regex s_lineBreakAtFullWidthPunctuation = new(
        @"(?<=[\p{IsCJKSymbolsandPunctuation}\p{IsHalfwidthandFullwidthForms}])\s*\n\s*|\s*\n\s*(?=[\p{IsCJKSymbolsandPunctuation}\p{IsHalfwidthandFullwidthForms}])",
        RegexOptions.CultureInvariant);

    private readonly Assembly _assembly;
    private readonly Dictionary<string, Type> _exportedTypes;
    private readonly Dictionary<string, MemberDoc> _docs = [];
    private readonly Dictionary<string, string?> _inheritSources = [];
    private Dictionary<string, MemberInfo>? _allMembers;

    private XmlDocs(Assembly assembly)
    {
        _assembly = assembly;
        _exportedTypes = assembly.GetExportedTypes().ToDictionary(XmlDocId.For);
    }

    /// <summary>
    /// 解析 XML 文件檔內容。<c>see cref</c> 會對照 <paramref name="assembly"/> 的公開型別（預設為 TaiwanUtilities）。
    /// </summary>
    public static XmlDocs Load(string xml, Assembly? assembly = null)
    {
        var docs = new XmlDocs(assembly ?? typeof(TaiwanUtilities.ZipCode).Assembly);
        var root = XDocument.Parse(xml).Root;
        foreach (var member in root?.Element("members")?.Elements("member") ?? [])
        {
            var id = member.Attribute("name")?.Value;
            if (id is null)
            {
                continue;
            }

            docs._docs[id] = docs.ReadMember(member);

            if (member.Element("inheritdoc") is { } inheritdoc)
            {
                docs._inheritSources[id] = inheritdoc.Attribute("cref")?.Value;
            }
        }

        return docs;
    }

    /// <summary>
    /// 取得成員的註解；XML 裡沒有這個 ID 時回傳 <see langword="null"/>。
    /// 只寫 <c>&lt;inheritdoc/&gt;</c> 而找不到來源（如 BCL 的 <c>ToString</c>）時，回傳各欄位皆空的註解。
    /// </summary>
    public MemberDoc? Get(string id)
    {
        return Resolve(id, 0);
    }

    private MemberDoc? Resolve(string id, int depth)
    {
        if (_docs.TryGetValue(id, out var doc) is false)
        {
            return null;
        }

        if (_inheritSources.TryGetValue(id, out var cref) is false || depth >= MaxInheritDepth)
        {
            return doc;
        }

        // 先用明確的 cref，沒有就找同一組件裡基底型別或介面的同名成員
        var sourceId = cref ?? FindInheritSource(id);
        if (sourceId is null || sourceId == id || Resolve(sourceId, depth + 1) is not { } source)
        {
            return doc;
        }

        return doc with
        {
            Summary = doc.Summary ?? source.Summary,
            Remarks = doc.Remarks ?? source.Remarks,
            Returns = doc.Returns ?? source.Returns,
            Example = doc.Example ?? source.Example,
            Parameters = doc.Parameters.Count > 0 ? doc.Parameters : source.Parameters,
            Exceptions = doc.Exceptions.Count > 0 ? doc.Exceptions : source.Exceptions,
        };
    }

    private string? FindInheritSource(string id)
    {
        _allMembers ??= BuildMemberIndex();
        if (_allMembers.TryGetValue(id, out var member) is false)
        {
            return null;
        }

        var declaringType = member as Type ?? member.DeclaringType!;
        foreach (var ancestor in Ancestors(declaringType))
        {
            if (member is Type)
            {
                return XmlDocId.For(ancestor);
            }

            var counterpart = FindCounterpart(ancestor, member);
            if (counterpart is not null && _docs.ContainsKey(XmlDocId.For(counterpart)))
            {
                return XmlDocId.For(counterpart);
            }
        }

        return null;
    }

    private Dictionary<string, MemberInfo> BuildMemberIndex()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var index = new Dictionary<string, MemberInfo>();
        foreach (var type in _assembly.GetTypes())
        {
            index[XmlDocId.For(type)] = type;
            foreach (var member in type.GetMembers(flags).Where(member => member is not Type))
            {
                index[XmlDocId.For(member)] = member;
            }
        }

        return index;
    }

    private static IEnumerable<Type> Ancestors(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            yield return current;
        }

        foreach (var contract in type.GetInterfaces())
        {
            yield return contract;
        }
    }

    private static MemberInfo? FindCounterpart(Type ancestor, MemberInfo member)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var candidates = ancestor.GetMember(member.Name, member.MemberType, flags);
        if (member is not MethodBase method)
        {
            return candidates.FirstOrDefault();
        }

        var parameterTypes = method.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
        return candidates.FirstOrDefault(candidate =>
            ((MethodBase)candidate).GetParameters().Select(parameter => parameter.ParameterType).SequenceEqual(parameterTypes));
    }

    private MemberDoc ReadMember(XElement member)
    {
        var parameters = member.Elements("param")
            .Select(element => (Name: element.Attribute("name")?.Value ?? string.Empty, Text: ToMarkdown(element)))
            .ToList();
        var exceptions = member.Elements("exception")
            .Select(element => (Cref: CrefDisplay(element.Attribute("cref")?.Value ?? string.Empty), Text: ToMarkdown(element)))
            .ToList();

        return new MemberDoc(
            ToNullableMarkdown(member.Element("summary")),
            ToNullableMarkdown(member.Element("remarks")),
            ToNullableMarkdown(member.Element("returns")),
            parameters,
            exceptions,
            ToNullableMarkdown(member.Element("example")));
    }

    private string? ToNullableMarkdown(XElement? element)
    {
        if (element is null)
        {
            return null;
        }

        var markdown = ToMarkdown(element);
        if (markdown.Length is 0)
        {
            return null;
        }

        return markdown;
    }

    private string ToMarkdown(XElement element)
    {
        var builder = new StringBuilder();
        Walk(element.Nodes(), builder);
        return s_extraBlankLines.Replace(builder.ToString().Trim(), "\n\n");
    }

    private void Walk(IEnumerable<XNode> nodes, StringBuilder output)
    {
        foreach (var node in nodes)
        {
            if (node is XText text)
            {
                AppendText(output, text.Value);
            }
            else if (node is XElement element)
            {
                WalkElement(element, output);
            }
        }
    }

    private void WalkElement(XElement element, StringBuilder output)
    {
        switch (element.Name.LocalName)
        {
            case "see":
                AppendLink(element, output);
                break;

            case "seealso":
                break;

            case "paramref":
            case "typeparamref":
                AppendCode(output, element.Attribute("name")?.Value ?? string.Empty);
                break;

            case "c":
                AppendCode(output, element.Value);
                break;

            case "code":
                BreakParagraph(output);
                output.Append("```csharp\n").Append(Dedent(element.Value)).Append("\n```");
                BreakParagraph(output);
                break;

            case "para":
                BreakParagraph(output);
                Walk(element.Nodes(), output);
                BreakParagraph(output);
                break;

            case "list":
                BreakParagraph(output);
                AppendList(element, output);
                BreakParagraph(output);
                break;

            default:
                Walk(element.Nodes(), output);
                break;
        }
    }

    private void AppendLink(XElement element, StringBuilder output)
    {
        if (element.Attribute("langword")?.Value is { } langword)
        {
            AppendCode(output, langword);
        }
        else if (element.Attribute("cref")?.Value is { } cref)
        {
            if (_exportedTypes.TryGetValue(cref, out var type))
            {
                AppendText(output, $"[{CrefDisplay(cref)}](/api/{ApiSlug.For(type)})");
            }
            else
            {
                AppendCode(output, CrefDisplay(cref));
            }
        }
        else if (element.Attribute("href")?.Value is { } href)
        {
            var label = element.Value.Length > 0 ? s_whitespace.Replace(element.Value, " ").Trim() : href;
            AppendText(output, $"[{label}]({href})");
        }
    }

    private void AppendList(XElement list, StringBuilder output)
    {
        var ordered = list.Attribute("type")?.Value is "number";
        var number = 1;
        foreach (var item in list.Elements("item"))
        {
            var term = item.Element("term");
            var description = item.Element("description");
            var line = new StringBuilder();
            if (term is not null)
            {
                Walk(term.Nodes(), line);
            }

            if (term is not null && description is not null)
            {
                line.Append("：");
            }

            if (description is not null)
            {
                Walk(description.Nodes(), line);
            }

            // 沒有 term 也沒有 description 的 item，文字直接寫在 item 裡
            if (term is null && description is null)
            {
                Walk(item.Nodes(), line);
            }

            output.Append(ordered ? $"{number++}. " : "- ");
            output.Append(s_whitespace.Replace(line.ToString(), " ").Trim()).Append('\n');
        }
    }

    // 把 cref 縮成讀者看得懂的短名稱：T:System.String → String、M:A.B.C(System.Int32) → B.C
    private static string CrefDisplay(string cref)
    {
        var name = cref.Length > 1 && cref[1] == ':' ? cref[2..] : cref;
        name = s_genericArguments.Replace(name, string.Empty);
        var parenthesis = name.IndexOf('(');
        if (parenthesis >= 0)
        {
            name = name[..parenthesis];
        }

        name = s_arityMarks.Replace(name, string.Empty).Replace("#ctor", string.Empty).TrimEnd('.');
        var segments = name.Split('.');
        var take = cref.StartsWith("T:", StringComparison.Ordinal) ? 1 : 2;
        return string.Join('.', segments.TakeLast(take));
    }

    private static void AppendCode(StringBuilder output, string code)
    {
        AppendText(output, $"`{code}`");
    }

    // 一般文字壓縮空白；行首（含段落開頭）的空白丟掉；全形標點旁的換行直接接起來，不補空白
    private static void AppendText(StringBuilder output, string value)
    {
        // 接上已輸出的最後一個字元一起比對，文字節點開頭的換行也判斷得到；空白字元不接，免得被當成換行的一部分刪掉
        var previous = output.Length > 0 && char.IsWhiteSpace(output[^1]) is false ? output[^1].ToString() : string.Empty;
        var joined = s_lineBreakAtFullWidthPunctuation.Replace(previous + value, string.Empty)[previous.Length..];
        var text = s_whitespace.Replace(joined, " ");
        if (output.Length is 0 || output[^1] is '\n' or ' ')
        {
            text = text.TrimStart();
        }

        output.Append(text);
    }

    private static void BreakParagraph(StringBuilder output)
    {
        while (output.Length > 0 && output[^1] is ' ')
        {
            output.Length--;
        }

        if (output.Length is 0)
        {
            return;
        }

        while (output.Length >= 2 && output[^1] is '\n' && output[^2] is '\n')
        {
            output.Length--;
        }

        if (output[^1] is not '\n')
        {
            output.Append('\n');
        }

        output.Append('\n');
    }

    // 去掉程式碼區塊前後的空白行與共同縮排
    private static string Dedent(string code)
    {
        var lines = code.Replace("\r\n", "\n").Split('\n').Select(line => line.TrimEnd()).ToList();
        while (lines.Count > 0 && lines[0].Length is 0)
        {
            lines.RemoveAt(0);
        }

        while (lines.Count > 0 && lines[^1].Length is 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        var indent = lines
            .Where(line => line.Length > 0)
            .Select(line => line.Length - line.TrimStart().Length)
            .DefaultIfEmpty(0)
            .Min();
        return string.Join('\n', lines.Select(line => line.Length > indent ? line[indent..] : line.TrimStart()));
    }
}
