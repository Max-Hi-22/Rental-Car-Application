using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<ListingStatus>))]
public enum ListingStatus
{
    [JsonStringEnumMemberName("ACTIVE")]
    Active,
    [JsonStringEnumMemberName("HIDDEN")]
    Hidden,
    [JsonStringEnumMemberName("SUSPENDED")]
    Suspended,
    [JsonStringEnumMemberName("DELETED")]
    Deleted
}
