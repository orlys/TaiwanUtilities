namespace ReleaseVersion.Tests;

using ReleaseVersion;

using System.Diagnostics;

public sealed class VersionCalculatorTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("relver").FullName;
    private static readonly DateOnly Day = new(2026, 12, 31);
    // 台北 2026-12-31 00:00 = UTC 2026-12-30 16:00

    public VersionCalculatorTests()
    {
        Git("init", "-q", "-b", "main");
        File.WriteAllText(Path.Combine(_dir, "Directory.Build.props"), "<Project><PropertyGroup><VersionPrefix>3.0</VersionPrefix></PropertyGroup></Project>");
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch (IOException) { /* 唯讀的 .git 物件，暫存目錄留著無妨 */ } catch (UnauthorizedAccessException) { }
    }

    private string Git(params string[] args) => GitAt(null, args);

    private string GitAt(string? utc, params string[] args)
    {
        var psi = new ProcessStartInfo("git") { RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = _dir };
        foreach (var a in new[] { "-c", "user.name=t", "-c", "user.email=t@t", "-c", "commit.gpgsign=false" }.Concat(args)) psi.ArgumentList.Add(a);
        if (utc is not null)
        {
            psi.Environment["GIT_AUTHOR_DATE"] = utc + " +0000";
            psi.Environment["GIT_COMMITTER_DATE"] = utc + " +0000";
        }
        using var p = Process.Start(psi)!;
        var err = p.StandardError.ReadToEndAsync();
        var o = p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();
        Assert.True(p.ExitCode == 0, err.Result);
        return o;
    }

    private void Commit(string utc, string msg = "c") => GitAt(utc, "commit", "-q", "--allow-empty", "-m", msg);

    private string Compute() => VersionCalculator.Compute(_dir, "HEAD", Path.Combine(_dir, "Directory.Build.props"));

    [Fact]
    public void PlainDay_FirstCommitIsNn00_ThenIncrements()
    {
        Commit("2026-12-30T10:00:00");   // 前一個台北日，不計
        Commit("2026-12-30T17:00:00");   // 台北 12-31 01:00
        Assert.Equal("3.0.2026123100", Compute());
        Commit("2026-12-30T18:00:00");
        Assert.Equal("3.0.2026123101", Compute());
    }

    [Fact]
    public void DayComesFromTheCommit_NotTheClock()
    {
        Commit("2026-12-30T10:00:00");   // 台北 12-30 18:00
        Assert.Equal("3.0.2026123000", Compute());
    }

    [Fact]
    public void FirstParent_MergeCountsOnce_NotItsBranchCommits()
    {
        Commit("2026-12-30T10:00:00");
        Git("checkout", "-q", "-b", "pr");
        for (var i = 0; i < 5; i++) Commit($"2026-12-30T17:0{i}:00", "pr");
        Git("checkout", "-q", "main");
        GitAt("2026-12-30T18:00:00", "merge", "--no-ff", "-q", "-m", "merge pr", "pr");
        // 今天 first-parent 只有 merge 一個 → NN=00；舊規則會數到 6 個
        Assert.Equal("3.0.2026123100", Compute());
        Commit("2026-12-30T19:00:00", "direct");
        Assert.Equal("3.0.2026123101", Compute());
    }

    [Fact]
    public void TaipeiMidnightBoundary_1559IsOldDay_1600IsNewDay()
    {
        Commit("2026-12-30T15:58:00");
        Commit("2026-12-30T15:59:59");
        Assert.Equal("3.0.2026123001", Compute());   // 台北 12-30 的第 2 個
        Commit("2026-12-30T16:00:00");
        Assert.Equal("3.0.2026123100", Compute());   // 剛好午夜算新一天的第一個
        Commit("2026-12-30T16:00:01");
        Assert.Equal("3.0.2026123101", Compute());
    }

    [Fact]
    public void CrossMidnightPublish_NoDuplicate()
    {
        Commit("2026-12-30T15:59:00");   // 午夜前提交，即使午夜後才發佈仍屬舊日
        var before = Compute();
        Commit("2026-12-30T16:01:00");
        var after = Compute();
        Assert.Equal("3.0.2026123000", before);
        Assert.Equal("3.0.2026123100", after);
        Assert.NotEqual(before, after);
    }

    [Fact]
    public void OutOfOrderCommitterDates_AreAllCounted()
    {
        Commit("2026-12-30T17:00:00");
        Commit("2026-12-30T10:00:00");   // 時鐘偏移：比前一個早，且在午夜前
        Commit("2026-12-30T18:00:00");
        Assert.Equal("3.0.2026123101", Compute());   // 17:00 與 18:00 兩個 → NN=01（舊的 --since 會停在 10:00 而少算）
    }

    [Fact]
    public void TaipeiMidnight_UsesTaipeiDate_NotUtc()
    {
        var utc = new DateTimeOffset(2026, 12, 30, 16, 30, 0, TimeSpan.Zero);   // 台北已是 12-31
        Assert.Equal(new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.FromHours(8)), VersionCalculator.TaipeiMidnight(utc));
    }

    [Fact]
    public void Nn99Allowed_Nn100Fails()
    {
        for (var i = 0; i < 100; i++) Commit("2026-12-30T17:00:00");
        Assert.Equal("3.0.2026123199", Compute());
        Commit("2026-12-30T17:00:00");
        var ex = Assert.Throws<InvalidOperationException>(Compute);
        Assert.Contains("100", ex.Message);
    }

    [Theory]
    [InlineData(1, "3.0.2026123100")]
    [InlineData(0, "3.0.2026123100")]
    [InlineData(8, "3.0.2026123107")]
    [InlineData(100, "3.0.2026123199")]
    public void Format_TwoDigitNn_IntegerPatch(int count, string expected)
    {
        var v = VersionCalculator.Format("3.0", Day, count);
        Assert.Equal(expected, v);
        Assert.True(int.TryParse(v.Split('.')[2], out _));
    }

    [Fact]
    public void Format_Over99_Throws() =>
        Assert.Throws<InvalidOperationException>(() => VersionCalculator.Format("3.0", Day, 101));

    [Fact]
    public void ReadVersionPrefix_MissingThrows() =>
        Assert.Throws<InvalidOperationException>(() => VersionCalculator.ReadVersionPrefix("<Project/>"));
}
