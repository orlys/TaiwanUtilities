using Site.Builder.Api;

namespace Site.Builder.UnitTests.Api;

public sealed class ApiMembersTests
{
    [Theory]
    [InlineData(typeof(TaiwanUtilities.RocHoliday))]
    [InlineData(typeof(TaiwanUtilities.ZipCode))]
    public void For_RecordStructAndStaticClass_OmitsAccessorsAndSynthesizedMembers(Type type)
    {
        // Act
        var names = ApiMembers.For(type).Select(member => member.Name).ToList();

        // Assert
        Assert.NotEmpty(names);
        Assert.DoesNotContain(names, name => name.StartsWith("get_", StringComparison.Ordinal) || name.StartsWith("set_", StringComparison.Ordinal));
        Assert.DoesNotContain("<Clone>$", names);
        Assert.DoesNotContain("Deconstruct", names);
        Assert.DoesNotContain("PrintMembers", names);
    }
}
