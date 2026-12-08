using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<TransmissionType>))]
public enum TransmissionType
{
    [JsonStringEnumMemberName("MANUAL")]
    Manual,
    [JsonStringEnumMemberName("AUTOMATIC")]
    Automatic
}
