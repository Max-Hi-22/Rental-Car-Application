using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PaymentTransactionStatus>))]
public enum PaymentTransactionStatus
{
    [JsonStringEnumMemberName("VERIFIED_SUCCESS")]
    VerifiedSuccess,
    [JsonStringEnumMemberName("FAILED")]
    Failed,
    [JsonStringEnumMemberName("UNKNOWN")]
    Unknown,
    [JsonStringEnumMemberName("LATE_SUCCESS")]
    LateSuccess,
    [JsonStringEnumMemberName("DUPLICATE_SUCCESS")]
    DuplicateSuccess
}
