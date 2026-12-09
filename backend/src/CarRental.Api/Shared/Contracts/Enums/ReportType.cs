using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<ReportType>))]
public enum ReportType
{
    [JsonStringEnumMemberName("BOOKINGS")]
    Bookings,
    [JsonStringEnumMemberName("FINANCIAL")]
    Financial,
    [JsonStringEnumMemberName("VEHICLES")]
    Vehicles,
    [JsonStringEnumMemberName("USERS")]
    Users,
    [JsonStringEnumMemberName("PROMOTIONS")]
    Promotions
}
