namespace TaiwanUtilities.Builder;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>投遞範圍端點的單位：門牌、巷或弄。</summary>
internal enum ScopeUnit
{
    Number,
    Lane,
    Alley,
}

/// <summary>投遞範圍的形狀。</summary>
internal enum ScopeKind
{
    /// <summary>全、單全、雙全。</summary>
    Whole,

    /// <summary>單一門牌，如「1號」「202之1號」。</summary>
    Point,

    /// <summary>以上：只有起點。</summary>
    From,

    /// <summary>以下：只有迄點。</summary>
    UpTo,

    /// <summary>至：起迄都有；「含附號」「附號」等寫法也換算成起迄。</summary>
    Between,
}

/// <summary>投遞範圍的一個端點，如「62巷」「399之8號」。</summary>
internal sealed record ScopePoint
{
    public required int Number { get; set; }

    /// <summary>附號；0 為沒有附號，<see cref="ScopeText.AllSubNumbers"/> 為含全部附號。</summary>
    public required int SubNumber { get; set; }

    public required ScopeUnit Unit { get; set; }
}

/// <summary>依 rall1 的 SCOOP 欄位文法解析出的投遞範圍。</summary>
/// <remarks>
/// 文法：［前綴巷］［前綴弄］［單｜雙｜連］範圍［樓層］。
/// 前綴巷弄是規則所在的巷弄；範圍裡的「巷」「弄」則是起迄點，兩者在 DBF 都寫進 LANE／ALLEY 欄，只有 SCOOP 分得出來。
/// </remarks>
internal sealed record ScopeText
{
    /// <summary>附號的「含全部附號」哨兵值。</summary>
    internal const int AllSubNumbers = int.MaxValue;

    private static readonly Regex s_grammar = new Regex(
        "^(?:(?<lane>[0-9]+)(?:之(?<laneSub>[0-9]+))?巷)?" +
        "(?:(?<alley>[0-9]+)(?:之(?<alleySub>[0-9]+))?弄)?" +
        "(?<parity>[單雙連])?" +
        "(?:(?<whole>全)" +
        "|(?<subOnly>[0-9]+)附號" +
        "|(?<withSub>[0-9]+)號含附號(?<withSubUpTo>以下)?" +
        "|(?<subFrom>[0-9]+)之(?<subFromSub>[0-9]+)號及以上附號" +
        "|(?<start>[0-9]+)(?:之(?<startSub>[0-9]+))?(?<startUnit>[號巷弄])" +
        "(?:(?<direction>以上|以下)" +
        "|至(?:(?<end>[0-9]+)(?:之(?<endSub>[0-9]+))?(?<endUnit>[號巷弄])|之(?<sameEndSub>[0-9]+)號)(?<endWithSub>含附號)?)?)" +
        "(?<floor>(?<basement>地下)?(?<floorStart>[0-9]+)樓" +
        "(?:(?<floorDirection>以上|以下)|至(?<floorEndBasement>地下)?(?<floorEnd>[0-9]+)樓)?)?$",
        RegexOptions.CultureInvariant);

    /// <summary>前綴巷（規則所在的巷）；「439之17巷」為 439，附號另存在 <see cref="LaneSub"/>（DBF 的 LANE 欄存不下）。</summary>
    public required int? Lane { get; set; }

    /// <summary>前綴巷的附號（「439之17巷」的 17）；沒有附號時為 0。</summary>
    public int LaneSub { get; set; }

    /// <summary>前綴弄（規則所在的弄）。</summary>
    public required int? Alley { get; set; }

    /// <summary>前綴弄的附號（「22之12弄」的 12）；沒有附號時為 0。</summary>
    public int AlleySub { get; set; }

    /// <summary>0 為不限（含「連」）、1 為單號、2 為雙號，與 DBF 的 EVEN 欄同義。</summary>
    public required int Parity { get; set; }

    public required ScopeKind Kind { get; set; }

    public required ScopePoint? Start { get; set; }

    public required ScopePoint? End { get; set; }

    /// <summary>樓層起，沿用 DBF 的 FLOOR 寫法（地下為負、「以下」從 1 起）。</summary>
    public required int? FloorStart { get; set; }

    /// <summary>樓層迄，沿用 DBF 的 FLOOR1 寫法（「以上」為 99）。</summary>
    public required int? FloorEnd { get; set; }

    /// <summary>樓層的寫法：單一樓層、以上、以下或至；不限樓層時為 <see langword="null"/>。</summary>
    public required ScopeKind? FloorKind { get; set; }

    /// <summary>解析 SCOOP；不符文法時回傳 <see langword="false"/>。</summary>
    internal static bool TryParse(string? text, [NotNullWhen(true)] out ScopeText? scope)
    {
        scope = null;
        var match = s_grammar.Match(Regex.Replace(text ?? string.Empty, "\\s+", string.Empty));
        if (!match.Success)
        {
            // 文法外的寫法，交給呼叫端拒絕
            return false;
        }

        var kind = default(ScopeKind);
        var start = default(ScopePoint);
        var end = default(ScopePoint);
        if (match.Groups["whole"].Success)
        {
            kind = ScopeKind.Whole;
        }
        else if (match.Groups["subOnly"].Success)
        {
            // 「151附號」：151 的全部附號，不含 151號 本身
            kind = ScopeKind.Between;
            start = Number(match, "subOnly", 1);
            end = Number(match, "subOnly", AllSubNumbers);
        }
        else if (match.Groups["withSub"].Success)
        {
            kind = match.Groups["withSubUpTo"].Success ? ScopeKind.UpTo : ScopeKind.Between;
            start = match.Groups["withSubUpTo"].Success ? null : Number(match, "withSub", 0);
            end = Number(match, "withSub", AllSubNumbers);
        }
        else if (match.Groups["subFrom"].Success)
        {
            kind = ScopeKind.Between;
            start = Number(match, "subFrom", ToInt(match.Groups["subFromSub"].Value));
            end = Number(match, "subFrom", AllSubNumbers);
        }
        else
        {
            var first = Point(match, "start", "startSub", "startUnit");
            if (match.Groups["direction"].Success)
            {
                var upTo = match.Groups["direction"].Value == "以下";
                kind = upTo ? ScopeKind.UpTo : ScopeKind.From;
                start = upTo ? null : first;
                end = upTo ? first : null;
            }
            else if (match.Groups["end"].Success || match.Groups["sameEndSub"].Success)
            {
                kind = ScopeKind.Between;
                start = first;
                end = match.Groups["end"].Success
                    ? Point(match, "end", "endSub", "endUnit")
                    : Number(match, "start", ToInt(match.Groups["sameEndSub"].Value));
                if (match.Groups["endWithSub"].Success)
                {
                    end = end with { SubNumber = AllSubNumbers };
                }
            }
            else if (first.Unit is ScopeUnit.Number)
            {
                kind = ScopeKind.Point;
                start = first;
                end = first;
            }
            else
            {
                // 單獨一個「N巷」不是投遞範圍
                return false;
            }
        }

        var (floorStart, floorEnd, floorKind) = Floors(match);
        scope = new ScopeText
        {
            Lane = OptionalInt(match, "lane"),
            LaneSub = OptionalInt(match, "laneSub") ?? 0,
            Alley = OptionalInt(match, "alley"),
            AlleySub = OptionalInt(match, "alleySub") ?? 0,
            Parity = match.Groups["parity"].Value switch
            {
                "單" => 1,
                "雙" => 2,
                _ => 0,
            },
            Kind = kind,
            Start = start,
            End = end,
            FloorStart = floorStart,
            FloorEnd = floorEnd,
            FloorKind = floorKind,
        };
        return true;
    }

    private static (int? Start, int? End, ScopeKind? Kind) Floors(Match match)
    {
        if (!match.Groups["floor"].Success)
        {
            return (null, null, null);
        }

        var first = ToInt(match.Groups["floorStart"].Value) * (match.Groups["basement"].Success ? -1 : 1);
        if (match.Groups["floorEnd"].Success)
        {
            return (first, ToInt(match.Groups["floorEnd"].Value) * (match.Groups["floorEndBasement"].Success ? -1 : 1), ScopeKind.Between);
        }

        return match.Groups["floorDirection"].Value switch
        {
            "以上" => (first, 99, ScopeKind.From),
            "以下" => (1, first, ScopeKind.UpTo),
            _ => (first, first, ScopeKind.Point),
        };
    }

    private static ScopePoint Point(Match match, string number, string subNumber, string unit)
    {
        return new ScopePoint
        {
            Number = ToInt(match.Groups[number].Value),
            SubNumber = match.Groups[subNumber].Success ? ToInt(match.Groups[subNumber].Value) : 0,
            Unit = match.Groups[unit].Value switch
            {
                "巷" => ScopeUnit.Lane,
                "弄" => ScopeUnit.Alley,
                _ => ScopeUnit.Number,
            },
        };
    }

    private static ScopePoint Number(Match match, string number, int subNumber)
    {
        return new ScopePoint
        {
            Number = ToInt(match.Groups[number].Value),
            SubNumber = subNumber,
            Unit = ScopeUnit.Number,
        };
    }

    private static int? OptionalInt(Match match, string group)
    {
        return match.Groups[group].Success ? ToInt(match.Groups[group].Value) : null;
    }

    private static int ToInt(string value)
    {
        return int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
