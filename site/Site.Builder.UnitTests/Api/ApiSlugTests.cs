using Site.Builder.Api;

namespace Site.Builder.UnitTests.Api;

public sealed class ApiSlugTests
{
    [Theory]
    [InlineData(typeof(TaiwanUtilities.TaiwanIdentifiers), "taiwan-identifiers")]
    [InlineData(typeof(TaiwanUtilities.ZipCode), "zip-code")]
    [InlineData(typeof(TaiwanUtilities.RocDateTime), "roc-date-time")]
    [InlineData(typeof(TaiwanUtilities.ElectronicInvoiceMobileBarCode), "electronic-invoice-mobile-bar-code")]
    [InlineData(typeof(System.IO.IOException), "io-exception")]
    public void For_WithPascalCase_ReturnsKebab(Type type, string expected)
    {
        // Act
        var actual = ApiSlug.For(type);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("Find", "find")]
    [InlineData("IReadOnlyList<int>", "i-read-only-list-int")]
    [InlineData("DateTime?", "date-time")]
    [InlineData("op_Implicit", "op-implicit")]
    public void Kebab_WithMemberOrTypeName_ReturnsKebab(string name, string expected)
    {
        // Act
        var actual = ApiSlug.Kebab(name);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void For_WithGenericType_AppendsArity()
    {
        // Act
        var actual = ApiSlug.For(typeof(List<>));

        // Assert
        Assert.Equal("list-1", actual);
    }

    [Fact]
    public void For_EveryExportedType_IsUnique()
    {
        // Arrange
        var types = typeof(TaiwanUtilities.ZipCode).Assembly.GetExportedTypes();

        // Act
        var duplicates = types
            .GroupBy(ApiSlug.For)
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key}: {string.Join(", ", group.Select(type => type.FullName))}")
            .ToList();

        // Assert
        Assert.Empty(duplicates);
    }
}
