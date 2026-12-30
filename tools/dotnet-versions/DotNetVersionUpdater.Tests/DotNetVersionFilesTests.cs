namespace DotNetVersionUpdater.Tests;

// 每個測試在自己的暫存目錄放一份 Directory.Build.props（CRLF）與 global.json（LF、結尾沒有換行），檢查改寫後的完整內容
[Trait("Category", "Unit")]
public sealed class DotNetVersionFilesTests : IDisposable
{
    private const string DIRECTORY_BUILD_PROPS =
        "<Project>\r\n" +
        "  <PropertyGroup>\r\n" +
        "    <SupportedNetTargetFrameworks>net10.0;net8.0</SupportedNetTargetFrameworks>\r\n" +
        "    <LatestNetTargetFramework>net10.0</LatestNetTargetFramework>\r\n" +
        "  </PropertyGroup>\r\n" +
        "</Project>\r\n";

    private const string GLOBAL_JSON =
        "{\n" +
        "  \"sdk\": {\n" +
        "    \"version\": \"10.0.100\",\n" +
        "    \"rollForward\": \"latestFeature\"\n" +
        "  }\n" +
        "}";

    private readonly DirectoryInfo _root;
    private readonly string _directoryBuildPropsPath;
    private readonly string _globalJsonPath;

    public DotNetVersionFilesTests()
    {
        _root = Directory.CreateTempSubdirectory("dotnet-version-updater-");
        _directoryBuildPropsPath = Path.Combine(_root.FullName, "Directory.Build.props");
        _globalJsonPath = Path.Combine(_root.FullName, "global.json");
        File.WriteAllText(_directoryBuildPropsPath, DIRECTORY_BUILD_PROPS);
        File.WriteAllText(_globalJsonPath, GLOBAL_JSON);
    }

    public void Dispose()
    {
        _root.Delete(recursive: true);
    }

    [Fact]
    public void Update_NothingChanged_LeavesFilesAlone()
    {
        // Arrange
        var channels = ReleaseIndexReader.ReadSupportedLtsChannels(Fixture.Load());

        // Act
        var changed = DotNetVersionFiles.Update(_root.FullName, channels);

        // Assert
        Assert.Empty(changed);
        Assert.Equal(DIRECTORY_BUILD_PROPS, File.ReadAllText(_directoryBuildPropsPath));
        Assert.Equal(GLOBAL_JSON, File.ReadAllText(_globalJsonPath));
    }

    [Fact]
    public void Update_NewLts_RewritesPropertiesAndSdkThenSecondRunChangesNothing()
    {
        // Arrange
        var channels = ReleaseIndexReader.ReadSupportedLtsChannels(
            Fixture.WithPhase(Fixture.Load(), channel: "12.0", supportPhase: "active"));

        // Act
        var changed = DotNetVersionFiles.Update(_root.FullName, channels);
        var changedAgain = DotNetVersionFiles.Update(_root.FullName, channels);

        // Assert
        Assert.Equal([_directoryBuildPropsPath, _globalJsonPath], changed);
        Assert.Equal(
            DIRECTORY_BUILD_PROPS
                .Replace(">net10.0;net8.0<", ">net12.0;net10.0;net8.0<", StringComparison.Ordinal)
                .Replace(">net10.0</Latest", ">net12.0</Latest", StringComparison.Ordinal),
            File.ReadAllText(_directoryBuildPropsPath));
        Assert.Equal(
            GLOBAL_JSON.Replace("10.0.100", "12.0.100", StringComparison.Ordinal),
            File.ReadAllText(_globalJsonPath));
        Assert.Empty(changedAgain);
    }

    [Fact]
    public void Update_EndOfSupport_DropsFrameworkWithoutTouchingGlobalJson()
    {
        // Arrange
        var channels = ReleaseIndexReader.ReadSupportedLtsChannels(
            Fixture.WithPhase(Fixture.Load(), channel: "8.0", supportPhase: "eol"));

        // Act
        var changed = DotNetVersionFiles.Update(_root.FullName, channels);
        var changedAgain = DotNetVersionFiles.Update(_root.FullName, channels);

        // Assert
        Assert.Equal([_directoryBuildPropsPath], changed);
        Assert.Equal(
            DIRECTORY_BUILD_PROPS.Replace(">net10.0;net8.0<", ">net10.0<", StringComparison.Ordinal),
            File.ReadAllText(_directoryBuildPropsPath));
        Assert.Equal(GLOBAL_JSON, File.ReadAllText(_globalJsonPath));
        Assert.Empty(changedAgain);
    }

    [Fact]
    public void Update_PropertyMissing_Throws()
    {
        // Arrange
        File.WriteAllText(
            path: _directoryBuildPropsPath,
            contents: DIRECTORY_BUILD_PROPS.Replace(
                oldValue: "LatestNetTargetFramework",
                newValue: "Other",
                comparisonType: StringComparison.Ordinal));

        // Act
        var exception = Assert.Throws<InvalidDataException>(delegate
        {
            DotNetVersionFiles.Update(_root.FullName, [new Version(12, 0), new Version(10, 0)]);
        });

        // Assert
        Assert.Contains("exactly one match", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Update_GlobalJsonHasNoVersion_WritesNothing()
    {
        // Arrange
        File.WriteAllText(
            path: _globalJsonPath,
            contents: GLOBAL_JSON.Replace(
                oldValue: "\"version\"",
                newValue: "\"allowPrerelease\"",
                comparisonType: StringComparison.Ordinal));

        // Act
        var exception = Assert.Throws<InvalidDataException>(delegate
        {
            DotNetVersionFiles.Update(_root.FullName, [new Version(12, 0), new Version(10, 0)]);
        });

        // Assert
        Assert.Contains("exactly one match", exception.Message, StringComparison.Ordinal);
        Assert.Equal(DIRECTORY_BUILD_PROPS, File.ReadAllText(_directoryBuildPropsPath));
    }
}
