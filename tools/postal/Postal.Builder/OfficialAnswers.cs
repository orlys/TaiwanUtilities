namespace TaiwanUtilities.Builder;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using TaiwanUtilities;
using TaiwanUtilities.Internals;

/// <summary>讀取並檢查官方答案表（OfficialAnswers.tsv），把它編成查詢時先比對的規則。</summary>
/// <remarks>
/// 表裡是 rall1 推不出官方答案的門牌，答案來自中華郵政全國標準郵遞地址服務平臺的標準郵遞地址轉換。
/// 每一列附上向官方查過的門牌：產生器檢查它們都在範圍內，也用它們判斷 rall1 改版後這一列是不是已經多餘。
/// </remarks>
internal static class OfficialAnswers
{
    private const string ResourceName = "OfficialAnswers.tsv";

    private static readonly Regex s_zipCode = new Regex("^[0-9]{6}$", RegexOptions.CultureInvariant);

    private static readonly Regex s_door = new Regex(
        "^(?:(?<lane>[0-9]+)巷)?(?<number>[0-9]+)(?:之(?<sub>[0-9]+))?號(?:(?<floor>[0-9]+)樓)?$",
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
            if (fields.Length != 6)
            {
                issues.Add($"第 {i + 1} 行：要有 6 欄（縣市、行政區、路名、範圍、郵遞區號、查過的門牌），這行有 {fields.Length} 欄");
                continue;
            }

            if ((fields[4] != "-") && !s_zipCode.IsMatch(fields[4]))
            {
                issues.Add($"第 {i + 1} 行：郵遞區號「{fields[4]}」不是 6 碼數字，也不是代表查不到的 -");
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
                ZipCode = (fields[4] == "-") ? null : fields[4],
                Doors = doors,
            });
        }

        return answers;
    }

    /// <summary>對照 rall1 檢查每一列：路在 rall1 裡、郵遞區號前 3 碼是該行政區的、範圍合文法、查過的門牌都在範圍內、同一條路沒有重複的範圍，
    /// 而且範圍裡沒有比它窄、郵遞區號不同的 rall1 列（官方答案先比，會把那一列的門牌蓋掉）。</summary>
    /// <param name="groups">rall1 依「縣市|行政區|路名」分組的列。</param>
    /// <param name="encoded">rall1 各列的規則。</param>
    internal static List<string> Validate(
        IReadOnlyList<OfficialAnswer> answers,
        IReadOnlyDictionary<string, List<PostalRuleData>> groups,
        IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        var issues = new List<string>();
        var districtZipCodes = new Dictionary<(string City, string District), HashSet<string>>();
        foreach (var row in groups.Values.SelectMany(g => g))
        {
            if (!districtZipCodes.TryGetValue((row.City, row.Area), out var prefixes))
            {
                prefixes = new HashSet<string>(StringComparer.Ordinal);
                districtZipCodes[(row.City, row.Area)] = prefixes;
            }

            prefixes.Add(row.ZipCode.Substring(0, 3));
        }

        var seen = new HashSet<(string Key, string Scope)>();
        foreach (var answer in answers)
        {
            var place = $"第 {answer.Line} 行 {answer.City}{answer.District}{answer.Road}「{answer.Scope}」";
            if (!groups.ContainsKey(Key(answer)))
            {
                issues.Add($"{place}：rall1 沒有這條路");
                continue;
            }

            var prefix = answer.ZipCode?.Substring(0, 3);
            if ((prefix is not null) && !districtZipCodes[(answer.City, answer.District)].Contains(prefix))
            {
                issues.Add($"{place}：郵遞區號 {answer.ZipCode} 的前 3 碼不是{answer.City}{answer.District}的");
            }

            if (!ScopeText.TryParse(answer.Scope, out var scope))
            {
                issues.Add($"{place}：範圍不合 SCOOP 文法");
                continue;
            }

            if (!seen.Add((Key(answer), Normalize(answer.Scope))))
            {
                issues.Add($"{place}：同一條路已經有這個範圍");
            }

            var rule = Encode(scope);
            foreach (var door in answer.Doors.Where(d => !Covers(rule, d)))
            {
                issues.Add($"{place}：查過的門牌 {door.Label} 不在範圍內");
            }

            foreach (var (row, probe) in FindShadowedDoors(answer, rule, groups[Key(answer)], encoded))
            {
                issues.Add($"{place}：會蓋掉 rall1 較窄的「{row.Scope?.Trim()}」{row.ZipCode} 的 {probe.Label}");
            }
        }

        return issues;
    }

    /// <summary>官方答案的範圍用 rall1 SCOOP 的意思編碼，只有單一門牌「N號」不含它的附號：官方查的是那一個門牌，N之k號 rall1 常另外列。</summary>
    internal static EncodedRule Encode(ScopeText scope)
    {
        var rule = ScopeRuleEncoder.Encode(scope);
        if ((scope.Kind is ScopeKind.Point) && (scope.Start!.SubNumber == 0))
        {
            rule.SubEnd = 0;
        }

        return rule;
    }

    /// <summary>把每一列編成規則，依 rall1 分組的鍵歸到它的路；收件單位與投遞局沿用同一條路郵遞區號相同的 rall1 列（範圍也相同的優先），沒有就留空。</summary>
    /// <remarks>官方查不到 3+3 的列郵遞區號是空字串，查詢時比對到它就算查不到。呼叫前要先通過 <see cref="Validate"/>。</remarks>
    internal static Dictionary<string, List<(PostalRuleData Row, EncodedRule Rule)>> ToRules(
        IReadOnlyList<OfficialAnswer> answers,
        IReadOnlyDictionary<string, List<PostalRuleData>> groups)
    {
        var result = new Dictionary<string, List<(PostalRuleData Row, EncodedRule Rule)>>(StringComparer.Ordinal);
        foreach (var answer in answers)
        {
            if (!ScopeText.TryParse(answer.Scope, out var scope))
            {
                throw new InvalidDataException($"官方答案表第 {answer.Line} 行的範圍不合 SCOOP 文法：「{answer.Scope}」");
            }

            var sameZipCode = groups[Key(answer)].Where(r => r.ZipCode == answer.ZipCode).ToList();
            var source = sameZipCode.FirstOrDefault(r => Normalize(r.Scope) == Normalize(answer.Scope)) ?? sameZipCode.FirstOrDefault();
            var row = new PostalRuleData
            {
                ZipCode = answer.ZipCode ?? string.Empty,
                City = answer.City,
                Area = answer.District,
                Road = answer.Road,
                Scope = answer.Scope,
                Department = source?.Department,
                Office = source?.Office,
            };

            if (!result.TryGetValue(Key(answer), out var rules))
            {
                rules = new List<(PostalRuleData Row, EncodedRule Rule)>();
                result[Key(answer)] = rules;
            }

            rules.Add((row, Encode(scope)));
        }

        return result;
    }

    /// <summary>只靠 rall1 就查得到官方答案的列：每個查過的門牌都查到同樣的郵遞區號（官方查不到的也查不到），而且查到的不是同一個 SCOOP 幾個郵遞區號裡排在前面的那個。</summary>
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
                    return answer.ZipCode is null;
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

    /// <summary>規則是否明確收下這個門牌（完全符合或明寫），和查詢時採用官方答案的條件相同。</summary>
    internal static bool Covers(EncodedRule rule, RuleSelfCheck.Probe door)
    {
        var match = PostalRuleSet.Verify(
            ScopeRuleEncoder.GetFlags(rule),
            rule.NumberStart, rule.NumberEnd,
            rule.LaneStart ?? 0, rule.LaneEnd ?? 0, rule.AlleyStart ?? 0, rule.AlleyEnd ?? 0,
            rule.SubStart, rule.SubEnd, rule.FloorStart ?? 0, rule.FloorEnd ?? 0, rule.LaneSub, rule.AlleySub,
            door.Number, door.SubNumber, door.Lane, door.LaneSub, door.Alley, door.AlleySub, door.Floor);
        return (match == PostalRuleSet.ExactMatch) || (match == PostalRuleSet.NamedMatch);
    }

    // 比官方答案這一列窄、郵遞區號不同的 rall1 列，它明寫的端點（「全」的列查那一層的第一個門牌）落在這一列的範圍裡
    private static IEnumerable<(PostalRuleData Row, RuleSelfCheck.Probe Probe)> FindShadowedDoors(
        OfficialAnswer answer,
        EncodedRule rule,
        IReadOnlyList<PostalRuleData> group,
        IReadOnlyDictionary<PostalRuleData, EncodedRule> encoded)
    {
        foreach (var row in group)
        {
            var rowRule = encoded[row];
            var narrower = ScopeRuleEncoder.Compare(rowRule, rule) < 0;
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

            // 單一門牌的列起迄是同一點，只報一次
            var probes = points
                .Select(p => (Made: RuleSelfCheck.TryMakeProbe(rowRule, p, out var probe), Probe: probe))
                .Where(p => p.Made && Covers(rule, p.Probe))
                .Select(p => p.Probe)
                .Distinct();
            foreach (var probe in probes)
            {
                yield return (row, probe);
            }
        }
    }

    /// <summary>和 <see cref="Program"/> 分組用的鍵相同：「縣市|行政區|路名」。</summary>
    internal static string Key(OfficialAnswer answer)
    {
        return $"{answer.City}|{answer.District}|{answer.Road}";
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
            Alley: 0,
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
