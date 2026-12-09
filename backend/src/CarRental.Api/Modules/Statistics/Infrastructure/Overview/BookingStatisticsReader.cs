
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Statistics.Infrastructure.Overview;

public sealed class BookingStatisticsReader(AppDbContext db)
{
    public async Task<int> GetBookingRequestCountAsync(
        StatisticsFilterDto filter,
        StatisticsScopeDto scope,
        CancellationToken cancellationToken)
    {
        var vietnamTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

        var fromUtc = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(
                filter.FromDate.ToDateTime(TimeOnly.MinValue),
                vietnamTimeZone),
            TimeSpan.Zero);

        var toExclusiveUtc = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(
                filter.ToDate.AddDays(1).ToDateTime(TimeOnly.MinValue),
                vietnamTimeZone),
            TimeSpan.Zero);

        var query = db.Set<RentalBooking>()
            .AsNoTracking()
            .Where(b =>
                b.CreatedAt >= fromUtc &&
                b.CreatedAt < toExclusiveUtc);

        if (!scope.IsAdmin)
        {
            if (scope.OwnerId is null)
                throw new InvalidOperationException(
                    "Vehicle Owner scope is required.");

            query = query.Where(b => b.OwnerId == scope.OwnerId);
        }
        else if (filter.OwnerId.HasValue)
        {
            query = query.Where(b => b.OwnerId == filter.OwnerId.Value);
        }

        if (filter.VehicleId.HasValue)
        {
            query = query.Where(b =>
                b.VehicleId == filter.VehicleId.Value);
        }

        return await query.CountAsync(cancellationToken);
    }


    public async Task<int> GetConfirmedBookingCountAsync(
        StatisticsFilterDto filter,
        StatisticsScopeDto scope,
        CancellationToken cancellationToken)
    {
        var vietnamTimeZone =
            TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

        var fromUtc = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(
                filter.FromDate.ToDateTime(TimeOnly.MinValue),
                vietnamTimeZone),
            TimeSpan.Zero);

        var toExclusiveUtc = new DateTimeOffset(
            TimeZoneInfo.ConvertTimeToUtc(
                filter.ToDate.AddDays(1).ToDateTime(TimeOnly.MinValue),
                vietnamTimeZone),
            TimeSpan.Zero);

        var query = db.Set<BookingStatusHistory>()
            .AsNoTracking()
            .Where(h =>
                h.NewStatus == BookingStatus.Confirmed &&
                h.EffectiveAt >= fromUtc &&
                h.EffectiveAt < toExclusiveUtc);

        query = query.Where(h =>
            db.Set<RentalBooking>().Any(b =>
                b.Id == h.BookingId &&
                (scope.IsAdmin
                    ? (!filter.OwnerId.HasValue ||
                       b.OwnerId == filter.OwnerId.Value)
                    : b.OwnerId == scope.OwnerId) &&
                (!filter.VehicleId.HasValue ||
                 b.VehicleId == filter.VehicleId.Value)));

        query = query.Where(h =>
            !db.Set<BookingStatusHistory>().Any(previous =>
                previous.BookingId == h.BookingId &&
                previous.NewStatus == BookingStatus.Confirmed &&
                previous.StateVersion < h.StateVersion));

        return await query
            .Select(h => h.BookingId)
            .Distinct()
            .CountAsync(cancellationToken);
    }

}
