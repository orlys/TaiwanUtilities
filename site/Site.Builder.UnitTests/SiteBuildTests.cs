namespace Site.Builder.UnitTests;

public sealed class SiteBuildTests
{
    private static readonly string s_root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "fake-repo"));

    public static TheoryData<string, bool> OutputCases()
    {
        var separator = Path.DirectorySeparatorChar.ToString();

        return new TheoryData<string, bool>
        {
            { s_root, false },
            { s_root + separator, false },
            { s_root + "-other", false },
            { Path.Combine(s_root, "site"), false },
            { Path.Combine(s_root, ".git"), false },
            { Path.Combine(s_root, "artifacts"), false },
            { Path.Combine(s_root, "artifacts") + separator, false },
            { Path.Combine(s_root, "artifacts", "..", "site"), false },
            { Path.Combine(s_root, "artifacts-x", "site"), false },
            { Path.Combine(s_root, "artifacts", "site"), true },
            { Path.Combine(s_root, "artifacts", "site") + separator, true },
        };
    }

    [Theory]
    [MemberData(nameof(OutputCases))]
    public void IsSafeOutputDirectory_WithOutput_ReturnsExpected(string output, bool expected)
    {
        // Act
        var actual = SiteBuild.IsSafeOutputDirectory(s_root, output);

        // Assert
        Assert.Equal(expected, actual);
    }
}
