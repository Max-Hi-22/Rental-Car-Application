using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PaymentApplicationDecision>))]
public enum PaymentApplicationDecision
{
    [JsonStringEnumMemberName("APPLY")]
    Apply,
    [JsonStringEnumMemberName("IGNORE_REPEAT")]
    IgnoreRepeat,
    [JsonStringEnumMemberName("REFUND_UNAPPLIED")]
    RefundUnapplied,
    [JsonStringEnumMemberName("RECONCILE_CANCELLATION")]
    ReconcileCancellation
}
