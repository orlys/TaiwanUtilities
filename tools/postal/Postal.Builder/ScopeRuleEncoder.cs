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

    /// <summary>範圍是否也涵蓋其中的巷弄：巷號、弄號與門牌號共用同一條號碼序列。</summary>
    public required bool CoversSubstreets { get; set; }
}

/// <summary>依 SCOOP 的意思把 rall1 資料列編成規則。</summary>
/// <remarks>
/// DBF 的 LANE／ALLEY 欄同時存前綴巷弄（規則所在的巷弄）和範圍端點的巷弄（「雙 172巷以上」的 172），
/// NO_END 空白也同時代表「以上」和單一門牌，只有 SCOOP 分得出來，所以從 <see cref="ScopeText"/> 編碼。
/// </remarks>
internal static class ScopeRuleEncoder
{
    internal static EncodedRule Encode(ScopeText scope)
    {
        var rule = new EncodedRule
        {
            LaneStart = scope.Lane,
            LaneEnd = scope.Lane,
            AlleyStart = scope.Alley,
            AlleyEnd = scope.Alley,
            NumberStart = 0,
            SubStart = 0,
            NumberEnd = int.MaxValue,
            SubEnd = int.MaxValue,
            Parity = scope.Parity,
            CoversSubstreets = CoversSubstreets(scope),
        };

        if (scope.Start is { } start)
        {
            // 巷弄端點從該巷弄的開頭算起
            rule.NumberStart = start.Number;
            rule.SubStart = start.Unit is ScopeUnit.Number ? start.SubNumber : 0;
        }

        if (scope.End is { } end)
        {
            // 「318號」連同其附號、「62巷」連同整條巷；只有寫明附號的迄點才截在該附號
            rule.NumberEnd = end.Number;
            rule.SubEnd = ((end.Unit is ScopeUnit.Number) && (end.SubNumber > 0)) ? end.SubNumber : int.MaxValue;
        }

        return rule;
    }

    private static bool CoversSubstreets(ScopeText scope)
    {
        return scope.Kind switch
        {
            ScopeKind.Point => false,

            // 同一個門牌的附號範圍（「9號含附號」「342號至 342之   1號」）不跨號，也就沒有巷弄
            ScopeKind.Between => (scope.Start!.Number != scope.End!.Number)
                || (scope.Start.Unit is not ScopeUnit.Number)
                || (scope.End.Unit is not ScopeUnit.Number),
            _ => true,
        };
    }
}
