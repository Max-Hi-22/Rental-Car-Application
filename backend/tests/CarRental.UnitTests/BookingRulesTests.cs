using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class BookingRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Start = Now.AddHours(48);

    [Theory]
    [InlineData(119, false)]
    [InlineData(120, true)]
    [InlineData(121, true)]
    [InlineData(480, true)]
    [InlineData(481, true)]
    [InlineData(43200, true)]
    [InlineData(43201, false)]
    public void RentalDurationBoundaries(int minutes, bool valid)
        => Assert.Equal(valid, BookingRules.ValidateRentalPeriod(Start, Start.AddMinutes(minutes), Now) is null);

    [Fact]
    public void RejectsPastAndNonMinuteTimestamps()
    {
        Assert.NotNull(BookingRules.ValidateRentalPeriod(Now.AddMinutes(-1), Now.AddHours(3), Now));
        Assert.NotNull(BookingRules.ValidateRentalPeriod(Start.AddSeconds(1), Start.AddHours(3), Now));
        Assert.NotNull(BookingRules.ValidateRentalPeriod(Start, Start.AddHours(2).AddMilliseconds(1), Now));
    }

    [Theory]
    [InlineData(14, false)]
    [InlineData(15, false)]
    [InlineData(16, true)]
    public void RequiresTimeBeforeResponseDeadline(int leadMinutes, bool valid)
    {
        var start = Now.AddMinutes(leadMinutes);
        Assert.Equal(valid, BookingRules.ValidateRentalPeriod(start, start.AddHours(2), Now) is null);
    }

    [Fact]
    public void ResponseDeadlineIsCappedAndExclusive()
    {
        Assert.Equal(Now.AddHours(24), BookingRules.ResponseDeadline(Now, Start));
        Assert.Equal(Now.AddMinutes(45), BookingRules.ResponseDeadline(Now, Now.AddHours(1)));
        Assert.False(BookingRules.CanRespond(Now, Now));
    }

    [Theory]
    [InlineData(14, false)]
    [InlineData(15, true)]
    [InlineData(16, true)]
    public void AdvanceSessionNeedsFifteenMinutes(int minutes, bool expected)
        => Assert.Equal(expected, BookingRules.CanOpenAdvanceSession(Now, Now.AddMinutes(minutes)));

    [Fact]
    public void HoldAndReconciliationAreCappedAtStart()
    {
        Assert.Equal(Now.AddHours(1), BookingRules.HoldDeadline(Now, Start));
        Assert.Equal(Now.AddMinutes(40), BookingRules.HoldDeadline(Now, Now.AddMinutes(40)));
        Assert.Equal(Now.AddMinutes(90), BookingRules.ReconciliationDeadline(Now.AddHours(1), Start));
        Assert.Equal(Now.AddMinutes(70), BookingRules.ReconciliationDeadline(Now.AddHours(1), Now.AddMinutes(70)));
    }

    [Theory]
    [InlineData(119, true)]
    [InlineData(120, false)]
    [InlineData(121, false)]
    public void BufferBoundary(int gap, bool expected)
    {
        var end = Start.AddHours(2);
        var next = end.AddMinutes(gap);
        Assert.Equal(expected, BookingRules.RentalIntervalsOverlap(Start, end, next, next.AddHours(2)));
        Assert.Equal(expected, BookingRules.RentalIntervalsOverlap(next, next.AddHours(2), Start, end));
    }

    [Fact]
    public void CannotOrdinarilyCancelAtStart()
    {
        Assert.False(BookingRules.CanCancelNormally(BookingStatus.Confirmed, true, Start, Start));
        Assert.False(BookingRules.CanCancelNormally(BookingStatus.Pending, false, Now, Start));
        Assert.True(BookingRules.CanCancelNormally(BookingStatus.Pending, true, Now, Start));
    }

    [Theory]
    [InlineData(BookingStatus.Pending, BookingStatus.Accepted, TransitionSource.Owner, false, true)]
    [InlineData(BookingStatus.Pending, BookingStatus.Confirmed, TransitionSource.SystemPayment, false, false)]
    [InlineData(BookingStatus.Accepted, BookingStatus.Confirmed, TransitionSource.SystemPayment, false, true)]
    [InlineData(BookingStatus.Accepted, BookingStatus.Confirmed, TransitionSource.Renter, false, false)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.InProgress, TransitionSource.SystemSchedule, false, true)]
    [InlineData(BookingStatus.InProgress, BookingStatus.Completed, TransitionSource.SystemSchedule, false, true)]
    [InlineData(BookingStatus.InProgress, BookingStatus.Completed, TransitionSource.Owner, false, false)]
    [InlineData(BookingStatus.Expired, BookingStatus.Confirmed, TransitionSource.SystemPayment, false, false)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Confirmed, TransitionSource.SystemPayment, false, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.Cancelled, TransitionSource.AdminException, false, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.Cancelled, TransitionSource.AdminException, true, true)]
    public void TransitionRequiresAllowedSourceAndState(BookingStatus from, BookingStatus to,
        TransitionSource source, bool noTrip, bool expected)
        => Assert.Equal(expected, BookingRules.CanTransition(from, to, source, noTrip));
}
