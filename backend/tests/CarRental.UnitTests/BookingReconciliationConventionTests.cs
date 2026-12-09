using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class BookingReconciliationConventionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(ReconciliationStatuses.DefinitiveUnpaid, false, false, true)]
    [InlineData(ReconciliationStatuses.DefinitiveUnpaid, true, false, false)]
    [InlineData(ReconciliationStatuses.DefinitiveUnpaid, false, true, false)]
    [InlineData(ReconciliationStatuses.VerifiedSuccess, true, true, false)]
    [InlineData(ReconciliationStatuses.VerifiedSuccess, false, false, false)]
    [InlineData(ReconciliationStatuses.Unknown, true, false, false)]
    [InlineData(ReconciliationStatuses.Unknown, false, false, false)]
    [InlineData("UNRECOGNIZED", false, false, false)]
    public void OnlyDefinitiveUnpaidWithNoChargeDataAllowsEarlyExpiry(
        string status, bool hasTransaction, bool hasPaidTime, bool expected)
    {
        var result = new ReconciliationResultDto(status,
            hasTransaction ? Guid.NewGuid() : null, hasPaidTime ? Now : null);
        var booking = new RentalBooking
        {
            BookingStatus = BookingStatus.Accepted,
            HoldExpiresAt = Now,
            ScheduledStartAt = Now.AddHours(2)
        };
        var unpaid = BookingLifecyclePolicy.IsDefinitivelyUnpaid(result);
        Assert.Equal(expected, unpaid);
        Assert.Equal(expected, BookingLifecyclePolicy.HasReachedExpiry(booking, Now, unpaid));
        Assert.True(BookingLifecyclePolicy.HasReachedExpiry(booking, Now.AddMinutes(30), unpaid));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LegacyCollateralExceptionCannotBeReported(bool owner)
    {
        Assert.False(ExceptionPolicy.ActorCanReport(ExceptionType.CollateralUnavailable, owner, Now, Now));
        Assert.True(ExceptionPolicy.ActorCanReport(ExceptionType.VehicleMismatch, owner, Now, Now));
    }
}
