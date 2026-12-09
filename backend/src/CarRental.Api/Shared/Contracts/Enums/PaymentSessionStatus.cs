using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PaymentSessionStatus>))]
public enum PaymentSessionStatus
{
    [JsonStringEnumMemberName("PENDING")]
    Pending,
    [JsonStringEnumMemberName("SUCCEEDED")]
    Succeeded,
    [JsonStringEnumMemberName("FAILED")]
    Failed,
    [JsonStringEnumMemberName("EXPIRED")]
    Expired,
    [JsonStringEnumMemberName("CLOSED")]
    Closed,
    [JsonStringEnumMemberName("UNKNOWN")]
    Unknown
}
