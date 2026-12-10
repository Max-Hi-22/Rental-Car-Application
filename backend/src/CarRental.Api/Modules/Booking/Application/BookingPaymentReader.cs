using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Time;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Booking.Application;
public sealed class BookingPaymentReader(BookingLifecycleStore store, IClock clock, AppDbContext db, IServiceProvider? services = null) : IBookingPaymentReader
{
    public async Task<IReadOnlyList<Guid>> GetBookingIdsForAccountAsync(Guid accountId, CancellationToken cancellationToken)
    {
        if (accountId == Guid.Empty) return [];
        return await db.Set<RentalBooking>().AsNoTracking()
            .Where(b => b.RenterId == accountId || b.OwnerId == accountId)
            .Select(b => b.Id).Distinct().OrderBy(id => id)
            .ToListAsync(cancellationToken);
    }

    public async Task<PaymentEligibilityDto> GetPaymentEligibilityAsync(Guid bookingId, PaymentKind kind, CancellationToken ct)
    {
        var b = await store.FindAsync(bookingId, ct);
        var blocking = await store.BlockedAsync(bookingId, ct);
        var eligible = !blocking && (kind switch
        {
            PaymentKind.Advance => b.BookingStatus == BookingStatus.Accepted && b.HoldExpiresAt is { } hold && BookingRules.CanOpenAdvanceSession(clock.UtcNow, hold),
            PaymentKind.Remaining => TripReturnPolicy.CanPayRemaining(b, clock.UtcNow, services?.GetService<BookingTripSimulation>()?.Enabled == true),
            _ => false
        });
        // Recheck before opening/applying a V2 balance payment, including previously prepared pickups.
        // V1 balances remain payable after completion even when the vehicle has a newer trip.
        var otherTripActive = eligible && kind == PaymentKind.Remaining && b.TripFlowVersion >= 2 &&
            await store.HasOtherActiveTripAsync(b, ct);
        eligible = eligible && !otherTripActive;
        // Payment checks paid amount, session exclusivity, account eligibility and outstanding obligations.
        return new(b.Id, b.RenterId, b.OwnerId, b.BookingStatus, eligible,
            eligible ? null : blocking ? "BLOCKING_EXCEPTION" : otherTripActive ? "ANOTHER_TRIP_IN_PROGRESS" : "BOOKING_PAYMENT_NOT_ELIGIBLE",
            kind == PaymentKind.Advance ? b.AdvancePaymentAmount : kind == PaymentKind.Remaining ? b.RemainingRentalFee : 0,
            b.HoldExpiresAt, blocking);
    }
    public async Task<BookingFinancialSnapshotDto> GetBookingFinancialSnapshotAsync(Guid bookingId, CancellationToken ct)
    {
        var b = await store.FindAsync(bookingId, ct);
        return new(b.Id, b.RenterId, b.OwnerId, b.VehicleId, b.VehicleIdentityId, b.BookingStatus, b.ScheduledStartAt, b.ScheduledEndAt,
            b.ConfirmedAt, b.CompletedAt, b.CancelledAt, b.BaseRentalFee, b.DiscountAmount, b.TotalRentalFee, b.AdvancePaymentAmount,
            b.RemainingRentalFee, b.AdminSubsidyAmount, b.OwnerDiscountAmount, b.OwnerRentalEntitlement, b.FundingSource, b.PromotionId,
            b.PromotionVersion, b.Currency, b.BillingPolicyVersion, b.CancellationPolicyVersion, b.CancellationReasonCode, b.StateVersion, b.TripFlowVersion, b.PickupReadyAt);
    }
}
