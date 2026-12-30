namespace TaiwanUtilities.Builder;

using System;
using System.Collections.Generic;

using TaiwanUtilities;

/// <summary>一筆 rall1 資料列編進 PostalData 規則陣列的值。</summary>
internal sealed record EncodedRule
{
    public required int? LaneStart { get; set; }

    public required int? LaneEnd { get; set; }

    public required int? AlleyStart { get; set; }

    public required int? AlleyEnd { get; set; }

    /// <summary>前綴巷的附號（「439之17巷」的 17）；沒有附號時為 0。</summary>
    public int LaneSub { get; set; }

    /// <summary>前綴弄的附號（「22之12弄」的 12）；沒有附號時為 0。</summary>
    public int AlleySub { get; set; }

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

    /// <summary>起點寫的是巷或弄（「101巷以上」），不是門牌。</summary>
    public required bool StartsAtSubstreet { get; set; }

    /// <summary>迄點寫的是巷或弄（「至 320巷」），不是門牌。</summary>
    public required bool EndsAtSubstreet { get; set; }

    /// <summary>限定樓層起（地下為負）；不限樓層時為 <see langword="null"/>。</summary>
    public required int? FloorStart { get; set; }

    /// <summary>限定樓層迄（「以上」為 99）；不限樓層時為 <see langword="null"/>。</summary>
    public required int? FloorEnd { get; set; }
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
            LaneSub = scope.LaneSub,
            AlleySub = scope.AlleySub,
            NumberStart = 0,
            SubStart = 0,
            NumberEnd = int.MaxValue,
            SubEnd = int.MaxValue,
            Parity = scope.Parity,
            CoversSubstreets = CoversSubstreets(scope),
            StartsAtSubstreet = scope.Start is { Unit: not ScopeUnit.Number },
            EndsAtSubstreet = scope.End is { Unit: not ScopeUnit.Number },
            FloorStart = scope.FloorStart,
            FloorEnd = scope.FloorEnd,
        };

        if (scope.Start is { } start)
        {
            // 巷弄端點從該巷弄的開頭算起；有附號的巷弄（「5之1巷以上」）從那個附號起
            rule.NumberStart = start.Number;
            rule.SubStart = start.SubNumber;
        }

        if (scope.End is { } end)
        {
            // 「318號」連同其附號、「62巷」連同整條巷；只有寫明附號的迄點才截在該附號
            rule.NumberEnd = end.Number;
            rule.SubEnd = (end.SubNumber > 0) ? end.SubNumber : int.MaxValue;
        }

        return rule;
    }

    /// <summary>PostalData.RuleFlags 的位元：bit0 有前綴巷、bit1 有前綴弄、bits2-3 單雙號、bit4 涵蓋巷弄、bit5 起點是巷弄、bit6 迄點是巷弄、bit7 限定樓層。</summary>
    internal static int GetFlags(EncodedRule rule)
    {
        if ((rule.Parity < 0) || (rule.Parity > 2))
        {
            throw new InvalidOperationException($"EvenOdd 值 {rule.Parity} 超出 flags 編碼範圍（0-2）");
        }

        var flags = rule.Parity << 2;
        flags |= rule.LaneStart.HasValue ? 1 : 0;
        flags |= rule.AlleyStart.HasValue ? 2 : 0;
        flags |= rule.CoversSubstreets ? 16 : 0;
        flags |= rule.StartsAtSubstreet ? 32 : 0;
        flags |= rule.EndsAtSubstreet ? 64 : 0;
        flags |= rule.FloorStart.HasValue ? 128 : 0;
        return flags;
    }

    /// <summary>把同一條路的列排成比對順序（先截掉碰到兄弟列附號起點的迄點，再排序）。</summary>
    internal static void Order(List<PostalRuleData> group, IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        TrimEndsBeforeSiblingStarts(group.ConvertAll(r => encoded[r]));
        group.Sort((a, b) => Compare(encoded[a], encoded[b]));
    }

    /// <summary>規則在同一路段內的比對順序：先比所在巷弄，再比範圍寬窄，窄的在前。</summary>
    /// <remarks>
    /// 寬範圍裡另列的門牌或一小段是例外（大樓、大宗戶、另一個投遞區），不論寬範圍的端點帶不帶附號、限不限單雙號都該先比；
    /// 寬度相同時才看附號、單雙號等明確程度。
    /// </remarks>
    internal static int Compare(EncodedRule left, EncodedRule right)
    {
        var byContainer = GetContainerDepth(right).CompareTo(GetContainerDepth(left));
        if (byContainer != 0)
        {
            return byContainer;
        }

        var bySpan = GetSpan(left).CompareTo(GetSpan(right));
        if (bySpan != 0)
        {
            return bySpan;
        }

        // 限定樓層的列只收寫了那些樓層的地址，同寬時先比
        var byFloor = right.FloorStart.HasValue.CompareTo(left.FloorStart.HasValue);
        if (byFloor != 0)
        {
            return byFloor;
        }

        return GetSpecificity(right).CompareTo(GetSpecificity(left));
    }

    /// <summary>範圍的迄點若正好是同層另一列的起點附號（「316號」旁另列「雙 316之   1號至 318號」），把迄點截在那個附號之前。</summary>
    /// <remarks>否則較窄的「316號」會連 316之1號 一起收走；只寫一個號的附號範圍（「285之   1號至之   8號」）不截，它比「285號」先比對就夠了。</remarks>
    internal static void TrimEndsBeforeSiblingStarts(IReadOnlyList<EncodedRule> group)
    {
        foreach (var rule in group)
        {
            if ((rule.SubEnd != int.MaxValue) || (rule.NumberEnd == int.MaxValue))
            {
                continue;
            }

            foreach (var sibling in group)
            {
                var sameLevel = (sibling.LaneStart == rule.LaneStart) && (sibling.AlleyStart == rule.AlleyStart)
                    && (sibling.LaneSub == rule.LaneSub) && (sibling.AlleySub == rule.AlleySub)
                    && !sibling.FloorStart.HasValue && !rule.FloorStart.HasValue;
                var startsInsideTheEnd = (sibling.NumberStart == rule.NumberEnd) && (sibling.SubStart > 0);
                var spansPastTheNumber = (sibling.NumberEnd > sibling.NumberStart) || (sibling.SubEnd == int.MaxValue);
                var parityAllowsTheNumber = (sibling.Parity == 0) || ((sibling.NumberStart & 1) == (sibling.Parity & 1));
                if (!ReferenceEquals(sibling, rule) && sameLevel && startsInsideTheEnd && spansPastTheNumber && parityAllowsTheNumber)
                {
                    rule.SubEnd = Math.Min(rule.SubEnd, sibling.SubStart - 1);
                }
            }
        }
    }

    private static int GetSpecificity(EncodedRule rule)
    {
        var score = 0;
        if (rule.LaneStart.HasValue)
        {
            score += 1000;
        }

        if (rule.AlleyStart.HasValue)
        {
            score += 500;
        }

        if (rule.SubStart > 0)
        {
            score += 100;
        }

        if ((rule.SubEnd > 0) && (rule.SubEnd < int.MaxValue))
        {
            score += 100;
        }

        if (rule.NumberStart == rule.NumberEnd)
        {
            score += 50;
        }

        if ((rule.NumberStart > 0) || (rule.NumberEnd < int.MaxValue))
        {
            score += 20;
        }

        if (rule.Parity != 0)
        {
            score += 10;
        }

        return score;
    }

    private static int GetContainerDepth(EncodedRule rule)
    {
        return (rule.LaneStart.HasValue ? 2 : 0) + (rule.AlleyStart.HasValue ? 1 : 0);
    }

    private static long GetSpan(EncodedRule rule)
    {
        return (long)rule.NumberEnd - rule.NumberStart;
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
