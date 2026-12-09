using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class BookingResponsePolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);
    private static RentalBooking Pending(int leadMinutes = 120, BookingStatus status = BookingStatus.Pending,
        bool confirmed = false) => new()
    {
        Id = Guid.NewGuid(), OwnerId = Guid.NewGuid(), RenterId = Guid.NewGuid(), VehicleId = Guid.NewGuid(),
        BookingStatus = status, ScheduledStartAt = Now.AddMinutes(leadMinutes),
        ScheduledEndAt = Now.AddMinutes(leadMinutes + 120), ResponseDeadlineAt = Now.AddMinutes(leadMinutes - 15),
        ConfirmedAt = confirmed ? Now.AddHours(-1) : null,
        VehicleSnapshotJson = """{"brand":"Toyota","model":"Vios","vehicleType":"SEDAN","provinceCode":"79","districtName":"District 7","licensePlate":"TEST-001"}"""
    };

    [Fact]
    public void WrongOwnerCannotRespond()
    {
        var b = Pending();
        Assert.Equal(404, Assert.Throws<BookingRequestException>(() => BookingResponsePolicy.EnsureOwnerCanRespond(b, Guid.NewGuid(), Now)).Status);
    }
    [Theory]
    [InlineData(BookingStatus.Accepted)]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Rejected)]
    public void NonPendingCannotRespond(BookingStatus status)
    {
        var b = Pending(status: status);
        Assert.Equal(409, Assert.Throws<BookingRequestException>(() => BookingResponsePolicy.EnsureOwnerCanRespond(b, b.OwnerId, Now)).Status);
    }
    [Fact]
    public void ExactResponseDeadlineIsTooLate()
    {
        var b = Pending(15);
        Assert.Equal("BOOKING_DEADLINE_PASSED", Assert.Throws<BookingRequestException>(() => BookingResponsePolicy.CreateHold(b, Now)).Code);
    }
    [Theory]
    [InlineData(120, 60)]
    [InlineData(35, 35)]
    public void HoldIsFixedAndIncludesBuffer(int lead, int expectedHold)
    {
        var b = Pending(lead);
        var hold = BookingResponsePolicy.CreateHold(b, Now);
        Assert.Equal(ReservationStatus.Held, hold.ReservationStatus);
        Assert.Equal(Now.AddMinutes(expectedHold), hold.HoldExpiresAt);
        Assert.Equal(b.ScheduledEndAt.AddHours(2), hold.BlockedUntilAt);
        Assert.Equal(BookingStatus.Pending, b.BookingStatus);
    }
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void RejectRequiresReason(string? reason) => Assert.Throws<BookingRequestException>(() => BookingResponsePolicy.NormalizeRejectReason(reason));
    [Fact]
    public void RejectReasonIsTrimmedAndBounded()
    {
        Assert.Equal("Unavailable", BookingResponsePolicy.NormalizeRejectReason(" Unavailable "));
        Assert.Throws<BookingRequestException>(() => BookingResponsePolicy.NormalizeRejectReason(new string('x', 1001)));
    }
    [Fact]
    public void AssociatedAccountsAndAdminCanViewOnly()
    {
        var b = Pending();
        Assert.True(BookingReadPolicy.CanView(b, b.OwnerId, false));
        Assert.True(BookingReadPolicy.CanView(b, b.RenterId, false));
        Assert.True(BookingReadPolicy.CanView(b, Guid.NewGuid(), true));
        Assert.False(BookingReadPolicy.CanView(b, Guid.NewGuid(), false));
        Assert.False(BookingReadPolicy.CanView(b, Guid.Empty, true));
    }
    [Fact]
    public void ContactAndPickupHiddenBeforeConfirmation()
    {
        var b = Pending();
        Assert.False(BookingReadPolicy.CanSeePickup(b, b.RenterId, false));
        Assert.False(BookingReadPolicy.CanSeeContact(b, b.OwnerId));
        Assert.False(BookingReadPolicy.CanSeeContact(b, Guid.NewGuid()));
    }
    [Fact]
    public void ContactNotExposedToUnrelatedAccountAfterConfirmation()
    {
        var b = Pending(status: BookingStatus.Confirmed, confirmed: true);
        Assert.True(BookingReadPolicy.CanSeeContact(b, b.RenterId));
        Assert.True(BookingReadPolicy.CanSeePickup(b, b.OwnerId, false));
        Assert.False(BookingReadPolicy.CanSeeContact(b, Guid.NewGuid()));
        Assert.False(BookingReadPolicy.CanSeePickup(b, Guid.NewGuid(), false));
    }
    [Fact]
    public void VehicleProjectionMasksPlateBeforeConfirmation()
    {
        var b = Pending();
        Assert.Null(BookingReadPolicy.ProjectVehicle(b, false).LicensePlate);
        Assert.Equal("TEST-001", BookingReadPolicy.ProjectVehicle(b, true).LicensePlate);
    }
    [Fact]
    public void StatusFilterUsesWireNameNotNumericOrClrName()
    {
        Assert.Equal(BookingStatus.InProgress, BookingReadPolicy.ParseStatus("IN_PROGRESS"));
        Assert.Null(BookingReadPolicy.ParseStatus(null));
        Assert.Throws<BookingRequestException>(() => BookingReadPolicy.ParseStatus("1"));
        Assert.Throws<BookingRequestException>(() => BookingReadPolicy.ParseStatus("InProgress"));
    }
}
