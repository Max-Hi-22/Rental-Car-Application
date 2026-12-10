using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
namespace CarRental.Api.Modules.Statistics.Infrastructure.Overview;

public sealed class StatisticsReadModel(BookingStatisticsDashboardReader dashboardReader, BookingStatisticsReader bookingReader) : IStatisticsReadModel
{
    public Task<StatisticsDashboardDto> GetDashboardAsync(StatisticsFilterDto filter, StatisticsScopeDto scope, CancellationToken ct) => dashboardReader.GetDashboardAsync(filter, scope, ct);
    public async Task<StatisticsReportDto> GetReportAsync(ReportType reportType, StatisticsFilterDto filter, StatisticsScopeDto scope, CancellationToken ct)
    {
        if (reportType != ReportType.Bookings) throw new BusinessException("VALIDATION_ERROR", 400);
        var now = DateTimeOffset.UtcNow;
        var data = await bookingReader.ReadAsync(filter, scope, now, ct);
        return BookingStatisticsAggregation.Report(filter, data, now);
    }
}
