using System.Reflection;
using System.Text;

namespace Site.Builder.Api;

/// <summary>
/// 產生 <c>llms-full.txt</c> 結尾的 API 簽章索引：每個公開成員一行，只有簽章與 summary 第一句。
/// </summary>
internal static class SignatureIndex
{
    /// <summary>
    /// 產生索引：<c>## API 簽章索引</c> 底下每個公開型別一個 <c>### 型別名稱</c>，每個成員一行 <c>- `簽章`: summary 第一句</c>。
    /// </summary>
    public static string Create(Assembly assembly, XmlDocs docs)
    {
        var builder = new StringBuilder();
        builder.Append("## API 簽章索引\n\n");
        builder.Append("每個公開成員一行：C# 簽章，冒號後面是 XML 文件註解 summary 的第一句。各型別的完整說明見 llms.txt 列出的 API 頁。\n");

        foreach (var type in assembly.GetExportedTypes().OrderBy(ApiPages.NestedName, StringComparer.Ordinal))
        {
            builder.Append($"\n### {ApiPages.NestedName(type)}\n\n");

            foreach (var member in ApiMembers.For(type))
            {
                var summary = docs.Get(XmlDocId.For(member))?.Summary;
                builder.Append($"- `{CSharpSignature.For(member)}`");

                if (summary is not null)
                {
                    builder.Append($": {ApiPages.FirstSentence(summary)}");
                }

                builder.Append('\n');
            }
        }

        return builder.ToString();
    }
}
