using Xunit.Abstractions;

using System.Reflection;

using Site.Builder.Api;

using TaiwanUtilities;

namespace Site.Builder.UnitTests.Api;

public sealed class XmlDocIdTests
{
    private readonly ITestOutputHelper _output;

    public XmlDocIdTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void For_KnownMembers_MatchDocumentationFile()
    {
        // Arrange
        var members = new (MemberInfo Member, string Expected)[]
        {
            (typeof(ZipCode), "T:TaiwanUtilities.ZipCode"),
            (typeof(ZipCode).GetMethod(nameof(ZipCode.Find))!, "M:TaiwanUtilities.ZipCode.Find(System.String)"),
            (typeof(ZipCode).GetMethod(nameof(ZipCode.GetSuggestions))!, "M:TaiwanUtilities.ZipCode.GetSuggestions(System.String,System.Int32)"),
            (
                typeof(PostalAddress).GetMethod(nameof(PostalAddress.TryParse), [typeof(string), typeof(PostalAddress).MakeByRefType()])!,
                "M:TaiwanUtilities.PostalAddress.TryParse(System.String,TaiwanUtilities.PostalAddress@)"),
            (
                typeof(RocDateTime).GetConstructor([typeof(int), typeof(int), typeof(int)])!,
                "M:TaiwanUtilities.RocDateTime.#ctor(System.Int32,System.Int32,System.Int32)"),
            (
                typeof(RocDateTime).GetMethod(nameof(RocDateTime.TryParse), [typeof(ReadOnlySpan<char>), typeof(RocDateTime).MakeByRefType()])!,
                "M:TaiwanUtilities.RocDateTime.TryParse(System.ReadOnlySpan{System.Char},TaiwanUtilities.RocDateTime@)"),
            (
                typeof(TaiwanIdentifiers).GetProperty(nameof(TaiwanIdentifiers.NationalIdentificationCardNumber))!,
                "P:TaiwanUtilities.TaiwanIdentifiers.NationalIdentificationCardNumber"),
        };

        foreach (var (member, expected) in members)
        {
            // Act
            var actual = XmlDocId.For(member);

            // Assert
            Assert.Equal(expected, actual);
        }
    }

    [Fact]
    public void For_EveryListedMember_HasAnEntryOrIsReported()
    {
        // Arrange
        var xml = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TaiwanUtilities.xml"));
        var docs = XmlDocs.Load(xml);
        var members = typeof(ZipCode).Assembly
            .GetExportedTypes()
            .SelectMany(type => ApiMembers.For(type))
            .ToList();

        // Act
        var missing = members
            .Select(XmlDocId.For)
            .Where(id => docs.Get(id) is null)
            .ToList();

        // Assert
        _output.WriteLine($"missing {missing.Count} of {members.Count}");
        foreach (var id in missing)
        {
            _output.WriteLine(id);
        }

        Assert.True(missing.Count <= members.Count * 0.05, $"missing {missing.Count} of {members.Count}");
    }
}
