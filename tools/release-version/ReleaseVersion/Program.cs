using ReleaseVersion;

// 用法：ReleaseVersion <repoDir> <sha> <Directory.Build.props 路徑>
// 版號印到 stdout；有 GITHUB_OUTPUT 時另寫入 version=<版號>。NN 超過 99 以非零結束代碼失敗。
if (args.Length != 3)
{
    Console.Error.WriteLine("用法：ReleaseVersion <repoDir> <sha> <Directory.Build.props 路徑>");
    return 2;
}
try
{
    var version = VersionCalculator.Compute(args[0], args[1], args[2]);
    Console.WriteLine(version);
    var output = Environment.GetEnvironmentVariable("GITHUB_OUTPUT");
    if (!string.IsNullOrEmpty(output))
        File.AppendAllText(output, $"version={version}\n");
}
catch (Exception e)
{
    Console.Error.WriteLine($"::error::{e.Message}");
    return 1;
}
return 0;
