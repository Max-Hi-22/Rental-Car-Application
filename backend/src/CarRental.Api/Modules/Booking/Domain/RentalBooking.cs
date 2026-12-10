using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Booking.Domain;

public sealed class RentalBooking
{
    public Guid Id { get; init; }
    public Guid RenterId { get; init; }
    public Guid OwnerId { get; init; }
    public Guid VehicleId { get; init; }
    public Guid VehicleIdentityId { get; init; }
    public Guid QuoteId { get; init; }
    public DateTimeOffset ScheduledStartAt { get; init; }
    public DateTimeOffset ScheduledEndAt { get; init; }
    public PricingMode PricingMode { get; init; }
    public int DurationMinutes { get; init; }
    public int BillableUnits { get; init; }
    public long UnitRate { get; init; }
    public long BaseRentalFee { get; init; }
    public long DiscountAmount { get; init; }
    public long TotalRentalFee { get; init; }
    public long AdvancePaymentAmount { get; init; }
    public long RemainingRentalFee { get; init; }
    public long AdminSubsidyAmount { get; init; }
    public long OwnerDiscountAmount { get; init; }
    public long OwnerRentalEntitlement { get; init; }
    public int StateVersion { get; set; }
    public string Currency { get; init; } = string.Empty;
    public string BillingPolicyVersion { get; init; } = string.Empty;
    public string CancellationPolicyVersion { get; init; } = string.Empty;
    public string CollateralPolicyVersion { get; init; } = string.Empty;
    public Guid? PromotionId { get; init; }
    public int? PromotionVersion { get; init; }
    public string? PromotionCode { get; init; }
    public FundingSource FundingSource { get; init; }
    public CollateralType CollateralType { get; init; }
    public bool CollateralAcknowledged { get; init; }
    public string VehicleSnapshotJson { get; init; } = string.Empty;
    public string PickupAddressSnapshot { get; init; } = string.Empty;
    public BookingStatus BookingStatus { get; set; }
    public DateTimeOffset ResponseDeadlineAt { get; init; }
    public DateTimeOffset? AcceptedAt { get; set; }
    public DateTimeOffset? HoldExpiresAt { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    // Existing rows remain on v1. Only new bookings use pickup payment and owner return confirmation.
    public int TripFlowVersion { get; init; } = 1;
    public DateTimeOffset? PickupReadyAt { get; set; }
    public DateTimeOffset? ReturnReadyAt { get; set; }
    public bool? CollateralReturned { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public CancellationReasonCode? CancellationReasonCode { get; set; }
    public TransitionSource? TransitionSource { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public byte[] Version { get; set; } = [];
}
