using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Booking.Application;
// Internal only: caller has durably recorded a VERIFIED transaction, not a frontend redirect.
// Caller must NOT own a payment lock or transaction. Payment apply method must join this UoW.
public sealed class BookingAdvanceHandler(AppDbContext db, IServiceProvider services, BookingLifecycleStore store, IUnitOfWork uow, IClock clock) : IBookingPaymentEventHandler
{
    private T Require<T>() where T : class => services.GetService<T>() ?? throw new BookingRequestException("DEPENDENCY_UNAVAILABLE", 503);
    public async Task<PaymentApplicationDecisionDto> ApplyVerifiedAdvanceAsync(VerifiedPaymentEventDto e, CancellationToken ct)
    {
        if (e.TransactionId == Guid.Empty || e.SessionId == Guid.Empty || e.BookingId == Guid.Empty) throw new BookingRequestException("INVALID_PAYMENT_EVENT", 400);
        var candidate = await store.FindAsync(e.BookingId, ct);
        return await uow.ExecuteAsync(async token =>
        {
            await store.LockVehicleAsync(candidate, token);
            // Physical vehicle lock stabilizes candidate set. System rejects need no additional account locks (spec 18.1).
            var start = candidate.ScheduledStartAt - BookingRules.Buffer;
            var end = BookingRules.BlockedUntil(candidate.ScheduledEndAt);
            var competitors = await db.Set<RentalBooking>().Where(x => x.VehicleIdentityId == candidate.VehicleIdentityId && x.Id != candidate.Id &&
                x.BookingStatus == BookingStatus.Pending && x.ScheduledStartAt < end && x.ScheduledEndAt > start).ToListAsync(token);
            await store.LockIdsAsync("booking", competitors.Select(x => x.Id).Append(candidate.Id), token);
            var b = await store.LoadAsync(candidate, token);
            if (await db.ProcessedEvents.AnyAsync(x => x.Consumer == "booking.advance" && x.EventId == e.TransactionId, token))
                return new PaymentApplicationDecisionDto(b.Id, e.TransactionId, PaymentApplicationDecision.IgnoreRepeat, "ALREADY_PROCESSED");
            var reservation = await store.ReservationAsync(b.Id, token);
            var cancellation = await db.Set<BookingCancellation>().AsNoTracking().SingleOrDefaultAsync(x => x.BookingId == b.Id, token);
            var blocking = await store.BlockedAsync(b.Id, token);
            var decision = BookingLifecyclePolicy.DecideAdvance(b, e, clock.UtcNow, blocking,
                reservation?.ReservationStatus == ReservationStatus.Held && reservation.HoldExpiresAt == b.HoldExpiresAt, cancellation?.PreviousStatus);
            var promos = competitors.Select(x => x.PromotionId).Append(b.PromotionId).OfType<Guid>();
            if (decision == PaymentApplicationDecision.Apply) await store.LockIdsAsync("promotion", promos, token);
            await store.LockIdsAsync("payment", decision == PaymentApplicationDecision.Apply ? competitors.Select(x => x.Id).Append(b.Id) : new[] { b.Id }, token);
            var now = clock.UtcNow;
            // Recheck the clock after acquiring all locks. Never extend a hold.
            if (decision == PaymentApplicationDecision.Apply)
                decision = BookingLifecyclePolicy.DecideAdvance(b, e, now, blocking,
                    reservation?.ReservationStatus == ReservationStatus.Held && reservation.HoldExpiresAt == b.HoldExpiresAt, cancellation?.PreviousStatus);
            if (decision == PaymentApplicationDecision.Apply)
            {
                // Verify current eligibility before any mutation; dependency outages roll back and allow retry.
                var vehicleReader = Require<IVehicleBookingReader>();
                var info = await vehicleReader.GetVehicleBookingInfoAsync(b.VehicleId, token);
                var accounts = Require<IAccountEligibilityService>();
                if (info.VehicleIdentityId != b.VehicleIdentityId || info.OwnerId != b.OwnerId ||
                    !(await accounts.GetOwnerEligibilityAsync(b.OwnerId, token)).IsEligible ||
                    !(await accounts.GetRentalEligibilityAsync(b.RenterId, WireEnum<VehicleType>.Format(info.VehicleType), b.ScheduledEndAt, token)).IsEligible ||
                    !(await vehicleReader.CheckVehicleEligibilityAsync(b.VehicleId, b.ScheduledStartAt, b.ScheduledEndAt, true, token)).IsEligible ||
                    !(await Require<IBookingOccupancyReader>().CheckConflictAsync(b.VehicleId, b.ScheduledStartAt, b.ScheduledEndAt, b.Id, token)).IsAvailable)
                    decision = PaymentApplicationDecision.RefundUnapplied;
                now = clock.UtcNow;
                if (now >= BookingRules.ReconciliationDeadline(b.HoldExpiresAt!.Value, b.ScheduledStartAt)) decision = PaymentApplicationDecision.RefundUnapplied;
            }
            if (decision == PaymentApplicationDecision.Apply)
            {
                b.ConfirmedAt = now;
                reservation!.ReservationStatus = ReservationStatus.Reserved;
                store.Transition(b, BookingStatus.Confirmed, TransitionSource.SystemPayment, "ADVANCE_APPLIED", now, now);
                if (b.PromotionId.HasValue) await Require<IPromotionRedemptionService>().ConsumeAsync(b.Id, token);
                foreach (var other in competitors)
                {
                    // A stale PENDING is expired rather than rejected if its deadline already passed.
                    var expired = now >= other.ResponseDeadlineAt;
                    if (other.PromotionId.HasValue) await Require<IPromotionRedemptionService>().ReleaseAsync(other.Id,
                        expired ? PromotionReleaseReason.BookingExpired : PromotionReleaseReason.BookingRejected, token);
                    store.Transition(other, expired ? BookingStatus.Expired : BookingStatus.Rejected,
                        expired ? TransitionSource.SystemExpiry : TransitionSource.SystemPayment,
                        expired ? "RESPONSE_DEADLINE_PASSED" : "CONFLICTING_BOOKING_CONFIRMED", now, now);
                }
                store.Schedule(b.Id, "BOOKING_PICKUP_REMINDER", "pickup-reminder", BookingReminderPolicy.DueAt(b.ScheduledStartAt, TimeSpan.FromHours(1), now));
                store.Schedule(b.Id, "BOOKING_RETURN_REMINDER", "return-reminder", BookingReminderPolicy.DueAt(b.ScheduledEndAt, TimeSpan.FromHours(1), now));
                store.Schedule(b.Id, "BOOKING_START", "start", b.ScheduledStartAt);
                store.Schedule(b.Id, "BOOKING_END", "end", b.ScheduledEndAt);
                store.Schedule(b.Id, "BOOKING_BUFFER_RELEASE", "buffer-release", reservation.BlockedUntilAt);
            }
            var result = new PaymentApplicationDecisionDto(b.Id, e.TransactionId, decision, decision switch
            { PaymentApplicationDecision.Apply => null, PaymentApplicationDecision.ReconcileCancellation => "CANCELLATION_RECONCILIATION_REQUIRED", _ => "ADVANCE_NOT_APPLICABLE" });
            // Flush Booking state in the same transaction for the Payment reader; never commit separately.
            await db.SaveChangesAsync(token);
            var payment = Require<IPaymentBookingService>();
            await payment.ApplyBookingPaymentDecisionAsync(result, token);
            if (decision == PaymentApplicationDecision.Apply)
            {
                await db.SaveChangesAsync(token);
                var applied = await payment.GetPaymentSummaryAsync(b.Id, token);
                if (applied.BookingId != b.Id || applied.AppliedAdvanceAmount != b.AdvancePaymentAmount)
                    throw new BookingRequestException("ADVANCE_APPLICATION_NOT_PERSISTED", 503);
            }
            db.ProcessedEvents.Add(new ProcessedEvent { Consumer = "booking.advance", EventId = e.TransactionId, ProcessedAt = now });
            store.Event(b.Id, "BOOKING_PAYMENT_DECIDED", result, now);
            return result;
        }, ct);
    }
}
