using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<VehicleDocumentType>))]
public enum VehicleDocumentType
{
    [JsonStringEnumMemberName("REGISTRATION")]
    Registration,
    [JsonStringEnumMemberName("INSPECTION")]
    Inspection,
    [JsonStringEnumMemberName("COMPULSORY_INSURANCE")]
    CompulsoryInsurance
}
