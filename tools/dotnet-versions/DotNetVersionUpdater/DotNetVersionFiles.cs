namespace DotNetVersionUpdater;

using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// 把仍受支援的 .NET LTS 版本寫進 <c>Directory.Build.props</c> 與 <c>global.json</c>
/// </summary>
public static partial class DotNetVersionFiles
{
    /// <summary>
    /// 改寫 <c>SupportedNetTargetFrameworks</c>、<c>LatestNetTargetFramework</c> 兩個屬性與 <c>global.json</c> 的 SDK 版本
    /// </summary>
    /// <remarks>
    /// SDK 只寫功能區段的起點 <c>X.Y.100</c>；<c>rollForward</c> 為 <c>latestFeature</c>，setup-dotnet 與本機都會取該版最新的 SDK。
    /// 兩個檔案都比對成功才寫入，內容沒變的檔案不動，行尾與 BOM 照原檔
    /// </remarks>
    /// <param name="repositoryRoot">repo 根目錄</param>
    /// <param name="channels">仍受支援的 LTS 通道版本，新到舊，至少一個</param>
    /// <returns>內容有變動的檔案完整路徑</returns>
    /// <exception cref="ArgumentNullException"><paramref name="repositoryRoot"/> 或 <paramref name="channels"/> 為 <see langword="null"/> 時拋出</exception>
    /// <exception cref="ArgumentException"><paramref name="repositoryRoot"/> 為空字串，或 <paramref name="channels"/> 沒有任何版本時拋出</exception>
    /// <exception cref="InvalidDataException">任一檔案裡要改寫的位置不是剛好一處時拋出</exception>
    /// <exception cref="IOException">找不到檔案或讀寫失敗時拋出</exception>
    /// <exception cref="UnauthorizedAccessException">沒有權限讀寫檔案時拋出</exception>
    public static IReadOnlyList<string> Update(string repositoryRoot, IReadOnlyList<Version> channels)
    {
        ArgumentException.ThrowIfNullOrEmpty(repositoryRoot);
        ArgumentNullException.ThrowIfNull(channels);
        if (channels.FirstOrDefault() is not { } latest)
        {
            throw new ArgumentException("At least one supported LTS channel is required", nameof(channels));
        }

        var frameworks = string.Join(";", channels.Select(ToTargetFramework));
        (string Path, (Regex Pattern, string Value)[] Replacements)[] edits = [
            (
                Path.Combine(repositoryRoot, "Directory.Build.props"),
                [
                    (SupportedFrameworksPattern(), frameworks),
                    (LatestFrameworkPattern(), ToTargetFramework(latest))
                ]
            ),
            (
                Path.Combine(repositoryRoot, "global.json"),
                [
                    (SdkVersionPattern(), string.Create(CultureInfo.InvariantCulture, $"{latest.Major}.{latest.Minor}.100"))
                ]
            )
        ];

        // 先全部算好再寫，任何一個檔案比對失敗就一個都不寫
        List<(string Path, string Text, Encoding Encoding)> pending = [];
        foreach (var (path, replacements) in edits)
        {
            using var reader = new StreamReader(
                path: path,
                encoding: new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
                detectEncodingFromByteOrderMarks: true);
            var text = reader.ReadToEnd();
            var newText = text;
            foreach (var (pattern, value) in replacements)
            {
                newText = ReplaceOnce(
                    text: newText,
                    pattern: pattern,
                    value: value,
                    path: path);
            }

            if (!string.Equals(newText, text, StringComparison.Ordinal))
            {
                pending.Add((path, newText, reader.CurrentEncoding));
            }
        }

        // 寫回有變動的檔案
        foreach (var (path, text, encoding) in pending)
        {
            File.WriteAllText(path, text, encoding);
        }

        return pending.Select(file => file.Path).ToArray();
    }

    private static string ToTargetFramework(Version channel)
    {
        return string.Create(CultureInfo.InvariantCulture, $"net{channel.Major}.{channel.Minor}");
    }

    private static string ReplaceOnce(string text, Regex pattern, string value, string path)
    {
        var count = pattern.Count(text);
        if (count is not 1)
        {
            throw new InvalidDataException(FormattableString.Invariant(
                $"{path}: expected exactly one match of '{pattern}', found {count}"));
        }

        return pattern.Replace(text, value);
    }

    [GeneratedRegex("(?<=<SupportedNetTargetFrameworks>)[^<]*(?=</SupportedNetTargetFrameworks>)")]
    private static partial Regex SupportedFrameworksPattern();

    [GeneratedRegex("(?<=<LatestNetTargetFramework>)[^<]*(?=</LatestNetTargetFramework>)")]
    private static partial Regex LatestFrameworkPattern();

    [GeneratedRegex("""(?<="version"\s*:\s*")[^"]*(?=")""")]
    private static partial Regex SdkVersionPattern();
}
