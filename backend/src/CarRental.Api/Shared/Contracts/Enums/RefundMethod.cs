using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<RefundMethod>))]
public enum RefundMethod
{
    [JsonStringEnumMemberName("VNPAY")]
    Vnpay,
    [JsonStringEnumMemberName("CASH_SIMULATED")]
    CashSimulated
}
