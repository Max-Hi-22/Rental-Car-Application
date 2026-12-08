using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<RedemptionStatus>))]
public enum RedemptionStatus
{
    [JsonStringEnumMemberName("RESERVED")]
    Reserved,
    [JsonStringEnumMemberName("CONSUMED")]
    Consumed,
    [JsonStringEnumMemberName("RELEASED")]
    Released
}
