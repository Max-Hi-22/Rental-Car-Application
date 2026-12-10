using System.Text.Json;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Statistics.Infrastructure.Overview;

// Read-only historical owner scope; never scope by current listing ownership.
public sealed class BookingStatisticsReader(AppDbContext db)
{
    public async Task<BookingStatisticsData> ReadAsync(StatisticsFilterDto filter, StatisticsScopeDto scope, DateTimeOffset asOf, CancellationToken ct)
    {
        BookingStatisticsAggregation.Validate(filter, scope);
        var from = BookingStatisticsAggregation.Midnight(filter.FromDate);
        var end = BookingStatisticsAggregation.Midnight(filter.ToDate.AddDays(1));
        var bookings = db.Set<RentalBooking>().AsNoTracking();
        if (!scope.IsAdmin) bookings = bookings.Where(b => b.OwnerId == scope.ActorId);
        else if (filter.OwnerId is Guid owner) bookings = bookings.Where(b => b.OwnerId == owner);
        if (filter.VehicleId is Guid vehicle) bookings = bookings.Where(b => b.VehicleId == vehicle);
        var history = db.Set<BookingStatusHistory>().AsNoTracking();
        var cancellation = db.Set<BookingCancellation>().AsNoTracking();
        var relevant = bookings.Where(b => (b.CreatedAt >= from && b.CreatedAt < end && b.CreatedAt <= asOf)
            || (b.CompletedAt >= from && b.CompletedAt < end && b.CompletedAt <= asOf)
            || (b.ConfirmedAt >= from && b.ConfirmedAt < end && b.ConfirmedAt <= asOf)
            || (b.CancelledAt >= from && b.CancelledAt < end && b.CancelledAt <= asOf)
            || history.Any(h => h.BookingId == b.Id && h.EffectiveAt >= from && h.EffectiveAt < end && h.EffectiveAt <= asOf)
            || cancellation.Any(c => c.BookingId == b.Id && c.CancelledAt >= from && c.CancelledAt < end && c.CancelledAt <= asOf));
        var rows = await relevant.Select(b => new BookingStatisticRow(b.Id, b.VehicleId, b.VehicleSnapshotJson,
            b.CreatedAt, b.BookingStatus, b.BaseRentalFee, b.TotalRentalFee, b.StateVersion,
            history.Count(h => h.BookingId == b.Id && h.RecordedAt <= asOf))).ToListAsync(ct);
        // First historical occurrence is selected before applying the report date range.
        var events = await history.Where(h => h.RecordedAt <= asOf && h.EffectiveAt >= from && h.EffectiveAt < end && h.EffectiveAt <= asOf
            && bookings.Any(b => b.Id == h.BookingId)
            && (h.NewStatus == BookingStatus.Confirmed || h.NewStatus == BookingStatus.Completed || h.NewStatus == BookingStatus.Cancelled || h.NewStatus == BookingStatus.Rejected || h.NewStatus == BookingStatus.Expired)
            && (h.NewStatus == BookingStatus.Cancelled || !history.Any(p => p.BookingId == h.BookingId && p.NewStatus == h.NewStatus && p.StateVersion < h.StateVersion)))
            .Select(h => new BookingStatisticEvent(h.BookingId, h.NewStatus, h.EffectiveAt)).ToListAsync(ct);
        var cancellations = await cancellation.Where(c => c.CancelledAt >= from && c.CancelledAt < end && c.CancelledAt <= asOf
            && bookings.Any(b => b.Id == c.BookingId))
            .Select(c => new BookingStatisticCancellation(c.BookingId, c.CancellationReasonCode, c.CancelledAt)).ToListAsync(ct);
        return new(rows, events, cancellations);
    }
}

public sealed record BookingStatisticRow(Guid Id, Guid VehicleId, string Snapshot, DateTimeOffset CreatedAt,
    BookingStatus Status, long Gross, long Net, int StateVersion, int HistoryCount);
public sealed record BookingStatisticEvent(Guid BookingId, BookingStatus Status, DateTimeOffset At);
public sealed record BookingStatisticCancellation(Guid BookingId, CancellationReasonCode Reason, DateTimeOffset At);
public sealed record BookingStatisticsData(IReadOnlyList<BookingStatisticRow> Bookings,
    IReadOnlyList<BookingStatisticEvent> Events, IReadOnlyList<BookingStatisticCancellation> Cancellations);

public static class BookingStatisticsAggregation
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    public static DateTimeOffset Midnight(DateOnly date) => new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), VietnamOffset);
    public static void Validate(StatisticsFilterDto filter, StatisticsScopeDto scope)
    {
        if (scope.ActorId == Guid.Empty || (!scope.IsAdmin && (scope.OwnerId != scope.ActorId || filter.OwnerId.HasValue)))
            throw new BusinessException("FORBIDDEN", 403);
        if (filter.FromDate.Year < 1900 || filter.ToDate.Year > 9998 || filter.FromDate > filter.ToDate
            || filter.ToDate.DayNumber - filter.FromDate.DayNumber >= 366 || !Enum.IsDefined(filter.GroupBy))
            throw new BusinessException("VALIDATION_ERROR", 400);
    }
    public static StatisticsMetricsDto Metrics(BookingStatisticsData data, DateTimeOffset from, DateTimeOffset end)
    {
        var cohort = data.Bookings.Where(b => b.CreatedAt >= from && b.CreatedAt < end).ToArray();
        var statusCounts = Enum.GetValues<BookingStatus>().ToDictionary(WireEnum<BookingStatus>.Format, s => cohort.Count(b => b.Status == s));
        var current = data.Bookings.ToDictionary(b => b.Id, b => b.Status);
        var events = data.Events.Where(e => e.At >= from && e.At < end && current.ContainsKey(e.BookingId)).ToArray();
        int Count(BookingStatus status) => events.Where(e => e.Status == status && (status != BookingStatus.Completed || current[e.BookingId] == BookingStatus.Completed)).Select(e => e.BookingId).Distinct().Count();
        var cancellations = data.Cancellations.Where(c => c.At >= from && c.At < end && current.ContainsKey(c.BookingId)).ToArray();
        return new StatisticsMetricsDto
        {
            BookingRequestCount = cohort.Length, BookingStatusCounts = statusCounts,
            ConfirmedBookingCount = Count(BookingStatus.Confirmed), CompletedBookingCount = Count(BookingStatus.Completed),
            CancelledBookingCount = Count(BookingStatus.Cancelled), RejectedBookingCount = Count(BookingStatus.Rejected), ExpiredBookingCount = Count(BookingStatus.Expired),
            NoShowCount = cancellations.Where(c => c.Reason is CancellationReasonCode.RenterNoShow or CancellationReasonCode.OwnerNoShow).Select(c => c.BookingId).Distinct().Count(),
            RequestCancellationRate = cohort.Length == 0 ? null : 100m * statusCounts["CANCELLED"] / cohort.Length,
            GrossBookingValue = cohort.Sum(b => b.Gross), NetBookingValue = cohort.Sum(b => b.Net),
            BookingCancellationReasonCounts = cancellations.GroupBy(c => c.Reason).ToDictionary(g => WireEnum<CancellationReasonCode>.Format(g.Key), g => g.Select(c => c.BookingId).Distinct().Count())
        };
    }
    public static StatisticsReportDto Report(StatisticsFilterDto filter, BookingStatisticsData data, DateTimeOffset now)
    {
        var from = Midnight(filter.FromDate); var end = Midnight(filter.ToDate.AddDays(1));
        var series = new List<StatisticsSeriesDto>();
        for (var date = filter.FromDate; date <= filter.ToDate;)
        {
            var next = filter.GroupBy switch
            {
                StatisticsGroupBy.Month => new DateOnly(date.Year, date.Month, 1).AddMonths(1),
                StatisticsGroupBy.Year => new DateOnly(date.Year, 1, 1).AddYears(1),
                _ => date.AddDays(1)
            };
            if (next > filter.ToDate.AddDays(1)) next = filter.ToDate.AddDays(1);
            var start = Midnight(date); var stop = Midnight(next);
            series.Add(new(start, stop, Metrics(data, start, stop)));
            date = next;
        }
        var rows = data.Bookings.GroupBy(b => b.VehicleId).Select(g =>
        {
            var ids = g.Select(b => b.Id).ToHashSet();
            var subset = new BookingStatisticsData(g.ToArray(), data.Events.Where(e => ids.Contains(e.BookingId)).ToArray(), data.Cancellations.Where(c => ids.Contains(c.BookingId)).ToArray());
            return new StatisticsRowDto(g.Key, VehicleLabel(g.OrderByDescending(b => b.CreatedAt).First()), Metrics(subset, from, end));
        }).OrderByDescending(r => r.Metrics.BookingRequestCount).ThenBy(r => r.Label).ThenBy(r => r.EntityId).ToArray();
        var quality = data.Bookings.Any(b => b.HistoryCount < b.StateVersion) ? StatisticsDataQuality.InsufficientHistory : StatisticsDataQuality.Complete;
        return new(ReportType.Bookings, filter, now, now, "Asia/Ho_Chi_Minh", 1, false, quality, Metrics(data, from, end), series, rows);
    }
    private static string VehicleLabel(BookingStatisticRow row)
    {
        try
        {
            using var json = JsonDocument.Parse(row.Snapshot);
            if (json.RootElement.ValueKind == JsonValueKind.Object)
            {
                string? Text(string key) => json.RootElement.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
                var label = string.Join(" ", new[] { Text("brand"), Text("model"), Text("licensePlate") }.Where(s => !string.IsNullOrWhiteSpace(s)));
                if (label.Length > 0) return label;
            }
        }
        catch (JsonException) { /* Legacy snapshot: fall back to listing identifier. */ }
        return row.VehicleId.ToString("D");
    }
}
