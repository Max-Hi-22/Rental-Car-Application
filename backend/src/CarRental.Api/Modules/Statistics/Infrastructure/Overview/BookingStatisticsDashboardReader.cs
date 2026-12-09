
using CarRental.Api.Shared.Contracts;

namespace CarRental.Api.Modules.Statistics.Infrastructure.Overview;

public sealed class BookingStatisticsDashboardReader(
    BookingStatisticsReader bookingReader)
{
    public async Task<StatisticsDashboardDto> GetDashboardAsync(
        StatisticsFilterDto filter,
        StatisticsScopeDto scope,
        CancellationToken cancellationToken)
    {
        var bookingRequestCount =
            await bookingReader.GetBookingRequestCountAsync(
                filter, scope, cancellationToken);

        var confirmedBookingCount =
            await bookingReader.GetConfirmedBookingCountAsync(
                filter, scope, cancellationToken);

        var rejectedBookingCount =
            await bookingReader.GetRejectedBookingCountAsync(
                filter, scope, cancellationToken);

        var expiredBookingCount =
            await bookingReader.GetExpiredBookingCountAsync(
                filter, scope, cancellationToken);

        var cancelledBookingCount =
            await bookingReader.GetCancelledBookingCountAsync(
                filter, scope, cancellationToken);

        var noShowCount =
            await bookingReader.GetNoShowCountAsync(
                filter, scope, cancellationToken);

        var cancellationRate =
            await bookingReader.GetRequestCancellationRateAsync(
                filter, scope, cancellationToken);

        var metrics = new StatisticsMetricsDto
        {
            BookingRequestCount = bookingRequestCount,
            ConfirmedBookingCount = confirmedBookingCount,
            RejectedBookingCount = rejectedBookingCount,
            ExpiredBookingCount = expiredBookingCount,
            CancelledBookingCount = cancelledBookingCount,
            NoShowCount = noShowCount,
            RequestCancellationRate = cancellationRate
        };

        var now = DateTimeOffset.UtcNow;

        return new StatisticsDashboardDto(
            filter,
            now,
            now,
            metrics);
    }
}
