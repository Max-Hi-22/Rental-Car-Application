using CarRental.Api.Shared.Contracts;
namespace CarRental.Api.Modules.Statistics.Infrastructure.Overview;

public sealed class BookingStatisticsDashboardReader(BookingStatisticsReader bookingReader, VehicleStatisticsReader vehicleReader)
{
    public async Task<StatisticsDashboardDto> GetDashboardAsync(StatisticsFilterDto filter, StatisticsScopeDto scope, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var data = await bookingReader.ReadAsync(filter, scope, now, ct);
        var metrics = BookingStatisticsAggregation.Metrics(data, BookingStatisticsAggregation.Midnight(filter.FromDate), BookingStatisticsAggregation.Midnight(filter.ToDate.AddDays(1)));
        var snapshot = await vehicleReader.GetSnapshotAsync(filter, scope, now, ct);
        return new(filter, now, now, metrics with
        {
            VehicleCount = snapshot.VehicleCount,
            ActiveVehicleCount = snapshot.ActiveVehicleCount,
            RentedVehicleCount = snapshot.RentedVehicleCount,
            SafetyBlockedVehicleCount = snapshot.SafetyBlockedVehicleCount
        });
    }
}
