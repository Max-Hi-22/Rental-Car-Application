using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<TransitionSource>))]
public enum TransitionSource
{
    [JsonStringEnumMemberName("RENTER")]
    Renter,
    [JsonStringEnumMemberName("OWNER")]
    Owner,
    [JsonStringEnumMemberName("ADMIN_EXCEPTION")]
    AdminException,
    [JsonStringEnumMemberName("SYSTEM_SCHEDULE")]
    SystemSchedule,
    [JsonStringEnumMemberName("SYSTEM_PAYMENT")]
    SystemPayment,
    [JsonStringEnumMemberName("SYSTEM_EXPIRY")]
    SystemExpiry
}
