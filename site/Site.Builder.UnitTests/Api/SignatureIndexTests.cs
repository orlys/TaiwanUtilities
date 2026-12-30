using Site.Builder.Api;

namespace Site.Builder.UnitTests.Api;

public sealed class SignatureIndexTests
{
    [Fact]
    public void Create_ForZipCode_ListsSignatureWithFirstSentence()
    {
        // Arrange
        var docs = XmlDocs.Load(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TaiwanUtilities.xml")));
        var summary = docs.Get("M:TaiwanUtilities.ZipCode.Find(System.String)")!.Summary!;

        // Act
        var actual = SignatureIndex.Create(typeof(TaiwanUtilities.ZipCode).Assembly, docs);

        // Assert
        Assert.StartsWith("## API 簽章索引\n", actual);
        Assert.Contains("\n### ZipCode\n", actual);
        var line = Assert.Single(actual.Split('\n'), l => l.StartsWith("- `public static ZipCodeResult Find(string address)`", StringComparison.Ordinal));
        Assert.Equal($"- `public static ZipCodeResult Find(string address)`: {ApiPages.FirstSentence(summary)}", line);
        Assert.DoesNotContain("](/", actual);
    }
}
