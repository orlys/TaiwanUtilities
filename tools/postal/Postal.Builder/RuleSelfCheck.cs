namespace TaiwanUtilities.Builder;

using System.Collections.Generic;

using TaiwanUtilities;
using TaiwanUtilities.Internals;

/// <summary>一個端點的檢查結果：<paramref name="Winner"/> 為查到的列，查不到時為 <see langword="null"/>。</summary>
internal sealed record RuleSelfCheckProbe(PostalRuleData Row, string Endpoint, PostalRuleData? Winner);

internal sealed class RuleSelfCheckResult
{
    /// <summary>端點查回本列郵遞區號的數量。</summary>
    public int Own { get; set; }

    /// <summary>端點讓給較窄、所在巷弄較深或限定樓層的列的數量。</summary>
    public int Claimed { get; set; }

    /// <summary>端點查到另一列同樣 SCOOP、不同郵遞區號的列（同一門牌有多個大宗戶）；只能回傳其中一個。</summary>
    public int Duplicates { get; set; }

    /// <summary>端點查到同寬或較寬的別列、或查不到。</summary>
    public List<RuleSelfCheckProbe> Suspects { get; } = new List<RuleSelfCheckProbe>();
}

/// <summary>用執行期的比對邏輯查每一列 SCOOP 明寫的端點，看排好的規則是否仍把它交給本列。</summary>
/// <remarks>端點該由較窄的列收走時（「單 1號至 99號」的 99號 另列「99號」）算正常；同寬或較寬的列搶走才列為可疑。</remarks>
internal static class RuleSelfCheck
{
    internal static RuleSelfCheckResult Run(
        IEnumerable<IReadOnlyList<PostalRuleData>> sortedGroups,
        IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        var result = new RuleSelfCheckResult();
        foreach (var group in sortedGroups)
        {
            foreach (var row in group)
            {
                // 補上的附號段沒有自己的 SCOOP，由範圍那一列的迄點查到它
                var rule = encoded[row];
                if (rule.IsEndSubNumberPiece || !ScopeText.TryParse(row.Scope, out var scope))
                {
                    continue;
                }

                var seen = new HashSet<string>();
                foreach (var point in new[] { scope.Start, scope.End })
                {
                    // 同號的「全部附號」迄點沒有可查的門牌，起點已經查過那個號
                    var openSubEnd = (point == scope.End) && (point?.SubNumber == ScopeText.AllSubNumbers) && (scope.Start?.Number == point.Number);
                    if ((point is null) || openSubEnd || !TryMakeProbe(rule, point, out var probe) || !seen.Add(probe.Label))
                    {
                        continue;
                    }

                    var winner = Match(group, encoded, probe);
                    if ((winner is not null) && (winner.ZipCode == row.ZipCode))
                    {
                        result.Own++;
                    }
                    else if ((winner is not null) && IsNarrower(encoded[winner], rule))
                    {
                        result.Claimed++;
                    }
                    else if ((winner is not null) && (winner.Scope == row.Scope))
                    {
                        result.Duplicates++;
                    }
                    else
                    {
                        result.Suspects.Add(new RuleSelfCheckProbe(row, probe.Label, winner));
                    }
                }
            }
        }

        return result;
    }

    /// <summary>一列 SCOOP 明寫的端點要查的門牌：門牌端點查那個門牌（限定樓層的列帶第一個樓層），巷弄端點查那條巷弄裡的 1號。</summary>
    internal static bool TryMakeProbe(EncodedRule rule, ScopePoint point, out Probe probe)
    {
        var floor = rule.FloorStart ?? 0;
        var floorLabel = rule.FloorStart.HasValue ? $"{floor}樓" : string.Empty;
        if (point.Unit is ScopeUnit.Number)
        {
            var sub = (point.SubNumber == ScopeText.AllSubNumbers) ? 0 : point.SubNumber;
            var label = ((sub > 0) ? $"{point.Number}之{sub}號" : $"{point.Number}號") + floorLabel;
            probe = new Probe(label, point.Number, sub, rule.LaneStart ?? 0, rule.LaneSub, rule.AlleyStart ?? 0, rule.AlleySub, floor);
            return true;
        }

        // 巷弄端點：查那條巷弄裡的 1號
        var unit = (point.Unit is ScopeUnit.Lane) ? "巷" : "弄";
        if (rule.AlleyStart.HasValue)
        {
            // 弄裡沒有更下一層的巷弄號可比
            probe = default;
            return false;
        }

        var lane = rule.LaneStart ?? ((point.Unit is ScopeUnit.Lane) ? point.Number : 0);
        var laneSub = rule.LaneStart.HasValue ? rule.LaneSub : ((point.Unit is ScopeUnit.Lane) ? point.SubNumber : 0);
        var alley = (rule.LaneStart.HasValue || (point.Unit is ScopeUnit.Alley)) ? point.Number : 0;
        var alleySub = (alley != 0) ? point.SubNumber : 0;
        var substreetLabel = (point.SubNumber > 0) ? $"{point.Number}之{point.SubNumber}{unit}" : $"{point.Number}{unit}";
        probe = new Probe(substreetLabel, 1, 0, lane, laneSub, alley, alleySub, floor);
        return true;
    }

    /// <summary>用排好的一條路的列查一個門牌，挑法和 <see cref="PostalRuleSet.TryMatch"/> 共用 <see cref="PostalMatchPicker"/>；查不到時為 <see langword="null"/>。</summary>
    internal static PostalRuleData? Match(IReadOnlyList<PostalRuleData> group, IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded, Probe probe)
    {
        var picker = new PostalMatchPicker();
        for (var i = 0; i < group.Count; i++)
        {
            var rule = encoded[group[i]];
            var flags = ScopeRuleEncoder.GetFlags(rule);
            var match = PostalRuleSet.Verify(
                flags,
                rule.NumberStart, rule.NumberEnd,
                rule.LaneStart ?? 0, rule.LaneEnd ?? 0, rule.AlleyStart ?? 0, rule.AlleyEnd ?? 0,
                rule.SubStart, rule.SubEnd, rule.FloorStart ?? 0, rule.FloorEnd ?? 0, rule.LaneSub, rule.AlleySub,
                probe.Number, probe.SubNumber, probe.Lane, probe.LaneSub, probe.Alley, probe.AlleySub, probe.Floor);
            if (picker.Offer(i, match, flags))
            {
                break;
            }
        }

        return (picker.Result >= 0) ? group[picker.Result] : null;
    }

    private static bool IsNarrower(EncodedRule winner, EncodedRule rule)
    {
        var winnerDepth = (winner.LaneStart.HasValue ? 2 : 0) + (winner.AlleyStart.HasValue ? 1 : 0);
        var ruleDepth = (rule.LaneStart.HasValue ? 2 : 0) + (rule.AlleyStart.HasValue ? 1 : 0);
        if (winnerDepth != ruleDepth)
        {
            return winnerDepth > ruleDepth;
        }

        var winnerSpan = ScopeRuleEncoder.GetSpan(winner);
        var ruleSpan = ScopeRuleEncoder.GetSpan(rule);
        if (winnerSpan != ruleSpan)
        {
            return winnerSpan < ruleSpan;
        }

        return winner.FloorStart.HasValue && !rule.FloorStart.HasValue;
    }

    /// <summary>查詢的門牌；<paramref name="Floor"/> 為 0 時沒寫樓層。</summary>
    internal readonly record struct Probe(string Label, int Number, int SubNumber, int Lane, int LaneSub, int Alley, int AlleySub, int Floor);
}
