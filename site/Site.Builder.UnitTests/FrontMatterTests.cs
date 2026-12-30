namespace Site.Builder.UnitTests;

public sealed class FrontMatterTests
{
    [Fact]
    public void Parse_WithFields_ReturnsFieldsAndBody()
    {
        // Arrange
        var text = "---\ntitle: 標題\npath: /zipcode\n---\n# H1\n";

        // Act
        var (fields, body) = FrontMatter.Parse(text);

        // Assert
        Assert.Equal("標題", fields["title"]);
        Assert.Equal("/zipcode", fields["path"]);
        Assert.Equal("# H1\n", body);
    }

    [Fact]
    public void Parse_WithCrlf_ReturnsSameFieldsAndBody()
    {
        // Arrange
        var text = "---\r\ntitle: 標題\r\npath: /zipcode\r\n---\r\n# H1\r\n";

        // Act
        var (fields, body) = FrontMatter.Parse(text);

        // Assert
        Assert.Equal("標題", fields["title"]);
        Assert.Equal("/zipcode", fields["path"]);
        Assert.Equal("# H1\n", body);
    }

    [Fact]
    public void Parse_WithColonInValue_KeepsRestOfLine()
    {
        // Arrange
        var text = "---\ntitle: C# 3+3: 離線\n---\n";

        // Act
        var (fields, _) = FrontMatter.Parse(text);

        // Assert
        Assert.Equal("C# 3+3: 離線", fields["title"]);
    }

    [Fact]
    public void Parse_WithoutOpeningDelimiter_ThrowsFormatException()
    {
        // Act
        Action act = () => FrontMatter.Parse("title: 標題\n---\n");

        // Assert
        Assert.Throws<FormatException>(act);
    }

    [Fact]
    public void Parse_WithoutClosingDelimiter_ThrowsFormatException()
    {
        // Act
        Action act = () => FrontMatter.Parse("---\ntitle: 標題\n# H1\n");

        // Assert
        Assert.Throws<FormatException>(act);
    }

    [Fact]
    public void Parse_WithLineWithoutSeparator_ThrowsFormatException()
    {
        // Act
        Action act = () => FrontMatter.Parse("---\ntitle 標題\n---\n");

        // Assert
        Assert.Throws<FormatException>(act);
    }
}
