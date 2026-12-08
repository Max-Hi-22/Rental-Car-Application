using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<SettlementStatus>))]
public enum SettlementStatus
{
    [JsonStringEnumMemberName("PENDING")]
    Pending,
    [JsonStringEnumMemberName("SETTLED_SIMULATED")]
    SettledSimulated,
    [JsonStringEnumMemberName("REVERSED_SIMULATED")]
    ReversedSimulated
}
