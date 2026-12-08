using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<IdentityDocumentType>))]
public enum IdentityDocumentType
{
    [JsonStringEnumMemberName("NATIONAL_ID")]
    NationalId,
    [JsonStringEnumMemberName("DRIVER_LICENSE")]
    DriverLicense,
    [JsonStringEnumMemberName("SELFIE")]
    Selfie
}
