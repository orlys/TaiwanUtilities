namespace TaiwanUtilities.Builder;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using TaiwanUtilities;
using TaiwanUtilities.Internals;

/// <summary>讀取並檢查官方答案表（OfficialAnswers.tsv），把它編成查詢時先比對的規則。</summary>
/// <remarks>
/// 表裡是 rall1 對同一個門牌列了不只一個郵遞區號的門牌，答案來自中華郵政的 3+3 郵遞區號查詢或中華郵政人員的答覆，
/// 而且一定是 rall1 的其中一個。每一列附上查過的門牌，以及查詢當時 rall1 在這些門牌上的候選郵遞區號：
/// 產生器檢查答案在候選裡、門牌都在範圍內，候選和現在的 rall1 不同就代表前提變了，要重新查證。
/// </remarks>
internal static class OfficialAnswers
{
    private const string ResourceName = "OfficialAnswers.tsv";

    private const string Columns = "縣市、行政區、路名、範圍、郵遞區號、查過的門牌、rall1 候選郵遞區號";

    /// <summary>表自己的範圍寫法（rall1 SCOOP 沒有）：這條路的每一條巷，含 N之k巷，連同巷裡的弄；路上的門牌和直接在路上的弄不收。</summary>
    internal const string EveryLane = "各巷全";

    private static readonly Regex s_zipCode = new Regex("^[0-9]{6}$", RegexOptions.CultureInvariant);

    private static readonly Regex s_door = new Regex(
        "^(?:(?<lane>[0-9]+)巷)?(?:(?<alley>[0-9]+)弄)?(?<number>[0-9]+)(?:之(?<sub>[0-9]+))?號(?:(?<floor>[0-9]+)樓)?$",
        RegexOptions.CultureInvariant);

    /// <summary>內嵌在產生器裡的官方答案表全文。</summary>
    internal static string ReadEmbedded()
    {
        using var stream = typeof(OfficialAnswers).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"找不到內嵌的 {ResourceName}");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    /// <summary>解析官方答案表；格式不對的列記進 <paramref name="issues"/>，不收。</summary>
    internal static List<OfficialAnswer> Parse(string text, List<string> issues)
    {
        var answers = new List<OfficialAnswer>();
        var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if ((line.Length == 0) || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var fields = line.Split(new[] { "\t" }, StringSplitOptions.None).Select(f => f.Trim()).ToArray();
            if (fields.Length != 7)
            {
                issues.Add($"第 {i + 1} 行：要有 7 欄（{Columns}），這行有 {fields.Length} 欄");
                continue;
            }

            if (!s_zipCode.IsMatch(fields[4]))
            {
                issues.Add($"第 {i + 1} 行：郵遞區號「{fields[4]}」不是 6 碼數字");
                continue;
            }

            if (!TryParseZipCodes(fields[6], out var candidates))
            {
                issues.Add($"第 {i + 1} 行：rall1 候選郵遞區號「{fields[6]}」要是以 / 分隔的 6 碼數字，答案一定是其中一個");
                continue;
            }

            if (!candidates.Contains(fields[4], StringComparer.Ordinal))
            {
                issues.Add($"第 {i + 1} 行：郵遞區號 {fields[4]} 不在 rall1 候選郵遞區號 {Format(candidates)} 裡，答案只能是 rall1 在這些門牌上給的郵遞區號");
                continue;
            }

            var labels = fields[5].Split(new[] { "、" }, StringSplitOptions.RemoveEmptyEntries);
            if (labels.Length == 0)
            {
                issues.Add($"第 {i + 1} 行：沒有查過的門牌");
                continue;
            }

            var doors = new List<RuleSelfCheck.Probe>();
            foreach (var label in labels)
            {
                if (!TryParseDoor(label.Trim(), out var door))
                {
                    issues.Add($"第 {i + 1} 行：看不懂查過的門牌「{label}」");
                    continue;
                }

                doors.Add(door);
            }

            if (doors.Count < labels.Length)
            {
                continue;
            }

            answers.Add(new OfficialAnswer
            {
                Line = i + 1,
                City = fields[0],
                District = fields[1],
                Road = fields[2],
                Scope = fields[3],
                ZipCode = fields[4],
                Doors = doors,
                Rall1ZipCodes = candidates,
            });
        }

        return answers;
    }

    /// <summary>
    /// 對照 rall1 檢查每一列：路在 rall1 裡、範圍合文法、查過的門牌都在範圍內、
    /// 同一條路沒有重複或重疊的範圍、範圍裡沒有比它窄、郵遞區號不同的 rall1 列（官方答案先比，會把那一列的門牌蓋掉），
    /// rall1 在查過的門牌上的候選郵遞區號和表上記的相同，而且範圍裡的每個門牌（查過的門牌、主號與 rall1 列明寫的端點）rall1 都給了這個郵遞區號。
    /// </summary>
    /// <param name="groups">rall1 依「縣市|行政區|路名」分組、排好比對順序的列。</param>
    /// <param name="encoded">rall1 各列的規則。</param>
    internal static List<string> Validate(
        IReadOnlyList<OfficialAnswer> answers,
        IReadOnlyDictionary<string, List<PostalRuleData>> groups,
        IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        var issues = new List<string>();
        var seen = new HashSet<(string Key, string Scope)>();
        var rules = new List<(OfficialAnswer Answer, EncodedRule Rule)>();
        foreach (var answer in answers)
        {
            var place = Place(answer);
            if (!groups.TryGetValue(Key(answer), out var group))
            {
                issues.Add($"{place}：rall1 沒有這條路");
                continue;
            }

            if (!TryEncode(answer.Scope, out var rule))
            {
                issues.Add($"{place}：範圍不合 SCOOP 文法，也不是「{EveryLane}」");
                continue;
            }

            if (!seen.Add((Key(answer), Normalize(answer.Scope))))
            {
                issues.Add($"{place}：同一條路已經有這個範圍");
            }

            rules.Add((answer, rule));
            foreach (var door in answer.Doors.Where(d => !Covers(rule, d)))
            {
                issues.Add($"{place}：查過的門牌 {door.Label} 不在範圍內");
            }

            foreach (var (row, probe) in FindShadowedDoors(answer, rule, group, encoded))
            {
                issues.Add($"{place}：會蓋掉 rall1 較窄的「{row.Scope?.Trim()}」{row.ZipCode} 的 {probe.Label}");
            }

            var candidates = FindRall1ZipCodes(answer, group, encoded);
            if (!candidates.SequenceEqual(answer.Rall1ZipCodes, StringComparer.Ordinal))
            {
                issues.Add(
                    $"{place}：rall1 在查過的門牌上的候選郵遞區號從 {Format(answer.Rall1ZipCodes)} 變成 {Format(candidates)}，"
                    + "rall1 改版了，官方答案要重新查證後再更新這一列");

                // 前提已經變了，整列要重新查證，不再逐一比門牌
                continue;
            }

            var missing = FindDoorsWithoutTheAnswer(answer, rule, group, encoded).Take(5).ToList();
            if (missing.Count > 0)
            {
                issues.Add(
                    $"{place}：rall1 在 {string.Join("、", missing)} 上沒有給 {answer.ZipCode}，"
                    + "範圍裡每個門牌的答案都要是 rall1 給那個門牌的郵遞區號之一");
            }
        }

        foreach (var road in rules.GroupBy(r => Key(r.Answer)))
        {
            var onRoad = road.ToList();
            for (var i = 0; i < onRoad.Count; i++)
            {
                for (var j = i + 1; j < onRoad.Count; j++)
                {
                    if (Overlaps(onRoad[i].Rule, onRoad[j].Rule))
                    {
                        issues.Add($"{Place(onRoad[j].Answer)}：和第 {onRoad[i].Answer.Line} 行「{onRoad[i].Answer.Scope}」的範圍重疊");
                    }
                }
            }
        }

        return issues;
    }

    /// <summary>
    /// rall1 在這一列查過的門牌上的候選郵遞區號：每個門牌用排好的 rall1 查到的列和同一個 SCOOP 的列，加上範圍也收下這個門牌的列（範圍重疊），
    /// 郵遞區號依序排好、不重複。
    /// </summary>
    /// <param name="group">排好比對順序的 rall1 那條路的列。</param>
    internal static List<string> FindRall1ZipCodes(
        OfficialAnswer answer,
        IReadOnlyList<PostalRuleData> group,
        IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        var zipCodes = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var door in answer.Doors)
        {
            zipCodes.UnionWith(FindRall1ZipCodes(door, group, encoded));
        }

        return zipCodes.ToList();
    }

    /// <summary>rall1 在一個門牌上的候選郵遞區號：排好的 rall1 查到的列和同一個 SCOOP 的列，加上範圍也收下這個門牌的列。</summary>
    /// <param name="group">排好比對順序的 rall1 那條路的列。</param>
    internal static IEnumerable<string> FindRall1ZipCodes(
        RuleSelfCheck.Probe door,
        IReadOnlyList<PostalRuleData> group,
        IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        var winner = RuleSelfCheck.Match(group, encoded, door);
        foreach (var row in group)
        {
            var sameScopeAsWinner = (winner is not null) && (Normalize(row.Scope) == Normalize(winner.Scope));
            if (Covers(encoded[row], door) || sameScopeAsWinner)
            {
                yield return row.ZipCode;
            }
        }
    }

    /// <summary>
    /// 這一列的範圍收下、rall1 卻沒有給它郵遞區號的門牌：先查過的門牌，再來是 rall1 那條路各列明寫的端點（迄點寫到附號時連下一個附號），
    /// 與範圍裡的每個主號（「各巷全」是每一條巷的 1號）；沒寫上限的範圍查到 rall1 那條路與查過的門牌寫到的最大號碼再加 2。
    /// </summary>
    /// <param name="group">排好比對順序的 rall1 那條路的列。</param>
    internal static IEnumerable<string> FindDoorsWithoutTheAnswer(
        OfficialAnswer answer,
        EncodedRule rule,
        IReadOnlyList<PostalRuleData> group,
        IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        // shortcut: 只查主號與 rall1 列明寫的端點（含巷弄端點），範圍裡其他附號與巷裡的門牌不逐一列舉；表收附號或巷弄很多的範圍時再補
        var doors = new List<RuleSelfCheck.Probe>(answer.Doors);
        var named = answer.Doors.Max(d => Math.Max(d.Number, d.Lane));
        foreach (var row in group)
        {
            var rowRule = encoded[row];
            named = new[] { named, rowRule.NumberStart, rowRule.NumberEnd, rowRule.LaneStart ?? 0, rowRule.LaneEnd ?? 0 }
                .Where(n => n < ushort.MaxValue)
                .Max();
            if (!ScopeText.TryParse(row.Scope, out var scope))
            {
                continue;
            }

            foreach (var point in new[] { scope.Start, scope.End }.OfType<ScopePoint>())
            {
                if (RuleSelfCheck.TryMakeProbe(rowRule, point, out var probe))
                {
                    doors.Add(probe);
                }
            }

            // 迄點寫到附號時（「單 1號至 49之 3號」）下一個附號已在範圍外，主號查不出這個分界，要另外查
            if ((scope.End is { Unit: ScopeUnit.Number, SubNumber: > 0 } end) &&
                (end.SubNumber < ScopeText.AllSubNumbers) &&
                RuleSelfCheck.TryMakeProbe(rowRule, end with { SubNumber = end.SubNumber + 1 }, out var next))
            {
                doors.Add(next);
            }
        }

        // 「各巷全」的號碼範圍是「全」，下面逐一列舉的就是巷號
        var first = Math.Max(1, rule.NumberStart);

        // 沒寫上限時，最大號碼之後各列的範圍都不再變；加 2 讓單號與雙號都各查到一個
        var last = (rule.NumberEnd == int.MaxValue) ? (named + 2) : rule.NumberEnd;
        var everyLane = rule.LaneEnd > rule.LaneStart;
        var layer = (rule.LaneStart.HasValue ? $"{rule.LaneStart}巷" : string.Empty)
            + (rule.AlleyStart.HasValue ? $"{rule.AlleyStart}弄" : string.Empty);
        var floor = rule.FloorStart ?? 0;
        var floorLabel = rule.FloorStart.HasValue ? $"{floor}樓" : string.Empty;
        var lane = rule.LaneStart ?? 0;
        var alley = rule.AlleyStart ?? 0;
        for (var n = first; n <= last; n++)
        {
            var door = everyLane
                ? new RuleSelfCheck.Probe($"{n}巷1號", 1, 0, n, 0, 0, 0, 0)
                : new RuleSelfCheck.Probe($"{layer}{n}號{floorLabel}", n, 0, lane, rule.LaneSub, alley, rule.AlleySub, floor);
            doors.Add(door);
        }

        return doors
            .Where(d => Covers(rule, d))
            .Where(d => !FindRall1ZipCodes(d, group, encoded).Contains(answer.ZipCode, StringComparer.Ordinal))
            .Select(d => d.Label)
            .Distinct(StringComparer.Ordinal);
    }

    /// <summary>
    /// 官方答案的範圍用 rall1 SCOOP 的意思編碼。「全」（單全、雙全、「23巷全」）收的和 rall1 同一個 SCOOP 一樣，連同其中的巷弄；
    /// 有端點的範圍只收地址就在這一層的門牌，範圍裡的巷弄照 rall1，要跟表走就另列那條巷（「23巷全」）；
    /// 單一門牌「N號」也不收它的附號，官方查的是那一個門牌，N之k號 rall1 常另外列。
    /// </summary>
    internal static EncodedRule Encode(ScopeText scope)
    {
        var rule = ScopeRuleEncoder.Encode(scope);
        rule.CoversSubstreets = rule.CoversSubstreets && (scope.Kind is ScopeKind.Whole);
        if ((scope.Kind is ScopeKind.Point) && (scope.Start!.SubNumber == 0))
        {
            rule.SubEnd = 0;
        }

        return rule;
    }

    /// <summary>把表裡的範圍編成規則：rall1 SCOOP 的寫法照 <see cref="Encode(ScopeText)"/>，「各巷全」編成涵蓋每一條巷的規則。</summary>
    internal static bool TryEncode(string text, [NotNullWhen(true)] out EncodedRule? rule)
    {
        rule = null;
        if (Normalize(text) == EveryLane)
        {
            // 巷號 1 起，執行期 Verify 對一段巷號不比巷的附號；「全」涵蓋巷裡的弄。
            // 迄點用 ushort.MaxValue 當不設上限：PostalData.LaneEnds 依最大值選型別，用 int.MaxValue 整個陣列會變成 int
            ScopeText.TryParse("全", out var whole);
            rule = ScopeRuleEncoder.Encode(whole!);
            rule.LaneStart = 1;
            rule.LaneEnd = ushort.MaxValue;
            return true;
        }

        if (!ScopeText.TryParse(text, out var scope))
        {
            return false;
        }

        rule = Encode(scope);
        return true;
    }

    /// <summary>
    /// 把每一列編成規則，依 rall1 分組的鍵歸到它的路。收件單位與投遞局沿用同一條路郵遞區號相同的 rall1 列，同一個 SCOOP 的優先。
    /// </summary>
    /// <remarks>呼叫前要先通過 <see cref="Parse"/> 與 <see cref="Validate"/>：答案是 rall1 的候選，這條路一定有郵遞區號相同的列。</remarks>
    internal static Dictionary<string, List<(PostalRuleData Row, EncodedRule Rule)>> ToRules(
        IReadOnlyList<OfficialAnswer> answers,
        IReadOnlyDictionary<string, List<PostalRuleData>> groups)
    {
        var result = new Dictionary<string, List<(PostalRuleData Row, EncodedRule Rule)>>(StringComparer.Ordinal);
        foreach (var answer in answers)
        {
            if (!TryEncode(answer.Scope, out var rule))
            {
                throw new InvalidDataException($"官方答案表第 {answer.Line} 行的範圍不合 SCOOP 文法：「{answer.Scope}」");
            }

            var group = groups[Key(answer)];
            var source = group.FirstOrDefault(r => (r.ZipCode == answer.ZipCode) && (Normalize(r.Scope) == Normalize(answer.Scope)))
                ?? group.First(r => r.ZipCode == answer.ZipCode);
            var row = new PostalRuleData
            {
                ZipCode = answer.ZipCode,
                City = answer.City,
                Area = answer.District,
                Road = answer.Road,
                Scope = answer.Scope,
                Department = source.Department,
                Office = source.Office,
            };

            if (!result.TryGetValue(Key(answer), out var rules))
            {
                rules = new List<(PostalRuleData Row, EncodedRule Rule)>();
                result[Key(answer)] = rules;
            }

            rules.Add((row, rule));
        }

        return result;
    }

    /// <summary>只靠 rall1 就查得到官方答案的列：每個查過的門牌都查到同樣的郵遞區號，而且查到的不是同一個 SCOOP 幾個郵遞區號裡排在前面的那個。</summary>
    /// <param name="groups">已經排好比對順序的 rall1 分組。</param>
    internal static List<OfficialAnswer> FindRedundant(
        IReadOnlyList<OfficialAnswer> answers,
        IReadOnlyDictionary<string, List<PostalRuleData>> groups,
        IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        var redundant = new List<OfficialAnswer>();
        foreach (var answer in answers)
        {
            var group = groups[Key(answer)];
            var settled = answer.Doors.All(door =>
            {
                var winner = RuleSelfCheck.Match(group, encoded, door);
                if (winner is null)
                {
                    return false;
                }

                var tied = group.Where(r => Normalize(r.Scope) == Normalize(winner.Scope)).Any(r => r.ZipCode != winner.ZipCode);
                return (winner.ZipCode == answer.ZipCode) && !tied;
            });

            if (settled)
            {
                redundant.Add(answer);
            }
        }

        return redundant;
    }

    /// <summary>規則是否收下這個門牌：完全符合、明寫，或沒寫樓層時涵蓋 1 樓；和查詢時採用官方答案的條件相同。</summary>
    internal static bool Covers(EncodedRule rule, RuleSelfCheck.Probe door)
    {
        var match = PostalRuleSet.Verify(
            ScopeRuleEncoder.GetFlags(rule),
            rule.NumberStart, rule.NumberEnd,
            rule.LaneStart ?? 0, rule.LaneEnd ?? 0, rule.AlleyStart ?? 0, rule.AlleyEnd ?? 0,
            rule.SubStart, rule.SubEnd, rule.FloorStart ?? 0, rule.FloorEnd ?? 0, rule.LaneSub, rule.AlleySub,
            door.Number, door.SubNumber, door.Lane, door.LaneSub, door.Alley, door.AlleySub, door.Floor);
        return (match == PostalRuleSet.ExactMatch) || (match == PostalRuleSet.NamedMatch) || (match == PostalRuleSet.GroundFloorMatch);
    }

    /// <summary>
    /// 兩條官方答案的規則有沒有同時收下的門牌。官方列只收自己那一層（「全」與「各巷全」連同其中的巷弄），重疊時第一個重疊的號碼一定是起點較大者或它的下一號，
    /// 所以只查這兩號，附號、樓層、巷弄取兩條規則寫到的值（「各巷全」的巷號取起點 1，碰到別列的巷時取那一列的巷）。
    /// </summary>
    internal static bool Overlaps(EncodedRule a, EncodedRule b)
    {
        var start = Math.Max(1, Math.Max(a.NumberStart, b.NumberStart));
        var numbers = new[] { start, start + 1 };
        var subNumbers = new[] { 0, a.SubStart, b.SubStart, a.SubEnd, b.SubEnd }.Where(s => s < int.MaxValue).Distinct().ToArray();
        var floors = new[] { 0, a.FloorStart ?? 0, b.FloorStart ?? 0 }.Distinct().ToArray();
        var lanes = new[] { (Lane: a.LaneStart ?? 0, Sub: a.LaneSub), (Lane: b.LaneStart ?? 0, Sub: b.LaneSub) }.Distinct().ToArray();
        var alleys = new[] { (Alley: a.AlleyStart ?? 0, Sub: a.AlleySub), (Alley: b.AlleyStart ?? 0, Sub: b.AlleySub) }.Distinct().ToArray();
        foreach (var number in numbers)
        {
            foreach (var subNumber in subNumbers)
            {
                foreach (var floor in floors)
                {
                    foreach (var lane in lanes)
                    {
                        foreach (var alley in alleys)
                        {
                            var door = new RuleSelfCheck.Probe(string.Empty, number, subNumber, lane.Lane, lane.Sub, alley.Alley, alley.Sub, floor);
                            if (Covers(a, door) && Covers(b, door))
                            {
                                return true;
                            }
                        }
                    }
                }
            }
        }

        return false;
    }

    /// <summary>和 <see cref="Program"/> 分組用的鍵相同：「縣市|行政區|路名」。</summary>
    internal static string Key(OfficialAnswer answer)
    {
        return $"{answer.City}|{answer.District}|{answer.Road}";
    }

    /// <summary>候選郵遞區號在表裡的寫法（以 / 分隔）；錯誤訊息裡沒有候選時印 -，這種門牌不能列進表。</summary>
    internal static string Format(IReadOnlyList<string> zipCodes)
    {
        return (zipCodes.Count == 0) ? "-" : string.Join("/", zipCodes);
    }

    // 比官方答案這一列窄、郵遞區號不同的 rall1 列，它明寫的端點（「全」的列查那一層的第一個門牌）落在這一列的範圍裡。
    // 「各巷全」只比路上不分單雙號的「全」窄（那幾列的平手由候選郵遞區號把關）：其他列收到的巷都算被它蓋掉
    private static IEnumerable<(PostalRuleData Row, RuleSelfCheck.Probe Probe)> FindShadowedDoors(
        OfficialAnswer answer,
        EncodedRule rule,
        IReadOnlyList<PostalRuleData> group,
        IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        var everyLane = rule.LaneEnd > rule.LaneStart;
        foreach (var row in group)
        {
            var rowRule = encoded[row];
            var wholeRoad = !rowRule.LaneStart.HasValue && !rowRule.AlleyStart.HasValue && (rowRule.NumberStart == 0)
                && (rowRule.NumberEnd == int.MaxValue) && (rowRule.Parity == 0) && !rowRule.FloorStart.HasValue;
            var narrower = (ScopeRuleEncoder.Compare(rowRule, rule) < 0) || (everyLane && !wholeRoad);
            var sameScope = Normalize(row.Scope) == Normalize(answer.Scope);
            if (!narrower || sameScope || (row.ZipCode == answer.ZipCode) || rowRule.IsEndSubNumberPiece || !ScopeText.TryParse(row.Scope, out var rowScope))
            {
                continue;
            }

            // 同號的「全部附號」迄點沒有可查的門牌，同 RuleSelfCheck
            var openSubEnd = (rowScope.End?.SubNumber == ScopeText.AllSubNumbers) && (rowScope.Start?.Number == rowScope.End.Number);
            var points = new[] { rowScope.Start, openSubEnd ? null : rowScope.End }.OfType<ScopePoint>().ToList();
            if (points.Count == 0)
            {
                points.Add(new ScopePoint { Number = (rowRule.Parity == 2) ? 2 : 1, SubNumber = 0, Unit = ScopeUnit.Number });
            }

            // 路上涵蓋巷弄的列查它收的第一條巷：起點那一號的巷只勉強符合，往後找到它收的為止
            var laneProbes = (everyLane && !rowRule.LaneStart.HasValue && !rowRule.AlleyStart.HasValue && rowRule.CoversSubstreets)
                ? Enumerable.Range(Math.Max(1, rowRule.NumberStart), 3)
                    .Select(n => new RuleSelfCheck.Probe($"{n}巷1號", 1, 0, n, 0, 0, 0, 0))
                    .Where(p => Covers(rowRule, p))
                    .Take(1)
                : Enumerable.Empty<RuleSelfCheck.Probe>();

            // 單一門牌的列起迄是同一點，只報一次
            var probes = points
                .Select(p => (Made: RuleSelfCheck.TryMakeProbe(rowRule, p, out var probe), Probe: probe))
                .Where(p => p.Made)
                .Select(p => p.Probe)
                .Concat(laneProbes)
                .Where(p => Covers(rule, p))
                .Distinct();
            foreach (var probe in probes)
            {
                yield return (row, probe);
            }
        }
    }

    private static string Place(OfficialAnswer answer)
    {
        return $"第 {answer.Line} 行 {answer.City}{answer.District}{answer.Road}「{answer.Scope}」";
    }

    private static bool TryParseZipCodes(string text, out List<string> zipCodes)
    {
        zipCodes = new List<string>();
        var parts = text.Split('/');
        if (!parts.All(s_zipCode.IsMatch))
        {
            return false;
        }

        zipCodes = parts.Distinct(StringComparer.Ordinal).OrderBy(z => z, StringComparer.Ordinal).ToList();
        return true;
    }

    private static bool TryParseDoor(string label, out RuleSelfCheck.Probe door)
    {
        var match = s_door.Match(label);
        if (!match.Success)
        {
            door = default;
            return false;
        }

        door = new RuleSelfCheck.Probe(
            Label: label,
            Number: ToInt(match.Groups["number"]),
            SubNumber: ToInt(match.Groups["sub"]),
            Lane: ToInt(match.Groups["lane"]),
            LaneSub: 0,
            Alley: ToInt(match.Groups["alley"]),
            AlleySub: 0,
            Floor: ToInt(match.Groups["floor"]));
        return true;
    }

    private static int ToInt(Group group)
    {
        return group.Success ? int.Parse(group.Value, NumberStyles.None, CultureInfo.InvariantCulture) : 0;
    }

    private static string Normalize(string? scope)
    {
        return Regex.Replace(scope ?? string.Empty, "\\s+", string.Empty);
    }
}
