using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<AvailabilityStatus>))]
public enum AvailabilityStatus
{
    [JsonStringEnumMemberName("AVAILABLE")]
    Available,
    [JsonStringEnumMemberName("BLOCKED")]
    Blocked,
    [JsonStringEnumMemberName("RESERVED")]
    Reserved,
    [JsonStringEnumMemberName("RENTED")]
    Rented,
    [JsonStringEnumMemberName("UNAVAILABLE")]
    Unavailable
}
