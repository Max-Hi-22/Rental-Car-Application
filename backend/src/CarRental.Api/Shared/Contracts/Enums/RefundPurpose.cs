using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<RefundPurpose>))]
public enum RefundPurpose
{
    [JsonStringEnumMemberName("CANCELLATION")]
    Cancellation,
    [JsonStringEnumMemberName("LATE_SUCCESS")]
    LateSuccess,
    [JsonStringEnumMemberName("DUPLICATE")]
    Duplicate,
    [JsonStringEnumMemberName("NO_TRIP_CORRECTION")]
    NoTripCorrection
}
