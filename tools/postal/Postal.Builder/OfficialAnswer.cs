namespace TaiwanUtilities.Builder;

using System.Collections.Generic;

/// <summary>官方答案表（OfficialAnswers.tsv）的一列：一條路上一個門牌或一段門牌的中華郵政官方答案。</summary>
internal sealed record OfficialAnswer
{
    /// <summary>在表裡的行號（從 1 起），訊息用。</summary>
    public required int Line { get; set; }

    public required string City { get; set; }

    public required string District { get; set; }

    /// <summary>路名，同 rall1 的 ROAD。</summary>
    public required string Road { get; set; }

    /// <summary>範圍，rall1 SCOOP 的寫法（「單65號以下」「84號至84之1號」）。</summary>
    public required string Scope { get; set; }

    /// <summary>官方答案；官方查不到 3+3（只回 3 碼）時為 <see langword="null"/>。</summary>
    public required string? ZipCode { get; set; }

    /// <summary>向官方查過、答案就是 <see cref="ZipCode"/> 的門牌。</summary>
    public required IReadOnlyList<RuleSelfCheck.Probe> Doors { get; set; }
}
