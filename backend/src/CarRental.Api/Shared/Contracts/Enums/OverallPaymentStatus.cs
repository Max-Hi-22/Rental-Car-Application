using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<OverallPaymentStatus>))]
public enum OverallPaymentStatus
{
    [JsonStringEnumMemberName("UNPAID")]
    Unpaid,
    [JsonStringEnumMemberName("ADVANCE_PAID")]
    AdvancePaid,
    [JsonStringEnumMemberName("FULLY_PAID")]
    FullyPaid,
    [JsonStringEnumMemberName("REFUNDED")]
    Refunded,
    [JsonStringEnumMemberName("PARTIALLY_REFUNDED")]
    PartiallyRefunded,
    [JsonStringEnumMemberName("CANCELLATION_SETTLED")]
    CancellationSettled,
    [JsonStringEnumMemberName("REFUND_PENDING")]
    RefundPending
}
