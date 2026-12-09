using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Vehicle.Domain;

public sealed class VehicleIdentity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PhysicalIdentityReference { get; set; } = Guid.NewGuid().ToString("N");
    public DateTimeOffset CreatedAt { get; set; }
}
public sealed class VehicleListing
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleIdentityId { get; set; }
    public Guid OwnerId { get; set; }
    public string LicensePlate { get; set; } = "";
    public string NormalizedLicensePlate { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Model { get; set; } = "";
    public int ManufactureYear { get; set; }
    public VehicleType VehicleType { get; set; }
    public TransmissionType TransmissionType { get; set; }
    public FuelType FuelType { get; set; }
    public int SeatingCapacity { get; set; }
    public long HourlyRate { get; set; }
    public long DailyRate { get; set; }
    public int PriceVersion { get; set; } = 1;
    public string ProvinceCode { get; set; } = "";
    public string DistrictName { get; set; } = "";
    public string PickupAddress { get; set; } = "";
    public string Description { get; set; } = "";
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Draft;
    public ListingStatus ListingStatus { get; set; } = ListingStatus.Hidden;
    public ListingStatus? PriorListingStatus { get; set; }
    public bool InspectionRequired { get; set; }
    public bool PublishOnApproval { get; set; }
    public string? ApprovalReason { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public byte[] Version { get; set; } = [];
}
public sealed class VehicleImage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public Guid FileId { get; set; }
    public bool IsPrimary { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public byte[] Version { get; set; } = [];
}
public sealed class VehicleDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public Guid FileId { get; set; }
    public VehicleDocumentType DocumentType { get; set; }
    public int DocumentVersion { get; set; }
    public DocumentStatus DocumentStatus { get; set; } = DocumentStatus.Pending;
    public DateOnly? ExpiresOn { get; set; }
    public bool IsCurrent { get; set; } = true;
    public Guid? ReviewedById { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
    public DateTimeOffset UploadedAt { get; set; }
    public byte[] Version { get; set; } = [];
}
public sealed class VehicleUnavailablePeriod
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public string Reason { get; set; } = "";
    public DateTimeOffset? DeletedAt { get; set; }
    public byte[] Version { get; set; } = [];
}
public sealed class VehicleListingHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleId { get; set; }
    public ApprovalStatus ApprovalStatus { get; set; }
    public ListingStatus ListingStatus { get; set; }
    public bool IsDocumentEligible { get; set; }
    public string ReasonCode { get; set; } = "";
    public Guid? ActorId { get; set; }
    public DateTimeOffset EffectiveAt { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}
public sealed class VehicleOwnershipHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VehicleIdentityId { get; set; }
    public Guid VehicleId { get; set; }
    public Guid OwnerId { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset? EndAt { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}
