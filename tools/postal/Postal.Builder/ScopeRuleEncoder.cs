namespace TaiwanUtilities.Builder;

using TaiwanUtilities;

/// <summary>一筆 rall1 資料列編進 PostalData 規則陣列的值。</summary>
internal sealed record EncodedRule
{
    public required int? LaneStart { get; set; }

    public required int? LaneEnd { get; set; }

    public required int? AlleyStart { get; set; }

    public required int? AlleyEnd { get; set; }

    public required int NumberStart { get; set; }

    public required int SubStart { get; set; }

    /// <summary>門牌迄；<see cref="int.MaxValue"/> 為不設上限。</summary>
    public required int NumberEnd { get; set; }

    /// <summary>附號迄；<see cref="int.MaxValue"/> 為不設上限。</summary>
    public required int SubEnd { get; set; }

    /// <summary>0 為不限、1 為單號、2 為雙號。</summary>
    public required int Parity { get; set; }
}

/// <summary>把 rall1 資料列的結構化欄位，依 SCOOP 的意思編成規則。</summary>
internal static class ScopeRuleEncoder
{
    internal static EncodedRule Encode(PostalRuleData row, ScopeText scope)
    {
        var rule = new EncodedRule
        {
            LaneStart = row.LaneStart,
            LaneEnd = row.LaneStart.HasValue ? (row.LaneEnd ?? row.LaneStart) : null,
            AlleyStart = row.AlleyStart,
            AlleyEnd = row.AlleyStart.HasValue ? (row.AlleyEnd ?? row.AlleyStart) : null,
            NumberStart = row.NumberStart ?? 0,
            SubStart = row.NumberStartSub ?? 0,
            NumberEnd = row.NumberEnd ?? int.MaxValue,
            SubEnd = row.NumberEndSub ?? int.MaxValue,
            Parity = row.EvenOdd ?? 0,
        };

        if (scope.Kind is ScopeKind.Point)
        {
            // 單一門牌在 DBF 只填 NO_BGN，NO_END 空白不是「以上」；「1號」連同其附號，「202之1號」只有該附號
            rule.NumberEnd = rule.NumberStart;
            rule.SubEnd = rule.SubStart > 0 ? rule.SubStart : int.MaxValue;
        }

        return rule;
    }
}
