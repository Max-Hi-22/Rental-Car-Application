using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Booking.Application;
public sealed class BookingScheduledLifecycle(AppDbContext db, IServiceProvider services, BookingLifecycleStore store, IUnitOfWork uow, IClock clock)
{
    public static readonly string[] JobTypes = ["BOOKING_PENDING_EXPIRY", "BOOKING_HOLD_EXPIRY", "BOOKING_START", "BOOKING_END", "BOOKING_BUFFER_RELEASE", "BOOKING_RESPONSE_REMINDER", "BOOKING_PAYMENT_REMINDER", "BOOKING_PICKUP_REMINDER", "BOOKING_RETURN_REMINDER"];
    private T Require<T>() where T : class => services.GetService<T>() ?? throw new BookingRequestException("DEPENDENCY_UNAVAILABLE", 503);
    // Explicit opt-in worker claims rowversion leases, and this method rechecks the lease under vehicle/booking locks.
    public async Task ProcessAsync(Guid jobId, DateTimeOffset lease, CancellationToken ct)
    {
        var jobInfo = await db.ScheduledJobs.AsNoTracking().SingleAsync(x => x.Id == jobId, ct);
        var candidate = await store.FindAsync(jobInfo.EntityId, ct);
        var definitiveUnpaid = false;
        if (jobInfo.JobType == "BOOKING_HOLD_EXPIRY" && candidate.BookingStatus == BookingStatus.Accepted && candidate.HoldExpiresAt is { } hold &&
            clock.UtcNow >= hold && clock.UtcNow < BookingRules.ReconciliationDeadline(hold, candidate.ScheduledStartAt))
        {
            // Gateway querying is outside all SQL locks and transactions.
            // VERIFIED_SUCCESS must be delivered by Payment via the durable verified-event path;
            // this DTO alone cannot confirm a booking. UNKNOWN waits until the bounded grace limit.
            var reconcile = await Require<IPaymentBookingService>().ReconcileAdvanceAsync(candidate.Id, ct);
            definitiveUnpaid = BookingLifecyclePolicy.IsDefinitivelyUnpaid(reconcile);
        }
        // Reconciliation might have applied a callback using this same scoped context; drop stale tracked rows.
        db.ChangeTracker.Clear();
        await uow.ExecuteAsync(async token =>
        {
            await store.LockVehicleAsync(candidate, token);
            await store.LockIdsAsync("booking", [candidate.Id], token);
            var b = await store.LoadAsync(candidate, token);
            var job = await db.ScheduledJobs.SingleAsync(x => x.Id == jobId, token);
            if (job.Status != "RUNNING" || job.LeasedUntil != lease || clock.UtcNow >= lease) return false;
            var now = clock.UtcNow;
            var done = false;
            switch (job.JobType)
            {
                case "BOOKING_PENDING_EXPIRY":
                case "BOOKING_HOLD_EXPIRY":
                    var expected = job.JobType == "BOOKING_PENDING_EXPIRY" ? BookingStatus.Pending : BookingStatus.Accepted;
                    if (b.BookingStatus != expected) { done = true; break; }
                    if (b.PromotionId.HasValue) await store.LockIdsAsync("promotion", [b.PromotionId.Value], token);
                    await store.LockIdsAsync("payment", [b.Id], token);
                    now = clock.UtcNow;
                    if (BookingLifecyclePolicy.HasReachedExpiry(b, now, definitiveUnpaid))
                    {
                        if (b.BookingStatus == BookingStatus.Accepted && definitiveUnpaid)
                        {
                            // Payment summary must still agree; unknown result cannot expire early.
                            var summary = await Require<IPaymentBookingService>().GetPaymentSummaryAsync(b.Id, token);
                            if (summary.BookingId != b.Id || summary.HasUnresolvedTransactions || summary.AppliedAdvanceAmount != 0)
                                definitiveUnpaid = false;
                        }
                        if (!BookingLifecyclePolicy.HasReachedExpiry(b, now, definitiveUnpaid)) break;
                        if (await store.BlockedAsync(b.Id, token)) break; // Preserve explicit safety blocks for Admin.
                        BookingLifecycleStore.Release(await store.ReservationAsync(b.Id, token), now);
                        if (b.PromotionId.HasValue) await Require<IPromotionRedemptionService>().ReleaseAsync(b.Id, PromotionReleaseReason.BookingExpired, token);
                        store.Transition(b, BookingStatus.Expired, TransitionSource.SystemExpiry, expected == BookingStatus.Pending ? "RESPONSE_DEADLINE_PASSED" : "HOLD_EXPIRED", now, now);
                        done = true;
                    }
                    break;
                case "BOOKING_RESPONSE_REMINDER":
                case "BOOKING_PAYMENT_REMINDER":
                case "BOOKING_PICKUP_REMINDER":
                case "BOOKING_RETURN_REMINDER":
                    if (BookingReminderPolicy.ShouldNotify(job.JobType, b, now))
                        store.Event(b.Id, job.JobType, new { bookingId = b.Id }, now);
                    done = true;
                    break;
                case "BOOKING_START":
                    if (b.BookingStatus != BookingStatus.Confirmed) { done = true; break; }
                    var demoPickup = b.TripFlowVersion >= 2 && now < b.ScheduledStartAt && b.PickupReadyAt is { } pickup && pickup < b.ScheduledStartAt &&
                        services.GetService<BookingTripSimulation>()?.Enabled == true;
                    if (demoPickup) await store.LockIdsAsync("payment", [b.Id], token);
                    await TryStartAsync(b, now, demoPickup, null, token);
                    done = b.BookingStatus == BookingStatus.InProgress;
                    break;
                case "BOOKING_END":
                    if (b.BookingStatus == BookingStatus.Confirmed) break; // Start must be processed first.
                    if (b.BookingStatus != BookingStatus.InProgress) { done = true; break; }
                    done = await TryCompleteAsync(b, now, false, null, token);
                    break;
                case "BOOKING_BUFFER_RELEASE":
                    if (b.BookingStatus is BookingStatus.Cancelled or BookingStatus.Expired or BookingStatus.Rejected) { done = true; break; }
                    if (b.BookingStatus != BookingStatus.Completed) break;
                    if (await db.Set<VehicleSafetyBlock>().AnyAsync(x => x.BookingId == b.Id && x.ReleasedAt == null, token)) break;
                    var reservation = await store.ReservationAsync(b.Id, token);
                    if (reservation is not null && now < reservation.BlockedUntilAt) break;
                    BookingLifecycleStore.Release(reservation, now); done = true;
                    break;
                default: throw new InvalidOperationException("Unexpected Booking job type.");
            }
            job.Status = done ? "DONE" : "PENDING"; job.LeasedUntil = null;
            job.NextAttemptAt = done ? null : now.AddSeconds(b.TripFlowVersion >= 2 && job.JobType == "BOOKING_START" ? 2 : 30); job.LastError = null;
            return true;
        }, ct);
    }

    internal async Task<bool> TryStartAsync(RentalBooking b, DateTimeOffset now, bool simulation, Guid? actor, CancellationToken token)
    {
        bool Reject(string reason)
        {
            if (simulation) services.GetRequiredService<ILogger<BookingScheduledLifecycle>>().LogWarning(
                "[MRcar Pickup] Booking {BookingId}: {Reason}", b.Id, reason);
            return false;
        }
        if (b.BookingStatus != BookingStatus.Confirmed || (!simulation && now < b.ScheduledStartAt) ||
            await store.BlockedAsync(b.Id, token)) return Reject("BOOKING_STATE_TIME_OR_BLOCKING_EXCEPTION");
        if (!simulation) await store.LockIdsAsync("payment", [b.Id], token);
        if (b.TripFlowVersion >= 2 && now >= b.ScheduledEndAt)
        {
            if (!simulation) await store.OpenSystemCaseAsync(b, ExceptionType.EligibilityFailed,
                "Pickup was not completed before the rental ended; Admin verification required.", now, token);
            return Reject("RENTAL_PERIOD_ENDED");
        }
        // An early demo pickup is only a readiness marker. Do not run the actual start
        // checks until its balance has been verified; never bypass them after payment.
        if (simulation && b.TripFlowVersion >= 2 && b.PickupReadyAt.HasValue)
        {
            var summary = await Require<IPaymentBookingService>().GetPaymentSummaryAsync(b.Id, token);
            if (summary.HasUnresolvedTransactions || !TripReturnPolicy.FullyPaid(b, summary)) return false;
        }
        // Even an early development pickup must not overlap another actual trip.
        if (b.TripFlowVersion >= 2 && await store.HasOtherActiveTripAsync(b, token)) return Reject("ANOTHER_TRIP_IN_PROGRESS");
        PaymentSummaryDto? verified = null;
        try
        {
            var payment = await Require<IPaymentBookingService>().GetPaymentSummaryAsync(b.Id, token);
            verified = payment;
            var vehicle = Require<IVehicleBookingReader>();
            var info = await vehicle.GetVehicleBookingInfoAsync(b.VehicleId, token);
            var accounts = Require<IAccountEligibilityService>();
            string? participantFailure = payment.BookingId != b.Id || payment.AppliedAdvanceAmount != b.AdvancePaymentAmount ? "ADVANCE_AMOUNT_MISMATCH" :
                info.VehicleIdentityId != b.VehicleIdentityId || info.OwnerId != b.OwnerId ? "VEHICLE_OR_OWNER_CHANGED" :
                !(await accounts.GetOwnerEligibilityAsync(b.OwnerId, token)).IsEligible ? "OWNER_NOT_ELIGIBLE" :
                !(await accounts.GetRentalEligibilityAsync(b.RenterId, WireEnum<VehicleType>.Format(info.VehicleType), b.ScheduledEndAt, token)).IsEligible ? "RENTER_NOT_ELIGIBLE" : null;
            if (participantFailure is not null)
            {
                if (!simulation) await store.OpenSystemCaseAsync(b, ExceptionType.EligibilityFailed, "Automatic start blocked: advance or participant eligibility failed.", now, token);
                return Reject(participantFailure);
            }
            var vehicleEligibility = await vehicle.CheckVehicleEligibilityAsync(b.VehicleId, b.ScheduledStartAt, b.ScheduledEndAt, true, token);
            string? vehicleFailure = !vehicleEligibility.IsEligible ? vehicleEligibility.ReasonCode ?? "VEHICLE_NOT_ELIGIBLE" :
                !(await Require<IBookingOccupancyReader>().CheckConflictAsync(b.VehicleId, b.ScheduledStartAt, b.ScheduledEndAt, b.Id, token)).IsAvailable ? "VEHICLE_SCHEDULE_CONFLICT" :
                (await store.ReservationAsync(b.Id, token))?.ReservationStatus != ReservationStatus.Reserved ? "RESERVATION_NOT_RESERVED" : null;
            if (vehicleFailure is not null)
            {
                if (!simulation) await store.OpenSystemCaseAsync(b, ExceptionType.VehicleUnavailable, "Automatic start blocked: vehicle or reservation unavailable.", now, token);
                return Reject(vehicleFailure);
            }
        }
        catch (Exception ex) when (!token.IsCancellationRequested &&
            (ex is BusinessException or HttpRequestException or TimeoutException or OperationCanceledException))
        {
            if (!simulation) await store.OpenSystemCaseAsync(b, ExceptionType.EligibilityFailed,
                "Automatic start blocked: eligibility could not be verified.", now, token);
            return Reject(ex is BusinessException business ? business.Code : ex.GetType().Name);
        }
        if (b.TripFlowVersion >= 2)
        {
            var wasReady = b.PickupReadyAt.HasValue;
            b.PickupReadyAt ??= now;
            if (verified is null || verified.HasUnresolvedTransactions || !TripReturnPolicy.FullyPaid(b, verified))
                return simulation && !wasReady; // persist the first Skip without starting the trip
        }
        var effective = simulation || b.TripFlowVersion >= 2 ? now : b.ScheduledStartAt;
        b.StartedAt = effective;
        store.Transition(b, BookingStatus.InProgress, TransitionSource.SystemSchedule,
            simulation ? "DEMO_SCHEDULED_START" : "SCHEDULED_START", effective, now, actor);
        return true;
    }

    internal async Task<bool> TryCompleteAsync(RentalBooking b, DateTimeOffset now, bool simulation, Guid? actor, CancellationToken token)
    {
        if (b.BookingStatus != BookingStatus.InProgress || (!simulation && now < b.ScheduledEndAt)) return false;
        if (b.TripFlowVersion >= 2)
        {
            b.ReturnReadyAt ??= now;
            return true; // only Owner may confirm the returned vehicle
        }
        if (await store.BlockedAsync(b.Id, token)) return false;
        var effective = simulation ? now : b.ScheduledEndAt;
        b.CompletedAt = effective;
        store.Transition(b, BookingStatus.Completed, TransitionSource.SystemSchedule,
            simulation ? "DEMO_SCHEDULED_END" : "SCHEDULED_END", effective, now, actor);
        store.Event(b.Id, "TRIP_COMPLETED", new { bookingId = b.Id, completedAt = b.CompletedAt,
            transitionSource = TransitionSource.SystemSchedule, version = b.StateVersion }, now);
        return true;
    }
}
