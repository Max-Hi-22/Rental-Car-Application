using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class BookingTripSimulationPolicyTests
{
    [Theory]
    [InlineData(true, true, true, "CarRental_Demo", true)]
    [InlineData(false, true, true, "CarRental_Demo", false)]
    [InlineData(true, false, true, "CarRental_Demo", false)]
    [InlineData(true, true, false, "CarRental_Demo", false)]
    [InlineData(true, true, true, "CarRental", false)]
    public void OnlyOptedInLocalDemoIsEnabled(bool dev, bool enabled, bool local, string db, bool expected) =>
        Assert.Equal(expected, BookingTripSimulationPolicy.Enabled(dev, enabled, local, db));

    [Theory]
    [InlineData(BookingStatus.Confirmed, false, "DEMO_START_TRIP")]
    [InlineData(BookingStatus.InProgress, true, "DEMO_COMPLETE_TRIP")]
    [InlineData(BookingStatus.Pending, false, null)]
    [InlineData(BookingStatus.Accepted, false, null)]
    [InlineData(BookingStatus.Cancelled, true, null)]
    [InlineData(BookingStatus.Completed, true, null)]
    [InlineData(BookingStatus.InProgress, false, null)]
    [InlineData(BookingStatus.Confirmed, true, null)]
    public void OnlyExpectedStatesAllowSimulation(BookingStatus status, bool started, string? expected)
    {
        var b = MakeBooking(status, started);
        Assert.Equal(expected, BookingTripSimulationPolicy.Action(b, b.RenterId, false, true));
    }

    [Fact]
    public void RejectsOtherActorBlockingExceptionMissingProofAndUnconfirmedBooking()
    {
        var b = MakeBooking(BookingStatus.Confirmed, false);
        Assert.Null(BookingTripSimulationPolicy.Action(b, b.OwnerId, false, true));
        Assert.Null(BookingTripSimulationPolicy.Action(b, b.RenterId, true, true));
        Assert.Null(BookingTripSimulationPolicy.Action(b, b.RenterId, false, false));
        b.ConfirmedAt = null;
        Assert.Null(BookingTripSimulationPolicy.Action(b, b.RenterId, false, true));
    }

    private static RentalBooking MakeBooking(BookingStatus status, bool started) => new()
    {
        RenterId = Guid.NewGuid(), OwnerId = Guid.NewGuid(), BookingStatus = status,
        ConfirmedAt = DateTimeOffset.UtcNow.AddMinutes(-2), StartedAt = started ? DateTimeOffset.UtcNow.AddMinutes(-1) : null
    };
}
