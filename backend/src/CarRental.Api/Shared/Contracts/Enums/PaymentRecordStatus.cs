using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PaymentRecordStatus>))]
public enum PaymentRecordStatus
{
    [JsonStringEnumMemberName("UNPAID")]
    Unpaid,
    [JsonStringEnumMemberName("PENDING")]
    Pending,
    [JsonStringEnumMemberName("PAID")]
    Paid,
    [JsonStringEnumMemberName("CLOSED")]
    Closed,
    [JsonStringEnumMemberName("PARTIALLY_REFUNDED")]
    PartiallyRefunded,
    [JsonStringEnumMemberName("REFUNDED")]
    Refunded
}
