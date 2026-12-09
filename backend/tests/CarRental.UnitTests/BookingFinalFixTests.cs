using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class BookingFinalFixTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void UnknownSafetyIsIndefinite()
        => Assert.Equal(DateTimeOffset.MaxValue, SafetyBlockPolicy.EffectiveEnd(null));

    [Fact]
    public void KnownSafetyPreservesBuffer()
    {
        Assert.Equal(Now.AddHours(2), SafetyBlockPolicy.EffectiveEnd(Now));
        Assert.True(BookingRules.Overlaps(Now.AddMinutes(119), Now.AddHours(3), Now, SafetyBlockPolicy.EffectiveEnd(Now)));
        Assert.False(BookingRules.Overlaps(Now.AddHours(2), Now.AddHours(3), Now, SafetyBlockPolicy.EffectiveEnd(Now)));
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void SafeAvailabilityCannotBeInFuture(int minutes, bool expected)
        => Assert.Equal(expected, SafetyBlockPolicy.CanRelease(Now.AddMinutes(minutes), Now));

    [Fact]
    public void MissingAvailabilityTimeRejected()
        => Assert.False(SafetyBlockPolicy.CanRelease(default, Now));

    [Theory]
    [InlineData(120, 60, 60)]
    [InlineData(30, 60, 0)]
    public void ReminderDoesNotScheduleInPast(int minutesToDeadline, int lead, int expected)
        => Assert.Equal(Now.AddMinutes(expected), BookingReminderPolicy.DueAt(Now.AddMinutes(minutesToDeadline), TimeSpan.FromMinutes(lead), Now));

    [Theory]
    [InlineData("BOOKING_RESPONSE_REMINDER", BookingStatus.Pending, true)]
    [InlineData("BOOKING_RESPONSE_REMINDER", BookingStatus.Accepted, false)]
    [InlineData("BOOKING_PAYMENT_REMINDER", BookingStatus.Accepted, true)]
    [InlineData("BOOKING_PAYMENT_REMINDER", BookingStatus.Confirmed, false)]
    [InlineData("BOOKING_PICKUP_REMINDER", BookingStatus.Confirmed, true)]
    [InlineData("BOOKING_PICKUP_REMINDER", BookingStatus.Cancelled, false)]
    [InlineData("BOOKING_RETURN_REMINDER", BookingStatus.InProgress, true)]
    [InlineData("BOOKING_RETURN_REMINDER", BookingStatus.Completed, false)]
    public void ReminderRequiresCurrentState(string type, BookingStatus state, bool expected)
    {
        var booking = new RentalBooking { BookingStatus = state, ResponseDeadlineAt = Now.AddHours(1), HoldExpiresAt = Now.AddMinutes(15), ScheduledStartAt = Now.AddHours(2), ScheduledEndAt = Now.AddHours(4) };
        Assert.Equal(expected, BookingReminderPolicy.ShouldNotify(type, booking, Now));
    }

    [Fact]
    public void ExpiredHoldReminderIsNotDelivered()
    {
        var booking = new RentalBooking { BookingStatus = BookingStatus.Accepted, HoldExpiresAt = Now };
        Assert.False(BookingReminderPolicy.ShouldNotify("BOOKING_PAYMENT_REMINDER", booking, Now));
    }
}
