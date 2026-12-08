using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<FuelType>))]
public enum FuelType
{
    [JsonStringEnumMemberName("GASOLINE")]
    Gasoline,
    [JsonStringEnumMemberName("DIESEL")]
    Diesel,
    [JsonStringEnumMemberName("HYBRID")]
    Hybrid,
    [JsonStringEnumMemberName("ELECTRIC")]
    Electric,
    [JsonStringEnumMemberName("OTHER")]
    Other
}
