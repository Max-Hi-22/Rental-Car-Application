using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed class RentalQuote
{
    public Guid Id { get; set; }
    public Guid RenterId { get; set; }
    public Guid OwnerId { get; set; }
    public Guid VehicleId { get; set; }
    public DateTimeOffset ScheduledStartAt { get; set; }
    public DateTimeOffset ScheduledEndAt { get; set; }
    public PricingMode PricingMode { get; set; }
    public int DurationMinutes { get; set; }
    public int BillableUnits { get; set; }
    public long UnitRate { get; set; }
    public int PriceVersion { get; set; }
    public long BaseRentalFee { get; set; }
    public long DiscountAmount { get; set; }
    public long TotalRentalFee { get; set; }
    public long AdvancePaymentAmount { get; set; }
    public long RemainingRentalFee { get; set; }
    public long AdminSubsidyAmount { get; set; }
    public long OwnerDiscountAmount { get; set; }
    public long OwnerRentalEntitlement { get; set; }
    public string Currency { get; set; } = "VND";
    public Guid? PromotionId { get; set; }
    public int? PromotionVersion { get; set; }
    public string? PromotionCode { get; set; }
    public FundingSource FundingSource { get; set; }
    public string BillingPolicyVersion { get; set; } = "BILLING_V1";
    public string CancellationPolicyVersion { get; set; } = "CANCEL_V1";
    public string CollateralPolicyVersion { get; set; } = "COLLATERAL_V1";
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}