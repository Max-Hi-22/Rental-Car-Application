using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PaymentMethod>))]
public enum PaymentMethod
{
    [JsonStringEnumMemberName("VNPAY")]
    Vnpay,
    [JsonStringEnumMemberName("CASH_SIMULATED")]
    CashSimulated
}
