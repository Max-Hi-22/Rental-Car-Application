using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PaymentApplicationStatus>))]
public enum PaymentApplicationStatus
{
    [JsonStringEnumMemberName("PENDING_APPLICATION")]
    PendingApplication,
    [JsonStringEnumMemberName("APPLIED")]
    Applied,
    [JsonStringEnumMemberName("CANCELLATION_ONLY")]
    CancellationOnly,
    [JsonStringEnumMemberName("UNAPPLIED")]
    Unapplied
}
