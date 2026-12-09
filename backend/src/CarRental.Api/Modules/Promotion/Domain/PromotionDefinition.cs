using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Promotion.Domain;

public sealed class PromotionDefinition
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid CreatorId { get; init; }
    public Guid? OwnerId { get; init; }
    public string Code { get; init; } = "";
    public string NormalizedCode { get; init; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public long DiscountAmount { get; set; }
    public FundingSource FundingSource { get; init; }
    public PromotionScope Scope { get; set; }
    public PromotionStatus Status { get; set; } = PromotionStatus.Draft;
    public PromotionStatus? PriorStatus { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public int MaxRedemptions { get; set; }
    public int PerAccountLimit { get; set; }
    public int? MinBillableDays { get; set; }
    public int PromotionVersion { get; set; } = 1;
    public long MaximumFundingExposure { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public byte[] Version { get; set; } = [];
    public List<PromotionVehicle> Vehicles { get; } = [];
}

public sealed class PromotionVehicle
{
    public Guid PromotionId { get; init; }
    public Guid VehicleId { get; init; }
}
