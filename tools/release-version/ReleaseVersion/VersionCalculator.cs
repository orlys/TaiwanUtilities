namespace ReleaseVersion;

using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;

// 版號 = <VersionPrefix>.<yyyyMMdd * 100 + NN>，日期為台北日期
// NN = 當日（台北時間 00:00 起）$sha 的 first-parent 提交數 − 1，最少 0
// first-parent：合併 PR 只算一次（不含 PR 帶進來的提交），直接推送各算一次
// NN 超過 99 時拋例外：絕不截斷，否則同日第二次發佈會算出同一版號，--skip-duplicate 會靜默跳過
public static class VersionCalculator
{
    public const int MaxNn = 99;
    private static readonly TimeSpan TaipeiOffset = TimeSpan.FromHours(8);

    public static string Compute(string repoDir, string sha, string propsPath, DateTimeOffset now)
    {
        var prefix = ReadVersionPrefix(File.ReadAllText(propsPath));
        var midnight = TaipeiMidnight(now);
        var count = CountFirstParentSince(repoDir, sha, midnight);
        return Format(prefix, DateOnly.FromDateTime(midnight.DateTime), count);
    }

    public static string Format(string prefix, DateOnly day, int count)
    {
        var nn = Math.Max(count - 1, 0);
        if (nn > MaxNn)
            throw new InvalidOperationException(
                $"今天（台北 {day:yyyy-MM-dd}）已有 {count} 個 first-parent 提交，NN={nn} 超過上限 {MaxNn}；" +
                "拒絕發佈以免與先前版號重複。請等到台北時間明天再發佈。");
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

    public static int CountFirstParentSince(string repoDir, string sha, DateTimeOffset since)
    {
        var psi = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in new[] { "-C", repoDir, "rev-list", "--first-parent", "--count",
                     "--since=" + since.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture), sha })
            psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var err = p.StandardError.ReadToEndAsync();
        var output = p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();
        if (p.ExitCode != 0)
            throw new InvalidOperationException($"git rev-list 失敗：{err.Result}");
        return int.Parse(output, CultureInfo.InvariantCulture);
    }
}
