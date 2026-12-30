namespace DotNetVersionUpdater;

using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

/// <summary>
/// 從微軟的 <c>releases-index.json</c> 讀出仍受支援的 .NET LTS 版本
/// </summary>
/// <remarks>
/// 仍受支援的定義：<c>release-type</c> 為 <c>lts</c>，且 <c>support-phase</c> 為 <c>active</c> 或 <c>maintenance</c>
/// </remarks>
public static partial class ReleaseIndexReader
{
    /// <summary>
    /// 讀出仍受支援的 LTS 通道版本，新到舊、不重複
    /// </summary>
    /// <param name="index"><c>releases-index.json</c> 的內容</param>
    /// <returns>至少一個版本，只有主、次版號，例如 <c>10.0</c></returns>
    /// <exception cref="InvalidDataException">格式不符預期、出現沒見過的欄位值，或沒有任何仍受支援的 LTS 時拋出</exception>
    public static IReadOnlyList<Version> ReadSupportedLtsChannels(JsonNode? index)
    {
        if (index is not JsonObject document ||
            document["releases-index"] is not JsonArray { Count: > 0 } releases)
        {
            throw new InvalidDataException("releases-index.json: 'releases-index' is missing or empty");
        }

        List<Version> channels = [];
        foreach (var release in releases)
        {
            // 每一筆都要認得；微軟新增了沒見過的欄位值時寧可失敗，也不要猜
            if (release is not JsonObject entry)
            {
                throw new InvalidDataException($"releases-index.json: unexpected entry {release?.ToJsonString()}");
            }

            var channel = ReadString(entry, "channel-version");
            var releaseType = ReadString(entry, "release-type");
            var supportPhase = ReadString(entry, "support-phase");
            if (ChannelPattern().Match(channel ?? string.Empty) is not { Success: true } match ||
                !int.TryParse(match.Groups["major"].Value, CultureInfo.InvariantCulture, out var major) ||
                !int.TryParse(match.Groups["minor"].Value, CultureInfo.InvariantCulture, out var minor) ||
                releaseType is not ("lts" or "sts") ||
                supportPhase is not ("preview" or "go-live" or "active" or "maintenance" or "eol"))
            {
                throw new InvalidDataException($"releases-index.json: unexpected entry {entry.ToJsonString()}");
            }

            if (releaseType is "lts" && supportPhase is ("active" or "maintenance"))
            {
                channels.Add(new Version(major, minor));
            }
        }

        if (channels.Count is 0)
        {
            throw new InvalidDataException("releases-index.json: no supported LTS release; refusing to write an empty list");
        }

        if (channels.Min() is { Major: < 5 } oldest)
        {
            // netX.Y 的 TFM 寫法從 .NET 5 開始，更舊的是 netcoreappX.Y
            throw new InvalidDataException($"releases-index.json: supported LTS older than .NET 5 is unexpected: {oldest}");
        }

        return channels.Distinct().OrderDescending().ToArray();
    }

    private static string? ReadString(JsonObject entry, string name)
    {
        if (entry[name] is JsonValue value && value.TryGetValue<string>(out var text))
        {
            return text;
        }

        return null;
    }

    [GeneratedRegex(@"\A(?<major>[0-9]+)\.(?<minor>[0-9]+)\z")]
    private static partial Regex ChannelPattern();
}
