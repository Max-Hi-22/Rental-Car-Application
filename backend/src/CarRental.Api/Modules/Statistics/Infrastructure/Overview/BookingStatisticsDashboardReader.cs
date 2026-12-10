using CarRental.Api.Shared.Contracts;
namespace CarRental.Api.Modules.Statistics.Infrastructure.Overview;

public sealed class BookingStatisticsDashboardReader(BookingStatisticsReader bookingReader)
{
    public async Task<StatisticsDashboardDto> GetDashboardAsync(StatisticsFilterDto filter, StatisticsScopeDto scope, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var data = await bookingReader.ReadAsync(filter, scope, now, ct);
        var metrics = BookingStatisticsAggregation.Metrics(data, BookingStatisticsAggregation.Midnight(filter.FromDate), BookingStatisticsAggregation.Midnight(filter.ToDate.AddDays(1)));
        return new(filter, now, now, metrics);
    }
}
