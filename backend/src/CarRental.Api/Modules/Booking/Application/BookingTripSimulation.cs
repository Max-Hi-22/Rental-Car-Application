using System.Text.Json;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Development;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Booking.Application;

public static class BookingTripSimulationPolicy
{
    public static bool Enabled(bool development, bool enabled, bool localPayment, string database) =>
        development && enabled && localPayment &&
        string.Equals(database, DemoDataSeeder.DatabaseName, StringComparison.OrdinalIgnoreCase);

    public static string? Action(RentalBooking b, Guid actor, bool blocking, bool simulatedAdvance) =>
        actor == Guid.Empty || actor != b.RenterId || (blocking && !(b.TripFlowVersion >= 2 && b.BookingStatus == BookingStatus.InProgress)) || !simulatedAdvance || b.ConfirmedAt is null
            ? null : b.BookingStatus switch
            {
                BookingStatus.Confirmed when b.StartedAt is null && (b.TripFlowVersion < 2 || b.PickupReadyAt is null) => "DEMO_START_TRIP",
                BookingStatus.InProgress when b.StartedAt.HasValue && b.CompletedAt is null && (b.TripFlowVersion < 2 || b.ReturnReadyAt is null) => "DEMO_COMPLETE_TRIP",
                _ => null
            };
}

// This is NOT a customer lifecycle command. Only the isolated local demo can use it.
public sealed class BookingTripSimulation(AppDbContext db, IWebHostEnvironment environment,
    IConfiguration configuration, BookingLifecycleStore store, BookingScheduledLifecycle lifecycle,
    IUnitOfWork uow, IClock clock, IServiceProvider services)
{
    public bool Enabled => db.Database.IsRelational() && BookingTripSimulationPolicy.Enabled(environment.IsDevelopment(),
        configuration.GetValue<bool>("Demo:EnableTripSimulation"),
        configuration.GetValue<bool>("VnPay:EnableLocalSimulation"),
        db.Database.GetDbConnection().Database);

    private async Task<bool> HasProofAsync(RentalBooking b, CancellationToken ct) =>
        services.GetService<IDevelopmentPaymentProof>() is { } proof &&
        await proof.HasAppliedSimulatedAdvanceAsync(b.Id, b.AdvancePaymentAmount, ct);

    public async Task<string?> AvailableActionAsync(RentalBooking b, Guid actor, bool blocking, CancellationToken ct)
    {
        if (!Enabled || BookingTripSimulationPolicy.Action(b, actor, blocking, true) is null) return null;
        return BookingTripSimulationPolicy.Action(b, actor, blocking, await HasProofAsync(b, ct));
    }

    public async Task RunAsync(Guid bookingId, Guid actor, bool start, CancellationToken ct)
    {
        if (!Enabled) throw new BookingRequestException("DEMO_TRIP_DISABLED", 404);
        var candidate = await store.FindAsync(bookingId, ct);
        if (actor == Guid.Empty || candidate.RenterId != actor)
            throw new BookingRequestException("BOOKING_NOT_FOUND", 404);
        await uow.ExecuteAsync(async token =>
        {
            await store.LockVehicleAsync(candidate, token);
            await store.LockIdsAsync("booking", [candidate.Id], token);
            var b = await store.LoadAsync(candidate, token);
            await store.LockIdsAsync("payment", [b.Id], token);
            var blocking = await store.BlockedAsync(b.Id, token) ||
                await db.Set<VehicleSafetyBlock>().AnyAsync(x => x.BookingId == b.Id && x.ReleasedAt == null, token);
            BookingRequestException Reject(string reason)
            {
                services.GetRequiredService<ILogger<BookingTripSimulation>>().LogWarning(
                    "[MRcar Skip] Booking {BookingId}, version {Version}, start={Start}: {Reason}",
                    b.Id, b.TripFlowVersion, start, reason);
                return new BookingRequestException(reason == "ANOTHER_TRIP_IN_PROGRESS" ? reason : "DEMO_TRIP_NOT_ELIGIBLE", 409);
            }
            var expected = start ? "DEMO_START_TRIP" : "DEMO_COMPLETE_TRIP";
            if (BookingTripSimulationPolicy.Action(b, actor, blocking, await HasProofAsync(b, token)) != expected)
                throw Reject(blocking ? "BLOCKING_EXCEPTION_OR_SAFETY_BLOCK" : "ACTION_OR_SIMULATED_ADVANCE_PROOF_INVALID");
            var payment = services.GetService<IPaymentBookingService>() ?? throw new BookingRequestException("DEPENDENCY_UNAVAILABLE", 503);
            var summary = await payment.GetPaymentSummaryAsync(b.Id, token);
            if (summary.BookingId != b.Id || summary.AppliedAdvanceAmount != b.AdvancePaymentAmount)
                throw Reject("ADVANCE_AMOUNT_MISMATCH");
            if (summary.HasUnresolvedTransactions) throw Reject("UNRESOLVED_PAYMENT_TRANSACTIONS");
            if (b.TripFlowVersion < 2 ? summary.AppliedRemainingAmount != 0 :
                start ? summary.AppliedRemainingAmount != 0 : !TripReturnPolicy.FullyPaid(b, summary))
                throw Reject("REMAINING_PAYMENT_STATE_MISMATCH");
            if ((await store.ReservationAsync(b.Id, token))?.ReservationStatus != ReservationStatus.Reserved)
                throw Reject("RESERVATION_NOT_RESERVED");
            // V2 Skip 1 only opens the simulated pickup payment, never starts a trip.
            // Never open pickup payment while the same physical vehicle has an active trip.
            // The lifecycle worker also rechecks before actual start.
            var preparePickup = start && b.TripFlowVersion >= 2;
            if (start && await store.HasOtherActiveTripAsync(b, token))
                throw Reject("ANOTHER_TRIP_IN_PROGRESS");
            var now = clock.UtcNow;
            if ((!start && b.StartedAt > now) || (start && (b.ConfirmedAt > now || now >= b.ScheduledEndAt)))
                throw Reject("TRIP_TIME_NOT_ELIGIBLE");
            var changed = preparePickup ? TripReturnPolicy.TryPrepareDemoPickup(b, now)
                : start ? await lifecycle.TryStartAsync(b, now, true, actor, token)
                : await lifecycle.TryCompleteAsync(b, now, true, actor, token);
            if (!changed) throw Reject("LIFECYCLE_REJECTED (see MRcar Pickup log)");
            if (start && b.TripFlowVersion >= 2 && b.BookingStatus == BookingStatus.Confirmed)
            {
                // Only move the execution job, never the quote or reservation times.
                var job = await db.ScheduledJobs.SingleAsync(x => x.EntityId == b.Id && x.JobType == "BOOKING_START", token);
                if (job.Status == "PENDING") { job.DueAt = now; job.NextAttemptAt = null; }
            }
            // Keep quote, booked time interval and buffer untouched. Only simulated actual times use now.
            // Normal worker sees the new state and safely finishes/skips its stale start/end jobs.
            db.AuditLogs.Add(new AuditLog { ActorId = actor, Module = "Booking", Action = expected,
                EntityType = "RentalBooking", EntityId = b.Id, ReasonCode = "DEVELOPMENT_TRIP_SIMULATION",
                MetadataJson = JsonSerializer.Serialize(new { b.ScheduledStartAt, b.ScheduledEndAt, b.StateVersion }),
                OccurredAt = now, RecordedAt = now });
            return true;
        }, ct);
    }
}
