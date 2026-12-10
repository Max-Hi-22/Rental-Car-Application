using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Booking.Infrastructure;

public sealed class BookingOccupancyReader(AppDbContext db, IServiceProvider services, IClock clock) : IBookingOccupancyReader
{
    private IVehicleBookingReader Vehicle => services.GetService<IVehicleBookingReader>()
        ?? throw new BookingRequestException("VEHICLE_SERVICE_UNAVAILABLE", 503);

    private async Task<List<OccupancyIntervalDto>> ReadAsync(Guid vehicleId, DateTimeOffset startAt,
        DateTimeOffset endAt, Guid? excludeBookingId, CancellationToken ct)
    {
        if (endAt <= startAt) throw new BookingRequestException("INVALID_RENTAL_PERIOD", 400);
        var vehicle = await Vehicle.GetVehicleBookingInfoAsync(vehicleId, ct);
        var rows = await (from r in db.Set<BookingReservation>().AsNoTracking()
                          join b in db.Set<RentalBooking>().AsNoTracking() on r.BookingId equals b.Id
                          where b.VehicleIdentityId == vehicle.VehicleIdentityId &&
                              (excludeBookingId == null || b.Id != excludeBookingId.Value) &&
                              r.ReservationStatus != ReservationStatus.Released && r.StartAt < endAt
                          select new { r.StartAt, r.BlockedUntilAt, r.ScheduledEndAt, b.BookingStatus,
                              SafeRelease = db.Set<BookingException>().Any(c => c.BookingId == b.Id && c.ExceptionStatus == BookingExceptionStatus.Open && c.IsBlocking &&
                                  db.Set<VehicleSafetyBlock>().Any(e => e.ExceptionId == c.Id && e.ReleasedAt != null) &&
                                  !db.Set<VehicleSafetyBlock>().Any(o => o.BookingId == b.Id && o.ReleasedAt == null)) }).ToListAsync(ct);
        var safetyCutoff = startAt < DateTimeOffset.MinValue + BookingRules.Buffer
            ? DateTimeOffset.MinValue : startAt - BookingRules.Buffer;
        var safety = await (from e in db.Set<VehicleSafetyBlock>().AsNoTracking()
                            join b in db.Set<RentalBooking>().AsNoTracking() on e.BookingId equals b.Id
                            where b.VehicleIdentityId == vehicle.VehicleIdentityId &&
                                (excludeBookingId == null || b.Id != excludeBookingId.Value) && e.BlockedFromAt < endAt &&
                                (e.KnownSafeAt == null || e.KnownSafeAt > safetyCutoff)
                            select new { e.BlockedFromAt, e.KnownSafeAt }).ToListAsync(ct);
        var now = clock.UtcNow;
        var intervals = new List<OccupancyIntervalDto>();
        foreach (var r in rows)
        {
            var until = !r.SafeRelease && r.ScheduledEndAt <= now &&
                r.BookingStatus is (BookingStatus.InProgress or BookingStatus.Confirmed or BookingStatus.Accepted)
                ? DateTimeOffset.MaxValue : r.BlockedUntilAt;
            if (BookingRules.Overlaps(startAt, endAt, r.StartAt, until))
                intervals.Add(new(r.StartAt, until, "RESERVED"));
        }
        foreach (var item in safety)
        {
            var until = SafetyBlockPolicy.EffectiveEnd(item.KnownSafeAt);
            if (BookingRules.Overlaps(startAt, endAt, item.BlockedFromAt, until))
                intervals.Add(new(item.BlockedFromAt, until, "SAFETY_BLOCK"));
        }
        var blocks = await Vehicle.GetUnavailablePeriodsAsync(vehicleId, startAt, endAt, ct);
        intervals.AddRange(blocks.Where(x => BookingRules.Overlaps(startAt, endAt, x.StartAt, x.EndAt))
            .Select(x => new OccupancyIntervalDto(x.StartAt, x.EndAt, "BLOCKED")));
        return intervals.OrderBy(x => x.StartAt).ThenBy(x => x.EndAt).ToList();
    }

    public async Task<OccupancyResultDto> CheckConflictAsync(Guid vehicleId, DateTimeOffset startAt,
        DateTimeOffset endAt, Guid? excludeBookingId, CancellationToken cancellationToken)
    {
        if (endAt <= startAt || endAt > DateTimeOffset.MaxValue - BookingRules.Buffer)
            throw new BookingRequestException("INVALID_RENTAL_PERIOD", 400);
        var intervals = await ReadAsync(vehicleId, startAt, BookingRules.BlockedUntil(endAt), excludeBookingId, cancellationToken);
        return intervals.Count == 0 ? new(true, null, null) :
            new(false, "VEHICLE_SCHEDULE_CONFLICT", intervals.Max(x => x.EndAt));
    }

    public async Task<IReadOnlyList<OccupancyIntervalDto>> GetBlockingIntervalsAsync(Guid vehicleId,
        DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken)
        => await ReadAsync(vehicleId, startAt, endAt, null, cancellationToken);

    public Task<bool> HasBookingHistoryAsync(Guid vehicleId, CancellationToken cancellationToken)
        => db.Set<RentalBooking>().AsNoTracking().AnyAsync(b => b.VehicleId == vehicleId, cancellationToken);

    public async Task<bool> HasOpenObligationsAsync(Guid vehicleId, CancellationToken cancellationToken)
    {
        var vehicle = await Vehicle.GetVehicleBookingInfoAsync(vehicleId, cancellationToken);
        return await HasObligationsAsync(db.Set<RentalBooking>().Where(x => x.VehicleIdentityId == vehicle.VehicleIdentityId), cancellationToken);
    }

    public Task<bool> HasAccountOpenObligationsAsync(Guid accountId, CancellationToken cancellationToken)
        => HasObligationsAsync(db.Set<RentalBooking>().Where(x => x.RenterId == accountId || x.OwnerId == accountId), cancellationToken);

    private async Task<bool> HasObligationsAsync(IQueryable<RentalBooking> query, CancellationToken ct)
    {
        var rows = await query.AsNoTracking().Select(x => new { x.Id, x.BookingStatus }).ToListAsync(ct);
        if (rows.Count == 0) return false;
        if (rows.Any(x => x.BookingStatus is not (BookingStatus.Completed or BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.Expired)))
            return true;

        // Check every unresolved exception (even a non-blocking one) and unreleased safety block.
        var ids = query.Select(x => x.Id);
        if (await db.Set<BookingException>().AsNoTracking().AnyAsync(x => ids.Contains(x.BookingId) &&
            x.ExceptionStatus != BookingExceptionStatus.Resolved && x.ExceptionStatus != BookingExceptionStatus.Dismissed, ct))
            return true;
        if (await db.Set<VehicleSafetyBlock>().AsNoTracking().AnyAsync(x => ids.Contains(x.BookingId) && x.ReleasedAt == null, ct))
            return true;

        // Account/Vehicle owns the enclosing transaction and its earlier locks.
        // Payment acquires payment locks in a deterministic order and does not query the gateway here.
        try
        {
            var payment = services.GetService<IPaymentBookingService>();
            if (payment is null) return true;
            foreach (var row in rows.OrderBy(x => x.Id.ToString("D"), StringComparer.Ordinal))
                if (await payment.HasOpenFinancialObligationsAsync(row.Id, ct)) return true;
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException && !ct.IsCancellationRequested)
        {
            services.GetService<ILogger<BookingOccupancyReader>>()?.LogWarning(
                "Financial obligation check unavailable ({ErrorType}); keeping the operation blocked.", ex.GetType().Name);
            return true;
        }
    }
}
