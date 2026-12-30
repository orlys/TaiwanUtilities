namespace Site.Builder.Api;

/// <summary>
/// 成員的 XML 文件註解，文字都已轉成 Markdown。
/// </summary>
internal sealed record MemberDoc(
    string? Summary,
    string? Remarks,
    string? Returns,
    IReadOnlyList<(string Name, string Text)> Parameters,
    IReadOnlyList<(string Cref, string Text)> Exceptions,
    string? Example);
