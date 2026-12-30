using System.Reflection;

using Site.Builder.Api;

using TaiwanUtilities;

namespace Site.Builder.UnitTests.Api;

public sealed class CSharpSignatureTests
{
    [Fact]
    public void For_StaticMethod_RendersSignature()
    {
        // Arrange
        var method = typeof(ZipCode).GetMethod(nameof(ZipCode.Find))!;

        // Act
        var actual = CSharpSignature.For(method);

        // Assert
        Assert.Equal("public static ZipCodeResult Find(string address)", actual);
    }

    [Fact]
    public void DisplayName_ForOutParameterAndConversion_ListsParameterTypes()
    {
        // Arrange
        var tryParse = typeof(PostalAddress).GetMethod(nameof(PostalAddress.TryParse), [typeof(string), typeof(PostalAddress).MakeByRefType()])!;
        var conversion = typeof(RocDateTime).GetMethods().First(m => m.Name is "op_Implicit" && m.ReturnType == typeof(DateTime));
        var equality = typeof(RocDateTime).GetMethod("op_Equality")!;
        var constructor = typeof(RocDateTime).GetConstructor([typeof(int), typeof(int), typeof(int)])!;

        // Act
        var actual = new MemberInfo[] { tryParse, conversion, equality, constructor }.Select(CSharpSignature.DisplayName).ToList();

        // Assert
        Assert.Equal(
            ["TryParse(string?, out PostalAddress?)", "implicit operator DateTime(RocDateTime)", "operator ==(RocDateTime, RocDateTime)", "RocDateTime(int, int, int)"],
            actual);
    }

    [Fact]
    public void For_MethodWithNullableParameter_RendersQuestionMark()
    {
        // Arrange
        var method = typeof(NationalIdentificationCardNumber).GetMethod(nameof(NationalIdentificationCardNumber.Validate), [typeof(string), typeof(bool)])!;

        // Act
        var actual = CSharpSignature.For(method);

        // Assert
        Assert.Equal("public bool Validate(string? input, bool applyOldRules)", actual);
    }

    [Fact]
    public void For_NullableReturn_RendersQuestionMark()
    {
        // Arrange
        var method = typeof(PostalAddress).GetMethod(nameof(PostalAddress.ToEnglish))!;

        // Act
        var actual = CSharpSignature.For(method);

        // Assert
        Assert.Equal("public string? ToEnglish()", actual);
    }

    [Fact]
    public void For_StaticProperty_RendersAccessors()
    {
        // Arrange
        var property = typeof(TaiwanIdentifiers).GetProperty(nameof(TaiwanIdentifiers.NationalIdentificationCardNumber))!;

        // Act
        var actual = CSharpSignature.For(property);

        // Assert
        Assert.Equal("public static NationalIdentificationCardNumber NationalIdentificationCardNumber { get; }", actual);
    }

    [Fact]
    public void For_DefaultParameter_RendersDefault()
    {
        // Arrange
        var method = typeof(ZipCode).GetMethod(nameof(ZipCode.GetSuggestions))!;

        // Act
        var actual = CSharpSignature.For(method);

        // Assert
        Assert.EndsWith("int maxResults = 10)", actual);
    }

    [Fact]
    public void For_OutParameter_RendersOut()
    {
        // Arrange
        var method = typeof(PostalAddress).GetMethod(nameof(PostalAddress.TryParse), [typeof(string), typeof(PostalAddress).MakeByRefType()])!;

        // Act
        var actual = CSharpSignature.For(method);

        // Assert
        Assert.Contains("out PostalAddress? result", actual);
    }

    [Fact]
    public void For_ImplicitOperator_RendersOperatorSyntax()
    {
        // Arrange
        var method = typeof(RocDateTime).GetMethod("op_Implicit", [typeof(DateTime)])!;

        // Act
        var actual = CSharpSignature.For(method);

        // Assert
        Assert.Equal("public static implicit operator RocDateTime(DateTime dateTime)", actual);
    }

    [Fact]
    public void For_Constructor_RendersTypeName()
    {
        // Arrange
        var constructor = typeof(RocDateTime).GetConstructor([typeof(int), typeof(int), typeof(int)])!;

        // Act
        var actual = CSharpSignature.For(constructor);

        // Assert
        Assert.Equal("public RocDateTime(int year, int month, int day)", actual);
    }

    [Fact]
    public void For_EnumValue_RendersNameAndNumber()
    {
        // Arrange
        var field = typeof(DayOfWeek).GetField(nameof(DayOfWeek.Monday))!;

        // Act
        var actual = CSharpSignature.For(field);

        // Assert
        Assert.Equal("Monday = 1", actual);
    }

    [Fact]
    public void For_ExtensionMethod_RendersThis()
    {
        // Arrange
        var method = typeof(Enumerable).GetMethod(nameof(Enumerable.Any), [typeof(IEnumerable<>).MakeGenericType(Type.MakeGenericMethodParameter(0))])!;

        // Act
        var actual = CSharpSignature.For(method);

        // Assert
        Assert.Equal("public static bool Any<TSource>(this IEnumerable<TSource> source)", actual);
    }

    [Fact]
    public void For_EveryListedMember_RendersWithoutThrowing()
    {
        // Arrange
        var members = typeof(ZipCode).Assembly
            .GetExportedTypes()
            .SelectMany(type => ApiMembers.For(type).Prepend(type))
            .ToList();

        // Act
        var signatures = members.Select(CSharpSignature.For).ToList();

        // Assert
        Assert.All(signatures, signature => Assert.False(string.IsNullOrWhiteSpace(signature)));
    }
}
