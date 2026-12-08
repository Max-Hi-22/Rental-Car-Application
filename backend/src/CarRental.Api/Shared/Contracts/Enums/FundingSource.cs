using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<FundingSource>))]
public enum FundingSource
{
    [JsonStringEnumMemberName("NONE")]
    None,
    [JsonStringEnumMemberName("OWNER")]
    Owner,
    [JsonStringEnumMemberName("ADMIN")]
    Admin
}
