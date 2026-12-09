using System.Text.Json.Serialization;
using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Modules.Booking.Domain;
[JsonConverter(typeof(StrictWireEnumConverter<ReservationStatus>))]
public enum ReservationStatus
{
    [JsonStringEnumMemberName("HELD")] Held,
    [JsonStringEnumMemberName("RESERVED")] Reserved,
    [JsonStringEnumMemberName("RELEASED")] Released
}
