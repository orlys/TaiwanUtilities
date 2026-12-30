namespace Site.Builder.UnitTests;

public sealed class VersionInfoTests
{
    [Fact]
    public void ReadPrefix_WithDirectoryBuildProps_ReturnsPrefix()
    {
        // Arrange
        const string Xml = "<Project><!-- c --><PropertyGroup><VersionPrefix>3.0</VersionPrefix></PropertyGroup></Project>";

        // Act
        var actual = VersionInfo.ReadPrefix(Xml);

        // Assert
        Assert.Equal("3.0", actual);
    }

    [Fact]
    public void ReadPrefix_WithoutVersionPrefix_ThrowsFormatException()
    {
        // Act & Assert
        Assert.Throws<FormatException>(() => VersionInfo.ReadPrefix("<Project />"));
    }

    [Fact]
    public void MajorLabel_WithPrefix_ReturnsMajorWithX()
    {
        // Act
        var actual = VersionInfo.MajorLabel("3.0");

        // Assert
        Assert.Equal("3.x", actual);
    }

    [Fact]
    public void ParseGitDate_WithDate_ReturnsDate()
    {
        // Act
        var actual = VersionInfo.ParseGitDate("2026-12-30\n");

        // Assert
        Assert.Equal(new DateOnly(2026, 12, 30), actual);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n")]
    [InlineData("fatal: not a git repository")]
    public void ParseGitDate_WithoutDate_ReturnsNull(string output)
    {
        // Act
        var actual = VersionInfo.ParseGitDate(output);

        // Assert
        Assert.Null(actual);
    }

    [Fact]
    public void ResolveLastModified_WithGitOutput_UsesGitDate()
    {
        // Act
        var (date, isFallback) = VersionInfo.ResolveLastModified("2026-01-02\n", new DateOnly(2026, 12, 30));

        // Assert
        Assert.Equal(new DateOnly(2026, 1, 2), date);
        Assert.False(isFallback);
    }

    [Fact]
    public void ResolveLastModified_WithoutGitOutput_UsesTodayAndFlagsFallback()
    {
        // Act
        var (date, isFallback) = VersionInfo.ResolveLastModified("", new DateOnly(2026, 12, 30));

        // Assert
        Assert.Equal(new DateOnly(2026, 12, 30), date);
        Assert.True(isFallback);
    }
}
