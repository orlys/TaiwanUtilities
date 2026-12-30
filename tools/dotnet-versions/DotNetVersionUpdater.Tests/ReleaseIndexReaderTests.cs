namespace DotNetVersionUpdater.Tests;

using System.Text.Json.Nodes;

// Fixtures/releases-index.json 照微軟 releases-index.json 的格式手寫，每種選取情況各放一筆，順序刻意打亂：
// 8.0 LTS maintenance、10.0 LTS active 要留下；14.0 LTS preview、12.0 LTS go-live、11.0 與 9.0 STS、6.0 與 3.1 LTS eol 都不算
[Trait("Category", "Unit")]
public sealed class ReleaseIndexReaderTests
{
    [Fact]
    public void ReadSupportedLtsChannels_Fixture_KeepsActiveAndMaintenanceLtsNewestFirst()
    {
        // Act
        var channels = ReleaseIndexReader.ReadSupportedLtsChannels(Fixture.Load());

        // Assert
        Assert.Equal([new Version(10, 0), new Version(8, 0)], channels);
    }

    [Fact]
    public void ReadSupportedLtsChannels_LtsReachesEndOfSupport_DropsIt()
    {
        // Arrange
        var index = Fixture.WithPhase(Fixture.Load(), channel: "8.0", supportPhase: "eol");

        // Act
        var channels = ReleaseIndexReader.ReadSupportedLtsChannels(index);

        // Assert
        Assert.Equal([new Version(10, 0)], channels);
    }

    [Fact]
    public void ReadSupportedLtsChannels_LtsBecomesActive_AddsIt()
    {
        // Arrange
        var index = Fixture.WithPhase(Fixture.Load(), channel: "12.0", supportPhase: "active");

        // Act
        var channels = ReleaseIndexReader.ReadSupportedLtsChannels(index);

        // Assert
        Assert.Equal([new Version(12, 0), new Version(10, 0), new Version(8, 0)], channels);
    }

    [Fact]
    public void ReadSupportedLtsChannels_ChannelListedTwice_KeepsItOnce()
    {
        // Arrange
        var index = JsonNode.Parse("""
            {
                "releases-index": [
                    {"channel-version": "10.0", "release-type": "lts", "support-phase": "active"},
                    {"channel-version": "8.0", "release-type": "lts", "support-phase": "maintenance"},
                    {"channel-version": "10.0", "release-type": "lts", "support-phase": "maintenance"}
                ]
            }
            """);

        // Act
        var channels = ReleaseIndexReader.ReadSupportedLtsChannels(index);

        // Assert
        Assert.Equal([new Version(10, 0), new Version(8, 0)], channels);
    }

    [Fact]
    public void ReadSupportedLtsChannels_OnlyStsPreviewAndGoLiveRemain_RefusesEmptyList()
    {
        // Arrange
        var index = Fixture.WithPhase(
            index: Fixture.WithPhase(Fixture.Load(), channel: "10.0", supportPhase: "eol"),
            channel: "8.0",
            supportPhase: "eol");

        // Act
        var exception = Assert.Throws<InvalidDataException>(delegate
        {
            ReleaseIndexReader.ReadSupportedLtsChannels(index);
        });

        // Assert
        Assert.Contains("empty list", exception.Message, StringComparison.Ordinal);
    }

    // 有問題的那一筆前面都放一筆正常的 LTS，確保拋例外是因為那一筆，而不是因為清單變成空的
    [Theory]
    [InlineData("""[]""")]
    [InlineData("""{"releases": []}""")]
    [InlineData("""{"releases-index": []}""")]
    [InlineData("""{"releases-index": "10.0"}""")]
    [InlineData("""{"releases-index": [{"channel-version": "10.0", "release-type": "lts", "support-phase": "active"}, "10.0"]}""")]
    [InlineData("""{"releases-index": [{"channel-version": "10.0", "release-type": "lts", "support-phase": "active"}, {"channel-version": "10.0", "release-type": "lts"}]}""")]
    [InlineData("""{"releases-index": [{"channel-version": "10.0", "release-type": "lts", "support-phase": "active"}, {"channel-version": "10.0", "support-phase": "active"}]}""")]
    [InlineData("""{"releases-index": [{"channel-version": "10.0", "release-type": "lts", "support-phase": "active"}, {"release-type": "lts", "support-phase": "active"}]}""")]
    [InlineData("""{"releases-index": [{"channel-version": "10.0", "release-type": "lts", "support-phase": "active"}, {"channel-version": "10.0", "release-type": "lts", "support-phase": "retired"}]}""")]
    [InlineData("""{"releases-index": [{"channel-version": "10.0", "release-type": "lts", "support-phase": "active"}, {"channel-version": "10.0", "release-type": "current", "support-phase": "active"}]}""")]
    [InlineData("""{"releases-index": [{"channel-version": "10.0", "release-type": "lts", "support-phase": "active"}, {"channel-version": "10", "release-type": "lts", "support-phase": "active"}]}""")]
    [InlineData("""{"releases-index": [{"channel-version": "10.0", "release-type": "lts", "support-phase": "active"}, {"channel-version": 10.0, "release-type": "lts", "support-phase": "active"}]}""")]
    [InlineData("""{"releases-index": [{"channel-version": "10.0", "release-type": "lts", "support-phase": "active"}, {"channel-version": "3.1", "release-type": "lts", "support-phase": "active"}]}""")]
    public void ReadSupportedLtsChannels_UnexpectedShape_Throws(string json)
    {
        // Arrange
        var index = JsonNode.Parse(json);

        // Act & Assert
        Assert.Throws<InvalidDataException>(delegate
        {
            ReleaseIndexReader.ReadSupportedLtsChannels(index);
        });
    }
}
