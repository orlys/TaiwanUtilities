namespace TaiwanUtilities.Builder;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

/// <summary>村里表的一筆資料（城市與行政區已將「台」正規化為「臺」）。</summary>
internal sealed record VillageEntry(string City, string District, string Name, string EnglishName);

/// <summary>別名表的一筆資料（城市與行政區已將「台」正規化為「臺」）。</summary>
internal sealed record AliasEntry(string City, string District, string Alias, string Canonical);

/// <summary>補充表攤平後的 blob 與 offsets，依 DistrictNames 順序排列。</summary>
internal sealed class SupplementOutput
{
    internal string VillageBlob = string.Empty;
    internal List<int> VillageOffsets = new() { 0 };
    internal List<int> DistrictVillageOffsets = new() { 0 };
    internal string EnglishVillageBlob = string.Empty;
    internal List<int> EnglishVillageOffsets = new() { 0 };
    internal string VillageAliasBlob = string.Empty;
    internal List<int> VillageAliasOffsets = new() { 0 };
    internal List<int> VillageAliasTargets = new();
    internal List<int> DistrictVillageAliasOffsets = new() { 0 };
    internal string RoadAliasBlob = string.Empty;
    internal List<int> RoadAliasOffsets = new() { 0 };
    internal List<int> RoadAliasTargets = new();
    internal List<int> DistrictRoadAliasOffsets = new() { 0 };
}

/// <summary>
/// 讀取 Zip33 安裝檔的三張補充表：村里、村里別名、路名別名。
/// 只會以固定檔名開檔，不掃描目錄（安裝檔內另有含個資的資料表）。
/// </summary>
internal static class SupplementTables
{
    internal const string VillageFile = "village1.DBF";
    internal const string VillageAliasFile = "village.DBF";
    internal const string RoadAliasFile = "uroad.dbf";

    /// <summary>在 rall1 同目錄以不分大小寫比對指定檔名。</summary>
    internal static string ResolveSibling(string rall1Path, string fileName)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(rall1Path)) ?? ".";
        foreach (var candidate in Directory.EnumerateFiles(directory))
        {
            if (string.Equals(Path.GetFileName(candidate), fileName, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException($"找不到補充表 {fileName}（應與 rall1.dbf 同目錄）", Path.Combine(directory, fileName));
    }

    /// <summary>將「台」正規化為「臺」，供縣市與行政區比對。</summary>
    internal static string NormalizeTai(string value)
    {
        return value.Replace('台', '臺');
    }

    internal static List<VillageEntry> ReadVillages(string path, ISet<(string City, string District)> districts, out int skipped)
    {
        var result = new List<VillageEntry>();
        var seen = new HashSet<(string, string, string)>();
        var skippedCount = 0;
        ReadRows(path, new[] { "CITY", "AREA", "VILLAGE", "EVILLAGE" }, row =>
        {
            var city = NormalizeTai(row[0]);
            var district = NormalizeTai(row[1]);
            var name = row[2];
            if (name.Length == 0 || !districts.Contains((city, district)))
            {
                skippedCount++;
                return;
            }

            if (seen.Add((city, district, name)))
            {
                result.Add(new VillageEntry(city, district, name, Program.ToHalfWidth(row[3])!));
            }
        });

        skipped = skippedCount;
        return result;
    }

    internal static List<AliasEntry> ReadVillageAliases(string path, IReadOnlyDictionary<(string City, string District), HashSet<string>> villages)
    {
        var raw = ReadAliasRows(path, "VILLAGE", "VILLAGE1");
        return FilterAliases(raw, entry =>
        {
            // D3：別名必須以村／里／裡結尾（鄉／鎮結尾的寫法容易和行政區混淆）
            if (!EndsWithVillageSuffix(entry.Alias))
            {
                return false;
            }

            // 只差最後一個村／里／裡字的寫法交給程式規則處理
            if (entry.Alias[^1] != entry.Canonical[^1] &&
                EndsWithVillageSuffix(entry.Canonical) &&
                NormalizeTai(entry.Alias[..^1]) == NormalizeTai(entry.Canonical[..^1]))
            {
                return false;
            }

            if (!villages.TryGetValue((entry.City, entry.District), out var names))
            {
                return false;
            }

            return names.Contains(entry.Canonical) && !names.Contains(entry.Alias);
        });
    }

    internal static List<AliasEntry> ReadRoadAliases(string path, IReadOnlyDictionary<(string City, string District), HashSet<string>> roads)
    {
        var raw = ReadAliasRows(path, "ROAD", "ROAD1");
        return FilterAliases(raw, entry =>
        {
            if (!roads.TryGetValue((entry.City, entry.District), out var names))
            {
                return false;
            }

            return names.Contains(entry.Canonical) && !names.Contains(entry.Alias);
        });
    }

    private static bool EndsWithVillageSuffix(string value)
    {
        return value.Length > 1 && (value[^1] == '村' || value[^1] == '里' || value[^1] == '裡');
    }

    private static bool HasUnusableCharacter(string value)
    {
        foreach (var c in value)
        {
            if (c == '？' || c == '?' || c == '\uFFFD' || c == '\u3000' || (c >= '\uE000' && c <= '\uF8FF'))
            {
                return true;
            }
        }

        return false;
    }

    private static List<AliasEntry> ReadAliasRows(string path, string aliasField, string canonicalField)
    {
        var rows = new List<AliasEntry>();
        ReadRows(path, new[] { "CITY", "AREA", aliasField, canonicalField }, row =>
        {
            rows.Add(new AliasEntry(NormalizeTai(row[0]), NormalizeTai(row[1]), row[2], row[3]));
        });

        return rows;
    }

    // 共同規則：兩者不同、別名無不可用字元；accept 通過後，別名仍只能對到一個正名
    private static List<AliasEntry> FilterAliases(List<AliasEntry> raw, Func<AliasEntry, bool> accept)
    {
        var candidates = raw
            .Where(e => e.Alias.Length > 0 && e.Canonical.Length > 0 && e.Alias != e.Canonical && !HasUnusableCharacter(e.Alias))
            .Distinct()
            .Where(accept)
            .ToList();
        var ambiguous = candidates
            .GroupBy(e => (e.City, e.District, e.Alias))
            .Where(g => g.Select(e => e.Canonical).Distinct().Count() > 1)
            .Select(g => g.Key)
            .ToHashSet();
        return candidates
            .Where(e => !ambiguous.Contains((e.City, e.District, e.Alias)))
            .ToList();
    }

    private static void ReadRows(string path, string[] fields, Action<string[]> onRow)
    {
        using var stream = File.OpenRead(path);
        using var reader = new DbfDataReader.DbfDataReader(stream, new DbfDataReader.DbfDataReaderOptions
        {
            Encoding = Encoding.GetEncoding("big5")
        });

        var ordinals = fields.Select(f => reader.GetOrdinal(f)).ToArray();
        var row = new string[fields.Length];
        while (reader.Read())
        {
            for (var i = 0; i < ordinals.Length; i++)
            {
                row[i] = reader.GetString(ordinals[i])?.Trim() ?? string.Empty;
            }

            onRow(row);
        }
    }
}
