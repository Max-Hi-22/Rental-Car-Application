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
                              r.ReservationStatus != ReservationStatus.Released && r.StartAt < endAt &&
                              (r.BlockedUntilAt > startAt || b.BookingStatus == BookingStatus.InProgress || b.BookingStatus == BookingStatus.Confirmed || b.BookingStatus == BookingStatus.Accepted || db.Set<BookingException>().Any(e => e.BookingId == b.Id && e.ExceptionStatus == BookingExceptionStatus.Open && e.IsBlocking))
                          select new { r.StartAt, r.BlockedUntilAt, r.ScheduledEndAt, b.BookingStatus, Blocking = db.Set<BookingException>().Any(e => e.BookingId == b.Id && e.ExceptionStatus == BookingExceptionStatus.Open && e.IsBlocking) }).ToListAsync(ct);
        var openCases = await (from e in db.Set<BookingException>().AsNoTracking()
                               join b in db.Set<RentalBooking>().AsNoTracking() on e.BookingId equals b.Id
                               where b.VehicleIdentityId == vehicle.VehicleIdentityId && (excludeBookingId == null || b.Id != excludeBookingId.Value)
                                  && e.ExceptionStatus == BookingExceptionStatus.Open && e.IsBlocking
                               select new { b.ScheduledStartAt, e.OpenedAt }).ToListAsync(ct);
        var now = clock.UtcNow;
        var intervals = new List<OccupancyIntervalDto>();
        foreach (var r in rows)
        {
            // Never infer safe return/expiry solely from a timestamp. Later lifecycle/exception handlers release the block.
            var until = r.Blocking || (r.ScheduledEndAt <= now && r.BookingStatus is BookingStatus.InProgress or BookingStatus.Confirmed or BookingStatus.Accepted)
                ? DateTimeOffset.MaxValue : r.BlockedUntilAt;
            if (BookingRules.Overlaps(startAt, endAt, r.StartAt, until))
                intervals.Add(new(r.StartAt, until, "RESERVED"));
        }
        foreach (var item in openCases)
        {
            var start = item.OpenedAt < item.ScheduledStartAt ? item.OpenedAt : item.ScheduledStartAt;
            if (BookingRules.Overlaps(startAt, endAt, start, DateTimeOffset.MaxValue))
                intervals.Add(new(start, DateTimeOffset.MaxValue, "SAFETY_BLOCK"));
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
            new(false, "VEHICLE_UNAVAILABLE", intervals.Max(x => x.EndAt));
    }

    public async Task<IReadOnlyList<OccupancyIntervalDto>> GetBlockingIntervalsAsync(Guid vehicleId,
        DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken)
        => await ReadAsync(vehicleId, startAt, endAt, null, cancellationToken);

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
        if (rows.Any(x => x.BookingStatus is BookingStatus.Pending or BookingStatus.Accepted or BookingStatus.Confirmed or BookingStatus.InProgress)) return true;
        if (rows.Count == 0) return false;
        // Until exception and settlement readers are integrated, fail closed for historical financial obligations.
        return true;
    }
}
