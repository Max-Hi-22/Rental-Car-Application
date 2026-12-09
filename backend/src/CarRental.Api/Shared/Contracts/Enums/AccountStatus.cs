using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<AccountStatus>))]
public enum AccountStatus
{
    [JsonStringEnumMemberName("ACTIVE")]
    Active,
    [JsonStringEnumMemberName("LOCKED")]
    Locked,
    [JsonStringEnumMemberName("DEACTIVATED")]
    Deactivated
}
