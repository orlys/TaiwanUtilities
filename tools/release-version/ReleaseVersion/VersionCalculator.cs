namespace ReleaseVersion;

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

// 版號 = <VersionPrefix>.<yyyyMMdd * 100 + NN>，日期為台北日期
// NN = $sha 提交當日（台北時間 00:00 起）的 first-parent 提交數 − 1，最少 0
// first-parent：合併 PR 只算一次（不含 PR 帶進來的提交），直接推送各算一次
// NN 超過 99 時拋例外：絕不截斷，否則同日第二次發佈會算出同一版號，--skip-duplicate 會靜默跳過
public static class VersionCalculator
{
    public const int MaxNn = 99;
    private static readonly TimeSpan TaipeiOffset = TimeSpan.FromHours(8);

    // 日期取自 $sha 的提交時間（台北），不看時鐘：午夜前提交、午夜後才發佈的版本仍屬舊日，不會與新日 00 撞號
    public static string Compute(string repoDir, string sha, string propsPath)
    {
        var prefix = ReadVersionPrefix(File.ReadAllText(propsPath));
        var chain = FirstParentCommitTimes(repoDir, sha);
        var midnight = TaipeiMidnight(chain[0]);
        var count = chain.Count(t => t >= midnight);
        return Format(prefix, DateOnly.FromDateTime(midnight.DateTime), count);
    }

    public static string Format(string prefix, DateOnly day, int count)
    {
        var nn = Math.Max(count - 1, 0);
        if (nn > MaxNn)
            throw new InvalidOperationException(
                $"此提交的台北日期 {day:yyyy-MM-dd} 已有 {count} 個 first-parent 提交，NN={nn} 超過上限 {MaxNn}；" +
                "拒絕發佈以免與先前版號重複。下一個提交日期落在台北隔天的提交會正常發佈。");
        var patch = (long)(day.Year * 10000 + day.Month * 100 + day.Day) * 100 + nn;
        return $"{prefix}.{patch.ToString(CultureInfo.InvariantCulture)}";
    }

    public static string ReadVersionPrefix(string propsXml)
    {
        var m = Regex.Match(propsXml, @"<VersionPrefix>\s*([^<\s]+)\s*</VersionPrefix>");
        return m.Success ? m.Groups[1].Value : throw new InvalidOperationException("Directory.Build.props 找不到 <VersionPrefix>");
    }

    public static DateTimeOffset TaipeiMidnight(DateTimeOffset now)
    {
        var t = now.ToOffset(TaipeiOffset);
        return new DateTimeOffset(t.Year, t.Month, t.Day, 0, 0, 0, TaipeiOffset);
    }

    // 整條 first-parent 鏈（第一個是 $sha 本身）的 committer 時間；不用 --since，
    // 因為它遇到第一個早於門檻的提交就停止走訪，時鐘偏移時會少算
    public static List<DateTimeOffset> FirstParentCommitTimes(string repoDir, string sha)
    {
        var psi = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in new[] { "-C", repoDir, "log", "--first-parent", "--format=%ct", sha })
            psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var err = p.StandardError.ReadToEndAsync();
        var output = p.StandardOutput.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0)
            throw new InvalidOperationException($"git log 失敗：{err.Result}");
        return output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => DateTimeOffset.FromUnixTimeSeconds(long.Parse(l.Trim(), CultureInfo.InvariantCulture)))
            .ToList();
    }
}
