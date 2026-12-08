using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PromotionEffectiveStatus>))]
public enum PromotionEffectiveStatus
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
    Deleted,
    [JsonStringEnumMemberName("EXPIRED")]
    Expired,
    [JsonStringEnumMemberName("SCHEDULED")]
    Scheduled
}
