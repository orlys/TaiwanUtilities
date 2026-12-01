namespace TaiwanUtilities.UnitTests;

using TaiwanUtilities;

using Xunit;

// 產生器一律用固定種子：失敗時可以用同一個種子重現
[Trait("Category", "Unit")]
public sealed class PostalAddressGeneratorTests
{
    private const int Seed = 20261129;

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(250)]
    public void Generate_RequestedCount_ReturnsExactlyThatMany(int count)
    {
        // Arrange
        var generator = new PostalAddressGenerator(Seed);

        // Act
        var addresses = generator.Generate(count);

        // Assert
        Assert.Equal(count, addresses.Count);
    }

    [Fact]
    public void Generate_SameSeed_ProducesTheSameSequence()
    {
        // Arrange
        var first = new PostalAddressGenerator(Seed);
        var second = new PostalAddressGenerator(Seed);

        // Act
        var firstRun = first.Generate(200).Select(address => address.FullAddress);
        var secondRun = second.Generate(200).Select(address => address.FullAddress);

        // Assert
        Assert.Equal(firstRun, secondRun);
    }

    [Fact]
    public void Generate_EveryAddress_ResolvesToItsOwnZipCode()
    {
        // Arrange
        var generator = new PostalAddressGenerator(Seed);

        // Act
        var addresses = generator.Generate(1000);
        var mismatches = addresses
            .Where(address => !address.Validate())
            .Select(address => $"{address.FullAddress} => {address.ZipCode}")
            .ToList();

        // Assert
        Assert.Empty(mismatches);
    }

    [Fact]
    public void Generate_ManyAddresses_CoversSeveralCities()
    {
        // Arrange
        var generator = new PostalAddressGenerator(Seed);

        // Act
        var cities = generator
            .Generate(500)
            .Select(address => address.Address.City)
            .Distinct()
            .Count();

        // Assert
        Assert.InRange(cities, 10, 24);
    }

    [Fact]
    public void Generate_WithProgressCallback_ReportsEveryTenThousandAddresses()
    {
        // Arrange
        const int COUNT = 20_000;
        var generator = new PostalAddressGenerator(Seed);
        var reported = new List<(int Done, int Total)>();

        // Act
        generator.Generate(COUNT, (done, total) => reported.Add((done, total)));

        // Assert
        Assert.Equal([(10_000, COUNT), (20_000, COUNT)], reported);
    }
}
