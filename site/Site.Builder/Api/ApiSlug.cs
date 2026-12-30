using System.Text.RegularExpressions;

namespace Site.Builder.Api;

/// <summary>
/// API 頁的網址名稱：型別名稱轉成 kebab-case。
/// </summary>
internal static class ApiSlug
{
    // 小寫或數字接大寫，或連續大寫的最後一個大寫接小寫（IOException → IO-Exception）
    private static readonly Regex s_wordBoundary = new(
        @"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])",
        RegexOptions.CultureInvariant);

    /// <summary>
    /// 取得型別的網址名稱；泛型去掉 <c>`N</c> 後加 <c>-N</c>，巢狀型別前面接外層型別。
    /// </summary>
    public static string For(Type type)
    {
        var name = type.Name;
        var arity = string.Empty;
        var tick = name.IndexOf('`');
        if (tick >= 0)
        {
            arity = "-" + name[(tick + 1)..];
            name = name[..tick];
        }

        var slug = s_wordBoundary.Replace(name, "-").ToLowerInvariant() + arity;
        if (type.DeclaringType is { } declaringType)
        {
            return $"{For(declaringType)}-{slug}";
        }

        return slug;
    }
}
