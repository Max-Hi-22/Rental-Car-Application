using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Shared.Contracts;
public sealed record StatisticsFilterDto(DateOnly FromDate, DateOnly ToDate, StatisticsGroupBy GroupBy, Guid? VehicleId, Guid? OwnerId);
// Construct from authenticated server-side principal, never bind from a client request.
public sealed record StatisticsScopeDto(Guid ActorId, bool IsAdmin, Guid? OwnerId);
public sealed record StatisticsMetricsDto
{
    public int? BookingRequestCount { get; init; }
    public int? ConfirmedBookingCount { get; init; }
    public int? CompletedBookingCount { get; init; }
    public int? CancelledBookingCount { get; init; }
    public int? RejectedBookingCount { get; init; }
    public int? ExpiredBookingCount { get; init; }
    public int? NoShowCount { get; init; }
    public decimal? RequestCancellationRate { get; init; }
    public IReadOnlyDictionary<string, int>? BookingStatusCounts { get; init; }
    public IReadOnlyDictionary<string, int>? BookingCancellationReasonCounts { get; init; }
    public long? GrossBookingValue { get; init; }
    public long? NetBookingValue { get; init; }
    public long? CustomerCollectedAmount { get; init; }
    public long? AppliedCollectionAmount { get; init; }
    public long? RefundedAmount { get; init; }
    public long? NetCollections { get; init; }
    public long? OutstandingAmount { get; init; }
    public long? OverdueOutstandingAmount { get; init; }
    public long? CancellationFeeAmount { get; init; }
    public long? OwnerEarningsAmount { get; init; }
    public long? AdminSubsidyAmount { get; init; }
    public long? PlatformRevenueAmount { get; init; }
    public int? VehicleCount { get; init; }
    public int? ActiveVehicleCount { get; init; }
    public int? RentedVehicleCount { get; init; }
    public int? SafetyBlockedVehicleCount { get; init; }
    public decimal? AverageRating { get; init; }
    public int? ReviewCount { get; init; }
    public int? UserRegistrationCount { get; init; }
    public int? VerifiedUserCount { get; init; }
    public int? OwnerCount { get; init; }
    public int? LockedUserCount { get; init; }
    public int? ReservedPromotionCount { get; init; }
    public int? ConsumedPromotionCount { get; init; }
    public int? ReleasedPromotionCount { get; init; }
    public int? RedemptionConversionCount { get; init; }
    public long? DiscountAppliedAmount { get; init; }
    public decimal? ScheduledOccupancyRate { get; init; }
}
public sealed record StatisticsSeriesDto(DateTimeOffset PeriodStart, DateTimeOffset PeriodEnd, StatisticsMetricsDto Metrics);
public sealed record StatisticsRowDto(Guid EntityId, string Label, StatisticsMetricsDto Metrics);
public sealed record StatisticsReportDto(ReportType ReportType, StatisticsFilterDto Filter, DateTimeOffset GeneratedAt, DateTimeOffset AsOfAt, string Timezone, int MetricDefinitionsVersion, bool IsSimulated, StatisticsDataQuality DataQuality, StatisticsMetricsDto Metrics, IReadOnlyList<StatisticsSeriesDto> Series, IReadOnlyList<StatisticsRowDto> Rows);
public sealed record StatisticsDashboardDto(StatisticsFilterDto Filter, DateTimeOffset GeneratedAt, DateTimeOffset AsOfAt, StatisticsMetricsDto Metrics);
public interface IStatisticsReadModel
{
    Task<StatisticsDashboardDto> GetDashboardAsync(StatisticsFilterDto filter, StatisticsScopeDto scope, CancellationToken cancellationToken);
    Task<StatisticsReportDto> GetReportAsync(ReportType reportType, StatisticsFilterDto filter, StatisticsScopeDto scope, CancellationToken cancellationToken);
}
