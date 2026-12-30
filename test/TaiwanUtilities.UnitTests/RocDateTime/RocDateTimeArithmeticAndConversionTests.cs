namespace TaiwanUtilities.UnitTests;

using System.ComponentModel;
using System.Data.SqlTypes;

using TaiwanUtilities;

using Xunit;

// 算術運算子、與 BCL 日期型別之間的轉換、TypeConverter 與 IConvertible
[Trait("Category", "Unit")]
public sealed class RocDateTimeArithmeticAndConversionTests
{
    private static readonly RocDateTime s_sample = new(114, 10, 24, 13, 45, 30);

    [Fact]
    public void OperatorPlusAndMinus_TimeSpan_ShiftsTheValue()
    {
        // Arrange
        var span = new TimeSpan(1, 2, 3, 4);

        // Act
        var later = s_sample + span;
        var earlier = s_sample - span;

        // Assert
        Assert.Equal(new RocDateTime(114, 10, 25, 15, 48, 34), later);
        Assert.Equal(new RocDateTime(114, 10, 23, 11, 42, 26), earlier);
        Assert.Equal(s_sample, later - span);
    }

    [Fact]
    public void OperatorMinus_AnotherPointInTime_ReturnsTheInterval()
    {
        // Arrange
        var other = new RocDateTime(114, 10, 23, 13, 45, 30);
        var otherOffset = other.ToDateTimeOffset();
        var otherUtc = otherOffset.UtcDateTime;

        // Act
        var fromRoc = s_sample - other;
        var fromOffset = s_sample - otherOffset;

        // Assert
        Assert.Equal(TimeSpan.FromDays(1), fromRoc);
        Assert.Equal(TimeSpan.FromDays(1), fromOffset);
        Assert.Equal(TimeSpan.FromDays(1), s_sample.ToDateTimeOffset() - new DateTimeOffset(otherUtc));
    }

    [Theory]
    [InlineData(1, 0, 0, 0)]
    [InlineData(0, 1, 0, 0)]
    [InlineData(0, 0, 1, 0)]
    [InlineData(0, 0, 0, 1)]
    public void AddSmallUnits_AnyUnit_MatchesAddingTheEquivalentTimeSpan(int hours, int minutes, int seconds, int milliseconds)
    {
        // Arrange
        var span = new TimeSpan(0, hours, minutes, seconds, milliseconds);

        // Act
        var viaMethods = s_sample
            .AddHours(hours)
            .AddMinutes(minutes)
            .AddSeconds(seconds)
            .AddMilliseconds(milliseconds);

        // Assert
        Assert.Equal(s_sample.Add(span), viaMethods);
        Assert.Equal(s_sample.AddTicks(span.Ticks), viaMethods);
    }

    [Fact]
    public void Components_Sample_ExposeEachPart()
    {
        // Arrange
        var value = new RocDateTime(114, 10, 24, 13, 45, 30, 678);

        // Act & Assert
        Assert.Equal(114, value.Year);
        Assert.Equal(10, value.Month);
        Assert.Equal(24, value.Day);
        Assert.Equal(13, value.Hour);
        Assert.Equal(45, value.Minute);
        Assert.Equal(30, value.Second);
        Assert.Equal(678, value.Millisecond);
        Assert.Equal(DayOfWeek.Friday, value.DayOfWeek);
        Assert.Equal(new TimeSpan(0, 13, 45, 30, 678), value.TimeOfDay);
        Assert.Equal(value.ToDateTimeOffset().Ticks, value.Ticks);
    }

    [Fact]
    public void ImplicitConversions_DateTimeOffset_RoundTripAsTheSameInstant()
    {
        // Arrange
        var instant = new DateTimeOffset(2025, 10, 24, 5, 45, 30, TimeSpan.Zero);

        // Act
        RocDateTime roc = instant;
        DateTimeOffset back = roc;

        // Assert
        Assert.Equal(s_sample, roc);
        Assert.Equal(instant, back);
        Assert.Equal(TimeSpan.FromHours(8), back.Offset);
    }

    [Fact]
    public void ImplicitConversions_SqlDateTime_RoundTrips()
    {
        // Arrange
        var sql = new SqlDateTime(2025, 10, 24, 13, 45, 30);

        // Act
        RocDateTime roc = sql;
        SqlDateTime back = roc;

        // Assert
        Assert.Equal(s_sample, roc);
        Assert.Equal(sql, back);
    }

    [Fact]
    public void From_NullableInputs_PropagateNull()
    {
        // Arrange
        var noDateTime = default(DateTime?);
        var noOffset = default(DateTimeOffset?);

        // Act & Assert
        Assert.Null(RocDateTime.From(noDateTime));
        Assert.Null(RocDateTime.From(noOffset));
        Assert.Equal(s_sample, RocDateTime.From((DateTime?)s_sample.ToDateTime()));
        Assert.Equal(s_sample, RocDateTime.From((DateTimeOffset?)s_sample.ToDateTimeOffset()));
    }

#if NET6_0_OR_GREATER
    // DateOnly、TimeOnly 只有 LTS 版本的組件才有
    [Fact]
    public void Deconstruct_Sample_SplitsIntoWesternDateAndTime()
    {
        // Act
        var (date, time) = s_sample;

        // Assert
        Assert.Equal(new DateOnly(2025, 10, 24), date);
        Assert.Equal(new TimeOnly(13, 45, 30), time);
    }
#endif

    [Fact]
    public void TypeConverter_SupportedTypes_ConvertBothWays()
    {
        // Arrange
        var converter = TypeDescriptor.GetConverter(typeof(RocDateTime));
        var text = s_sample.ToString(RocDateTimeFormats.LongGeneral);

        // Act
        var fromText = converter.ConvertFrom(text);
        var fromDateTime = converter.ConvertFrom(s_sample.ToDateTime());
        var fromOffset = converter.ConvertFrom(s_sample.ToDateTimeOffset());
        var toDateTime = converter.ConvertTo(s_sample, typeof(DateTime));
        var toOffset = converter.ConvertTo(s_sample, typeof(DateTimeOffset));

        // Assert
        Assert.True(converter.CanConvertFrom(typeof(string)));
        Assert.True(converter.CanConvertTo(typeof(DateTime)));
        Assert.False(converter.CanConvertFrom(typeof(Guid)));
        Assert.Equal(s_sample, fromText);
        Assert.Equal(s_sample, fromDateTime);
        Assert.Equal(s_sample, fromOffset);
        Assert.Equal(s_sample.ToDateTime(), toDateTime);
        Assert.Equal(s_sample.ToDateTimeOffset(), toOffset);
    }

    [Fact]
    public void Convert_ToDateTimeAndString_UsesIConvertible()
    {
        // Act
        var dateTime = Convert.ToDateTime(s_sample);
        var typeCode = Convert.GetTypeCode(s_sample);

        // Assert
        Assert.Equal(s_sample.ToDateTime(), dateTime);
        Assert.Equal(TypeCode.DateTime, typeCode);
        Assert.Throws<InvalidCastException>(delegate
        {
            Convert.ToInt32(s_sample);
        });
    }

    [Fact]
    public void EqualsAndCompareTo_BoxedBclDates_CompareByInstant()
    {
        // Arrange
        object sameInstant = s_sample.ToDateTimeOffset();
        object laterInstant = s_sample.ToDateTimeOffset().AddSeconds(1);

        // Act & Assert
        Assert.True(s_sample.Equals(sameInstant));
        Assert.False(s_sample.Equals(laterInstant));
        Assert.Equal(0, s_sample.CompareTo(sameInstant));
        Assert.True(s_sample.CompareTo(laterInstant) < 0);
    }
}
