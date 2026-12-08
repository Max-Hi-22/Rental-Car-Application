using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<DocumentStatus>))]
public enum DocumentStatus
{
    [JsonStringEnumMemberName("PENDING")]
    Pending,
    [JsonStringEnumMemberName("APPROVED")]
    Approved,
    [JsonStringEnumMemberName("REJECTED")]
    Rejected,
    [JsonStringEnumMemberName("EXPIRED")]
    Expired,
    [JsonStringEnumMemberName("SUPERSEDED")]
    Superseded,
    [JsonStringEnumMemberName("DELETED")]
    Deleted
}
