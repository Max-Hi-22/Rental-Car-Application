using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Vehicle.Application;

public sealed class VehicleException(string code, int status = 409) : Exception(code)
{
    public string Code { get; } = code;
    public int Status { get; } = status;
}
public static class VehiclePolicy
{
    public static string NormalizePlate(string? plate)
    {
        var value = string.Concat((plate ?? "").Where(c => !char.IsWhiteSpace(c) && c != '-' && c != '.')).ToUpperInvariant();
        if (value.Length is < 4 or > 24 || !value.All(char.IsAsciiLetterOrDigit))
            throw new VehicleException("INVALID_LICENSE_PLATE", 400);
        return value;
    }
    public static void Validate(VehicleUpsertRequest r, int currentYear)
    {
        static bool Text(string? value, int max) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max;
        _ = NormalizePlate(r.LicensePlate);
        if (!Text(r.LicensePlate,24) || !Text(r.Brand,80) || !Text(r.Model,80) || !Text(r.ProvinceCode,20) ||
            !Text(r.DistrictName,100) || !Text(r.PickupAddress,250) || !Text(r.Description,2000) ||
            r.ManufactureYear < 1950 || r.ManufactureYear > currentYear + 1 || r.SeatingCapacity is < 2 or > 9 ||
            r.HourlyRate <= 0 || r.DailyRate <= 0 || r.HourlyRate > 9_000_000_000L || r.DailyRate > 9_000_000_000L ||
            !Enum.IsDefined(r.VehicleType) || !Enum.IsDefined(r.TransmissionType) || !Enum.IsDefined(r.FuelType))
            throw new VehicleException("VALIDATION_ERROR",400);
    }
    public static bool CriticalChanged(VehicleListing v, VehicleUpsertRequest r) =>
        v.NormalizedLicensePlate != NormalizePlate(r.LicensePlate) || v.Brand != r.Brand.Trim() || v.Model != r.Model.Trim() ||
        v.ManufactureYear != r.ManufactureYear || v.VehicleType != r.VehicleType || v.TransmissionType != r.TransmissionType ||
        v.FuelType != r.FuelType || v.SeatingCapacity != r.SeatingCapacity || v.ProvinceCode != r.ProvinceCode.Trim() ||
        v.DistrictName != r.DistrictName.Trim() || v.PickupAddress != r.PickupAddress.Trim() || v.InspectionRequired != r.InspectionRequired;
    public static DateOnly LocalDate(DateTimeOffset t) => DateOnly.FromDateTime(t.ToOffset(TimeSpan.FromHours(7)).DateTime);
    public static VehicleDocumentType[] RequiredDocuments(bool inspectionRequired) => inspectionRequired
        ? [VehicleDocumentType.Registration, VehicleDocumentType.Inspection, VehicleDocumentType.CompulsoryInsurance]
        : [VehicleDocumentType.Registration, VehicleDocumentType.CompulsoryInsurance];
    public static bool DocumentsValid(bool inspectionRequired, IEnumerable<VehicleDocument> docs, DateTimeOffset until, bool requireApproved = true)
    {
        var date = LocalDate(until);
        return RequiredDocuments(inspectionRequired).All(type => docs.Any(d => d.IsCurrent && d.DocumentType == type &&
            (d.DocumentStatus == DocumentStatus.Approved || (!requireApproved && d.DocumentStatus == DocumentStatus.Pending)) &&
            (type == VehicleDocumentType.Registration ? d.ExpiresOn == null || d.ExpiresOn >= date : d.ExpiresOn >= date)));
    }
    public static bool ListingEligible(VehicleListing v, bool existingConfirmed) => v.ApprovalStatus == ApprovalStatus.Approved &&
        (v.ListingStatus == ListingStatus.Active || existingConfirmed && v.ListingStatus == ListingStatus.Hidden);
    public static void RequireVersion(byte[] current, string? provided)
    {
        if (string.IsNullOrWhiteSpace(provided) || Convert.ToBase64String(current) != provided)
            throw new VehicleException("VERSION_CONFLICT");
    }
}
