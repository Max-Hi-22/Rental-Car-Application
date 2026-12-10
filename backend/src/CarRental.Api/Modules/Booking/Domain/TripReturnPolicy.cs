using System.Linq.Expressions;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Booking.Domain;

public static class TripReturnPolicy
{
    // Shared EF-translatable occupancy check: compare physical identity, not listing ID.
    public static Expression<Func<RentalBooking, bool>> OtherActiveTrip(Guid bookingId, Guid vehicleIdentityId) =>
        other => other.Id != bookingId && other.VehicleIdentityId == vehicleIdentityId &&
            other.BookingStatus == BookingStatus.InProgress;

    // Called only by the guarded local simulation command, under booking/payment locks,
    // after verified advance, reservation and blocking-exception checks.
    public static bool TryPrepareDemoPickup(RentalBooking b, DateTimeOffset now)
    {
        if (b.TripFlowVersion < 2 || b.BookingStatus != BookingStatus.Confirmed ||
            b.ConfirmedAt is not { } confirmed || confirmed > now || b.StartedAt.HasValue ||
            b.PickupReadyAt.HasValue || now >= b.ScheduledEndAt) return false;
        b.PickupReadyAt = now;
        return true;
    }

    public static bool CanPayRemaining(RentalBooking b, DateTimeOffset now, bool demoEnabled) =>
        b.TripFlowVersion < 2 ? b.BookingStatus == BookingStatus.Completed :
        b.BookingStatus == BookingStatus.Confirmed && b.PickupReadyAt is { } ready &&
        ready <= now && now < b.ScheduledEndAt && (now >= b.ScheduledStartAt || demoEnabled);

    public static bool FullyPaid(RentalBooking b, PaymentSummaryDto summary) =>
        summary.BookingId == b.Id && summary.TotalRentalFee == b.TotalRentalFee &&
        summary.AppliedAdvanceAmount == b.AdvancePaymentAmount &&
        summary.AppliedRemainingAmount == b.RemainingRentalFee &&
        summary.PaymentStatus == OverallPaymentStatus.FullyPaid;

    public static bool CanConfirmReturn(RentalBooking b, DateTimeOffset now, bool demoEnabled) =>
        b.TripFlowVersion >= 2 && b.BookingStatus == BookingStatus.InProgress &&
        b.StartedAt is { } started && started <= now && b.CompletedAt is null &&
        (now >= b.ScheduledEndAt || (demoEnabled && b.ReturnReadyAt is { } ready && ready <= now));

    public static bool CanFinishWithException(ExceptionType type) =>
        type is ExceptionType.VehicleDamage or ExceptionType.CollateralNotReturned or ExceptionType.TripOverdue;
}
