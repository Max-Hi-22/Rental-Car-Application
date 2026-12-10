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
        actor == Guid.Empty || actor != b.RenterId || blocking || !simulatedAdvance || b.ConfirmedAt is null
            ? null : b.BookingStatus switch
            {
                BookingStatus.Confirmed when b.StartedAt is null => "DEMO_START_TRIP",
                BookingStatus.InProgress when b.StartedAt.HasValue && b.CompletedAt is null => "DEMO_COMPLETE_TRIP",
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
            var expected = start ? "DEMO_START_TRIP" : "DEMO_COMPLETE_TRIP";
            if (BookingTripSimulationPolicy.Action(b, actor, blocking, await HasProofAsync(b, token)) != expected)
                throw new BookingRequestException("DEMO_TRIP_NOT_ELIGIBLE", 409);
            var payment = services.GetService<IPaymentBookingService>() ?? throw new BookingRequestException("DEPENDENCY_UNAVAILABLE", 503);
            var summary = await payment.GetPaymentSummaryAsync(b.Id, token);
            if (summary.BookingId != b.Id || summary.AppliedAdvanceAmount != b.AdvancePaymentAmount ||
                summary.HasUnresolvedTransactions || summary.AppliedRemainingAmount != 0 ||
                (await store.ReservationAsync(b.Id, token))?.ReservationStatus != ReservationStatus.Reserved)
                throw new BookingRequestException("DEMO_TRIP_NOT_ELIGIBLE", 409);
            // Do not start a simulated trip while another trip of this vehicle is actually ongoing.
            if (start && await db.Set<RentalBooking>().AnyAsync(x => x.Id != b.Id &&
                x.VehicleIdentityId == b.VehicleIdentityId && x.BookingStatus == BookingStatus.InProgress, token))
                throw new BookingRequestException("DEMO_TRIP_NOT_ELIGIBLE", 409);
            var now = clock.UtcNow;
            if ((!start && b.StartedAt > now) || (start && (b.ConfirmedAt > now || now >= b.ScheduledEndAt)))
                throw new BookingRequestException("DEMO_TRIP_NOT_ELIGIBLE", 409);
            var changed = start ? await lifecycle.TryStartAsync(b, now, true, actor, token)
                : await lifecycle.TryCompleteAsync(b, now, true, actor, token);
            if (!changed) throw new BookingRequestException("DEMO_TRIP_NOT_ELIGIBLE", 409);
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
