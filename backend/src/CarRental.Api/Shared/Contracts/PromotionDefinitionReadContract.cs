using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Shared.Contracts;
// Proposed integration seam: B implements this against the canonical promotions and promotion_vehicles tables.
// Read current database state, never cached; no locks or writes in these reader methods.
public sealed record PromotionDefinitionSnapshot(Guid PromotionId, int PromotionVersion, string Code, string Name,
 string? Description, long DiscountAmount, FundingSource FundingSource, Guid? OwnerId, PromotionScope Scope,
 PromotionStatus Status, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int MaxRedemptions, int PerAccountLimit,
 int? MinBillableDays, IReadOnlyList<Guid> VehicleIds);
public interface IPromotionDefinitionReader
{
 Task<PromotionDefinitionSnapshot?> FindByCodeAsync(string normalizedCode, CancellationToken ct);
 Task<PromotionDefinitionSnapshot?> FindByIdAsync(Guid promotionId, CancellationToken ct);
 Task<IReadOnlyList<PromotionDefinitionSnapshot>> ListForVehicleAsync(Guid vehicleId, CancellationToken ct);
}
