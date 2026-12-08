using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Shared.Contracts;
public sealed record TimeIntervalDto(DateTimeOffset StartAt, DateTimeOffset EndAt);
public sealed record VehicleBookingInfoDto(Guid VehicleId, Guid VehicleIdentityId, Guid OwnerId, string Brand, string Model, string LicensePlate, string PickupAddress, string ProvinceCode, string DistrictName, VehicleType VehicleType, long HourlyRate, long DailyRate, int PriceVersion, ApprovalStatus ApprovalStatus, ListingStatus ListingStatus, DateTimeOffset? DocumentsValidUntilAt);
public sealed record VehicleUpsertRequest(string LicensePlate, string Brand, string Model, int ManufactureYear, VehicleType VehicleType, TransmissionType TransmissionType, FuelType FuelType, int SeatingCapacity, long HourlyRate, long DailyRate, string ProvinceCode, string DistrictName, string PickupAddress, string Description, bool InspectionRequired, string? Version);
public sealed record VehicleSummaryDto(Guid VehicleId, string Brand, string Model, int ManufactureYear, VehicleType VehicleType, TransmissionType TransmissionType, int SeatingCapacity, long HourlyRate, long DailyRate, string ProvinceCode, string DistrictName, string? PrimaryImageUrl, decimal? AverageRating, int ReviewCount, AvailabilityStatus? AvailabilityStatus, int EligiblePromotionCount);
public sealed record VehicleDocumentDto(Guid DocumentId, VehicleDocumentType DocumentType, DocumentStatus DocumentStatus, int DocumentVersion, DateOnly? ExpiresOn, string? RejectionReason, DateTimeOffset UploadedAt, string Version);
public sealed record UnavailablePeriodDto(Guid PeriodId, Guid VehicleId, DateTimeOffset StartAt, DateTimeOffset EndAt, string? Reason, string Version);
public interface IVehicleBookingReader
{
    Task<VehicleBookingInfoDto> GetVehicleBookingInfoAsync(Guid vehicleId, CancellationToken cancellationToken);
    Task<EligibilityResultDto> CheckVehicleEligibilityAsync(Guid vehicleId, DateTimeOffset startAt, DateTimeOffset endAt, bool existingConfirmed, CancellationToken cancellationToken);
    Task<IReadOnlyList<TimeIntervalDto>> GetUnavailablePeriodsAsync(Guid vehicleId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken);
}
