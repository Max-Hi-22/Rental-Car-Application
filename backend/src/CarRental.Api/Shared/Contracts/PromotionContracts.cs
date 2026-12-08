using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Shared.Contracts;
public sealed record PromotionValidationInputDto(Guid AccountId, Guid VehicleId, Guid OwnerId, DateTimeOffset ScheduledStartAt, DateTimeOffset ScheduledEndAt, PricingMode PricingMode, int BillableUnits, long BaseRentalFee, string PromotionCode);
public sealed record PromotionBenefitDto(bool IsEligible, string? ReasonCode, Guid? PromotionId, int? PromotionVersion, string? Code, long DiscountAmount, FundingSource? FundingSource, Guid? FundingOwnerId);
public sealed record PromotionReservationCommandDto(Guid BookingId, Guid QuoteId, Guid AccountId, Guid VehicleId, Guid OwnerId, DateTimeOffset ScheduledStartAt, DateTimeOffset ScheduledEndAt, PricingMode PricingMode, int BillableUnits, long BaseRentalFee, Guid PromotionId, int PromotionVersion, string Code, long DiscountAmount);
public sealed record PromotionSummaryDto(Guid PromotionId, string Code, string Name, string? Description, long DiscountAmount, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int? MinBillableDays, FundingSource FundingSource, bool? Eligible, string? ReasonCode);
public sealed record PromotionRedemptionDto(Guid RedemptionId, Guid PromotionId, Guid BookingId, RedemptionStatus RedemptionStatus, long DiscountAmount, DateTimeOffset ReservedAt, DateTimeOffset? ConsumedAt, DateTimeOffset? ReleasedAt, PromotionReleaseReason? ReleaseReason);
public sealed record PromotionUpsertRequest(string? Code, string Name, string? Description, long DiscountAmount, PromotionScope Scope, IReadOnlyList<Guid> VehicleIds, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int MaxRedemptions, int PerAccountLimit, int? MinBillableDays, string? Version);
public interface IPromotionValidationService
{
    Task<PromotionBenefitDto> ValidateAsync(PromotionValidationInputDto input, CancellationToken cancellationToken);
    Task<IReadOnlyList<PromotionSummaryDto>> GetEligiblePromotionsAsync(Guid vehicleId, Guid? accountId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken);
}
public interface IPromotionRedemptionService
{
    Task<PromotionRedemptionDto> ReserveAsync(PromotionReservationCommandDto command, CancellationToken cancellationToken);
    Task ConsumeAsync(Guid bookingId, CancellationToken cancellationToken);
    Task ReleaseAsync(Guid bookingId, PromotionReleaseReason reason, CancellationToken cancellationToken);
}
