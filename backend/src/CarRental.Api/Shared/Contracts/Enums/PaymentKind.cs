using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PaymentKind>))]
public enum PaymentKind
{
    [JsonStringEnumMemberName("ADVANCE")]
    Advance,
    [JsonStringEnumMemberName("REMAINING")]
    Remaining
}
