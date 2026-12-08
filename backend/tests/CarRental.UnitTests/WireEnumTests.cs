using System.Text.Json;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Security;
using CarRental.Api.Shared.Time;
using Xunit;

namespace CarRental.UnitTests;

public sealed class WireEnumTests
{
    [Theory]
    [InlineData(BookingStatus.Pending, "PENDING")]
    [InlineData(BookingStatus.InProgress, "IN_PROGRESS")]
    [InlineData(BookingStatus.Cancelled, "CANCELLED")]
    public void Format_WhenBookingStatusIsValid_ReturnsWireValue(BookingStatus status, string expected)
    {
        Assert.Equal(expected, WireEnum<BookingStatus>.Format(status));
        Assert.Equal(status, WireEnum<BookingStatus>.Parse(expected));
        Assert.Equal($"\"{expected}\"", JsonSerializer.Serialize(status));
        Assert.Equal(status, JsonSerializer.Deserialize<BookingStatus>($"\"{expected}\""));
    }

    [Theory]
    [InlineData("\"pending\"")]
    [InlineData("\"UNKNOWN\"")]
    [InlineData("0")]
    [InlineData("null")]
    public void Deserialize_WhenWireValueIsInvalid_ThrowsJsonException(string json)
        => Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<BookingStatus>(json));

    [Fact]
    public void Convert_WhenPersistingBookingStatus_UsesWireName()
    {
        var converter = new WireEnumValueConverter<BookingStatus>();
        Assert.Equal("IN_PROGRESS", converter.ConvertToProvider(BookingStatus.InProgress));
        Assert.Equal(BookingStatus.InProgress, converter.ConvertFromProvider("IN_PROGRESS"));
    }

    [Fact]
    public void RoleNames_WhenRead_UseCanonicalValues()
    {
        Assert.Equal("GUEST", RoleNames.Guest);
        Assert.Equal("RENTER", RoleNames.Renter);
        Assert.Equal("VEHICLE_OWNER", RoleNames.VehicleOwner);
        Assert.Equal("ADMIN", RoleNames.Admin);
    }

    [Fact]
    public void UtcNow_WhenRead_ReturnsUtcTime()
    {
        IClock clock = new SystemClock();
        Assert.Equal(TimeSpan.Zero, clock.UtcNow.Offset);
    }
}
