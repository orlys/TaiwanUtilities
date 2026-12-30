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

    /// <summary>從範圍迄點拆出的附號段（「N之1號至N之k號」），不是 rall1 的一列，見 <see cref="ScopeRuleEncoder.AddEndSubNumberPieces"/>。</summary>
    public bool IsEndSubNumberPiece { get; init; }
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

    /// <summary>把同一條路的列排成比對順序（先補上迄點的附號段、截掉碰到兄弟列附號起點的迄點，再排序）。</summary>
    internal static void Order(List<PostalRuleData> group, IDictionary<PostalRuleData, EncodedRule> encoded)
    {
        AddEndSubNumberPieces(group, encoded);
        TrimEndsBeforeSiblingStarts(group.ConvertAll(r => encoded[r]));
        group.Sort(CompareRows);

        // 同一個 SCOOP 有兩個郵遞區號（同一門牌的不同大宗戶）時郵遞區號小的在前；官方答案不是它的門牌記在官方答案表（OfficialAnswers.tsv），查詢時先比；
        // 其他比不出先後的列也因此有固定順序（List.Sort 不穩定）
        int CompareRows(PostalRuleData a, PostalRuleData b)
        {
            var byRule = Compare(encoded[a], encoded[b]);
            return (byRule != 0) ? byRule : string.CompareOrdinal(a.ZipCode, b.ZipCode);
        }
    }

    /// <summary>範圍迄於「N之k號」而同層另列「N號」時（館南「連 239號至 261之   2號」與「 261號」），補一列「N之1號至N之k號」給範圍。</summary>
    /// <remarks>
    /// 「N號」比範圍窄、先比對，又連同附號都收，會把範圍明寫的 N之1 到 N之k 收走；
    /// 補上的附號段比「N號」更明確、排在它前面，N號 本身和 N之(k+1) 以後仍歸「N號」。補的列沿用範圍那一列的郵遞區號和 SCOOP。
    /// </remarks>
    internal static void AddEndSubNumberPieces(List<PostalRuleData> group, IDictionary<PostalRuleData, EncodedRule> encoded)
    {
        foreach (var row in group.ToArray())
        {
            var rule = encoded[row];
            var endsAtASubNumber = (rule.SubEnd > 0) && (rule.SubEnd != int.MaxValue) && (rule.NumberStart < rule.NumberEnd) && !rule.FloorStart.HasValue;
            if (endsAtASubNumber && group.Exists(other => IsWholeNumberRowAt(encoded[other], rule)))
            {
                var piece = row.Copy();
                group.Add(piece);
                encoded[piece] = rule with
                {
                    NumberStart = rule.NumberEnd,
                    SubStart = 1,
                    CoversSubstreets = false,
                    StartsAtSubstreet = false,
                    EndsAtSubstreet = false,
                    IsEndSubNumberPiece = true,
                };
            }
        }
    }

    // 同層、不限樓層、只寫一個號且連同全部附號的列（「 261號」）
    private static bool IsWholeNumberRowAt(EncodedRule other, EncodedRule rule)
    {
        return (other.NumberStart == rule.NumberEnd) && (other.NumberEnd == rule.NumberEnd)
            && (other.SubStart == 0) && (other.SubEnd == int.MaxValue) && !other.FloorStart.HasValue
            && (other.LaneStart == rule.LaneStart) && (other.AlleyStart == rule.AlleyStart)
            && (other.LaneSub == rule.LaneSub) && (other.AlleySub == rule.AlleySub);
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

        // 只差樓層的列（「2樓以下」「3樓以上」），含 1 樓的在前：沒寫樓層的地址照 1 樓算，巷口門牌只勉強符合時也一樣
        var byGroundFloor = IncludesGroundFloor(right).CompareTo(IncludesGroundFloor(left));
        if (byGroundFloor != 0)
        {
            return byGroundFloor;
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

    private static bool IncludesGroundFloor(EncodedRule rule)
    {
        return (rule.FloorStart <= 1) && (rule.FloorEnd >= 1);
    }

    private static int GetContainerDepth(EncodedRule rule)
    {
        return (rule.LaneStart.HasValue ? 2 : 0) + (rule.AlleyStart.HasValue ? 1 : 0);
    }

    /// <summary>範圍的寬度：起迄的號碼差（單、雙號不另外折算）。</summary>
    internal static long GetSpan(EncodedRule rule)
    {
        return (long)rule.NumberEnd - rule.NumberStart;
    }

    private static bool CoversSubstreets(ScopeText scope)
    {
        return scope.Kind switch
        {
            ScopeKind.Point => false,

            // 同一個號的附號範圍不跨號：從 N號 本身起、連同附號的（「9號含附號」「2號至 2之10號」）涵蓋從 N號 岔出去的 N巷，
            // 但比對時排在涵蓋 N號 的路段範圍之後（PostalRuleSet.LaneOfADoorMatch）；
            // 只有附號的（「403之1號至之8號」）不涵蓋；單一門牌「N號」也不涵蓋（官方查詢對這種巷查不到 3+3）
            ScopeKind.Between => (scope.Start!.Number != scope.End!.Number)
                || (scope.Start.Unit is not ScopeUnit.Number)
                || (scope.End.Unit is not ScopeUnit.Number)
                || ((scope.Start.SubNumber == 0) && (scope.End.SubNumber > 0)),
            _ => true,
        };
    }
}
