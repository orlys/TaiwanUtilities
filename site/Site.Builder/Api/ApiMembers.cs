using System.Reflection;
using System.Runtime.CompilerServices;

namespace Site.Builder.Api;

/// <summary>
/// 決定 API 頁要列出型別的哪些成員。
/// </summary>
internal static class ApiMembers
{
    /// <summary>
    /// 取得型別自己宣告的公開成員（建構函式、方法、屬性、欄位、事件）；
    /// 排除屬性存取子這類特殊名稱的方法（運算子除外）與編譯器產生的成員。
    /// </summary>
    public static IReadOnlyList<MemberInfo> For(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        var members = new List<MemberInfo>();
        members.AddRange(type.GetConstructors(flags));
        members.AddRange(type.GetMethods(flags).Where(method => method.IsSpecialName is false || method.Name.StartsWith("op_", StringComparison.Ordinal)));
        members.AddRange(type.GetProperties(flags));
        members.AddRange(type.GetFields(flags).Where(field => field.IsSpecialName is false));
        members.AddRange(type.GetEvents(flags));

        return members
            .Where(member => member.IsDefined(typeof(CompilerGeneratedAttribute), false) is false)
            .Where(member => member.Name.StartsWith('<') is false)
            .ToList();
    }
}
