using System.Globalization;
using System.Xml.Linq;

namespace Site.Builder;

/// <summary>
/// 版本與日期的解析；不碰檔案系統與 git。
/// </summary>
internal static class VersionInfo
{
    /// <summary>
    /// 從 <c>Directory.Build.props</c> 的內容讀出 <c>&lt;VersionPrefix&gt;</c>。
    /// </summary>
    /// <exception cref="FormatException">找不到 <c>VersionPrefix</c>。</exception>
    public static string ReadPrefix(string directoryBuildPropsXml)
    {
        var element = XDocument.Parse(directoryBuildPropsXml).Descendants("VersionPrefix").FirstOrDefault();

        return string.IsNullOrWhiteSpace(element?.Value)
            ? throw new FormatException("Directory.Build.props 找不到 VersionPrefix。")
            : element.Value.Trim();
    }

    /// <summary>
    /// 取得主版號標籤，例如 <c>3.0</c> 得 <c>3.x</c>。
    /// </summary>
    public static string MajorLabel(string versionPrefix)
    {
        return versionPrefix.Split('.')[0] + ".x";
    }

    /// <summary>
    /// 解析 <c>git log --format=%cs</c> 的輸出；空白或格式不符回傳 null。
    /// </summary>
    public static DateOnly? ParseGitDate(string gitOutput)
    {
        return DateOnly.TryParseExact(gitOutput.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    /// <summary>
    /// 決定最後修改日期：有 git 紀錄用 git 日期，否則用今天並標記為備用。
    /// </summary>
    public static (DateOnly Date, bool IsFallback) ResolveLastModified(string gitOutput, DateOnly today)
    {
        var parsed = ParseGitDate(gitOutput);

        return parsed is { } date ? (date, false) : (today, true);
    }
}
