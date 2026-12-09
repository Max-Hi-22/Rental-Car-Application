using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<VerificationStatus>))]
public enum VerificationStatus
{
    [JsonStringEnumMemberName("UNVERIFIED")]
    Unverified,
    [JsonStringEnumMemberName("PENDING")]
    Pending,
    [JsonStringEnumMemberName("VERIFIED")]
    Verified,
    [JsonStringEnumMemberName("REJECTED")]
    Rejected,
    [JsonStringEnumMemberName("EXPIRED")]
    Expired
}
