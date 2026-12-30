namespace DotNetVersionUpdater.Tests;

using System.Text.Json.Nodes;

// 載入 Fixtures/releases-index.json，並改寫其中一筆的 support-phase 來模擬支援週期的變化
internal static class Fixture
{
    public static JsonNode Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "releases-index.json");
        return JsonNode.Parse(File.ReadAllText(path)) ?? throw new InvalidOperationException($"{path} is empty");
    }

    public static JsonNode WithPhase(JsonNode index, string channel, string supportPhase)
    {
        if (index["releases-index"] is not JsonArray releases)
        {
            throw new InvalidOperationException("Fixture has no releases-index array");
        }

        var entry = releases
            .OfType<JsonObject>()
            .SingleOrDefault(release => string.Equals(
                release["channel-version"]?.GetValue<string>(),
                channel,
                StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"Fixture has no channel {channel}");
        entry["support-phase"] = supportPhase;
        return index;
    }
}
