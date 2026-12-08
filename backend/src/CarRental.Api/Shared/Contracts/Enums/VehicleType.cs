using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<VehicleType>))]
public enum VehicleType
{
    [JsonStringEnumMemberName("HATCHBACK")]
    Hatchback,
    [JsonStringEnumMemberName("SEDAN")]
    Sedan,
    [JsonStringEnumMemberName("SUV")]
    Suv,
    [JsonStringEnumMemberName("MPV")]
    Mpv,
    [JsonStringEnumMemberName("PICKUP")]
    Pickup,
    [JsonStringEnumMemberName("OTHER")]
    Other
}
