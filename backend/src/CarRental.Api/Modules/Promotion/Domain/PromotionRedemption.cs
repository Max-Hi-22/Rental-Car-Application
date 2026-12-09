using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Modules.Promotion.Domain;
public sealed class PromotionRedemption
{
 public Guid Id {get;init;} = Guid.NewGuid();
 public Guid PromotionId {get;init;}
 public Guid BookingId {get;init;}
 public Guid RenterId {get;init;}
 public Guid VehicleId {get;init;}
 public int PromotionVersion {get;init;}
 public string CodeSnapshot {get;init;} = "";
 public long DiscountAmount {get;init;}
 public FundingSource FundingSource {get;init;}
 public Guid? FundingOwnerId {get;init;}
 public RedemptionStatus RedemptionStatus {get;set;}
 public DateTimeOffset ReservedAt {get;init;}
 public DateTimeOffset? ConsumedAt {get;set;}
 public DateTimeOffset? ReleasedAt {get;set;}
 public PromotionReleaseReason? ReleaseReason {get;set;}
 public byte[] Version {get;set;} = [];
}
public sealed class PromotionRedemptionHistory
{
 public Guid Id {get;init;} = Guid.NewGuid();
 public Guid RedemptionId {get;init;}
 public RedemptionStatus? PreviousStatus {get;init;}
 public RedemptionStatus NewStatus {get;init;}
 public string ReasonCode {get;init;} = "";
 public DateTimeOffset RecordedAt {get;init;}
}
