using System.Text.Json;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Booking.Application;
public sealed class BookingLifecycleStore(AppDbContext db, ISharedLock locks, IVehicleScheduleLock vehicleLock)
{
    public Task<RentalBooking> FindAsync(Guid id, CancellationToken ct) => FindCore(id, ct);
    private async Task<RentalBooking> FindCore(Guid id, CancellationToken ct) =>
        await db.Set<RentalBooking>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
        ?? throw new BookingRequestException("BOOKING_NOT_FOUND", 404);
    public async Task LockVehicleAsync(RentalBooking candidate, CancellationToken ct)
    {
        foreach (var account in new[] { candidate.RenterId, candidate.OwnerId }.Distinct().OrderBy(x => x.ToString("D"), StringComparer.Ordinal))
            await locks.AcquireAsync($"account:{account:D}", ct);
        await vehicleLock.AcquireAsync(candidate.VehicleIdentityId, ct);
    }
    public async Task LockIdsAsync(string kind, IEnumerable<Guid> ids, CancellationToken ct)
    {
        foreach (var id in ids.Distinct().OrderBy(x => x.ToString("D"), StringComparer.Ordinal))
            await locks.AcquireAsync($"{kind}:{id:D}", ct);
    }
    public async Task<RentalBooking> LoadAsync(RentalBooking candidate, CancellationToken ct)
    {
        var b = await db.Set<RentalBooking>().SingleAsync(x => x.Id == candidate.Id, ct);
        if (b.VehicleIdentityId != candidate.VehicleIdentityId || b.RenterId != candidate.RenterId || b.OwnerId != candidate.OwnerId)
            throw new BookingRequestException("BOOKING_CHANGED", 409);
        return b;
    }
    public Task<bool> BlockedAsync(Guid id, CancellationToken ct) => db.Set<BookingException>().AnyAsync(x => x.BookingId == id && x.ExceptionStatus == BookingExceptionStatus.Open && x.IsBlocking, ct);
    public Task<BookingReservation?> ReservationAsync(Guid id, CancellationToken ct) => db.Set<BookingReservation>().SingleOrDefaultAsync(x => x.BookingId == id, ct);
    public static void Release(BookingReservation? r, DateTimeOffset now)
    {
        if (r is null || r.ReservationStatus == ReservationStatus.Released) return;
        r.ReservationStatus = ReservationStatus.Released; r.ReleasedAt = now;
    }
    public void Event(Guid id, string type, object payload, DateTimeOffset now) => db.OutboxMessages.Add(new OutboxMessage
    { AggregateId = id, EventType = type, SchemaVersion = 1, OccurredAt = now, NextAttemptAt = now, PayloadJson = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web)) });
    public void Transition(RentalBooking b, BookingStatus next, TransitionSource source, string code, DateTimeOffset effective, DateTimeOffset now, Guid? actor = null, string? reason = null)
    {
        var prior = b.BookingStatus;
        if (!BookingRules.CanTransition(prior, next, source)) throw new BookingRequestException("BOOKING_STATE_CONFLICT", 409);
        b.BookingStatus = next; b.TransitionSource = source; b.StateVersion = checked(b.StateVersion + 1);
        db.Set<BookingStatusHistory>().Add(new BookingStatusHistory { Id = Guid.NewGuid(), BookingId = b.Id, PreviousStatus = prior, NewStatus = next, TransitionSource = source, ActorId = actor, ReasonCode = code, Reason = reason, EffectiveAt = effective, RecordedAt = now, StateVersion = b.StateVersion });
        Event(b.Id, "BOOKING_STATUS_CHANGED", new { bookingId = b.Id, previousStatus = prior, newStatus = next, version = b.StateVersion, reasonCode = code }, now);
    }
    public void Schedule(Guid id, string type, string suffix, DateTimeOffset due) => db.ScheduledJobs.Add(new ScheduledJob { JobType = type, EntityId = id, JobKey = $"booking:{suffix}:{id:D}", DueAt = due, Status = "PENDING" });
    public async Task OpenSystemCaseAsync(RentalBooking b, ExceptionType type, string reason, DateTimeOffset now, CancellationToken ct)
    {
        if (await db.Set<BookingException>().AnyAsync(x => x.BookingId == b.Id && x.ExceptionStatus == BookingExceptionStatus.Open, ct)) return;
        var id = Guid.NewGuid();
        db.Set<BookingException>().Add(new BookingException { Id = id, BookingId = b.Id, ExceptionType = type, ExceptionStatus = BookingExceptionStatus.Open, IsBlocking = true, OpenedAt = now });
        db.Set<BookingExceptionReport>().Add(new BookingExceptionReport { Id = Guid.NewGuid(), ExceptionId = id, ExceptionType = type, Reason = reason, CreatedAt = now });
        Event(b.Id, "BOOKING_EXCEPTION_CHANGED", new { bookingId = b.Id, exceptionId = id, isBlocking = true, resolution = (string?)null, version = b.StateVersion }, now);
    }
}
