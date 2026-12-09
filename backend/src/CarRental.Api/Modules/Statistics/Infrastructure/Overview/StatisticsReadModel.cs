
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Statistics.Infrastructure.Overview;

public sealed class StatisticsReadModel(
    BookingStatisticsDashboardReader dashboardReader)
    : IStatisticsReadModel
{
    public Task<StatisticsDashboardDto> GetDashboardAsync(
        StatisticsFilterDto filter,
        StatisticsScopeDto scope,
        CancellationToken cancellationToken)
    {
        return dashboardReader.GetDashboardAsync(
            filter,
            scope,
            cancellationToken);
    }

    public Task<StatisticsReportDto> GetReportAsync(
        ReportType reportType,
        StatisticsFilterDto filter,
        StatisticsScopeDto scope,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException(
            "Statistics reports have not been implemented yet.");
    }
}
