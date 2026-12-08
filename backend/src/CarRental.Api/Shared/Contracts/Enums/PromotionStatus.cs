using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PromotionStatus>))]
public enum PromotionStatus
{
    [JsonStringEnumMemberName("DRAFT")]
    Draft,
    [JsonStringEnumMemberName("ACTIVE")]
    Active,
    [JsonStringEnumMemberName("INACTIVE")]
    Inactive,
    [JsonStringEnumMemberName("SUSPENDED")]
    Suspended,
    [JsonStringEnumMemberName("DELETED")]
    Deleted
}
