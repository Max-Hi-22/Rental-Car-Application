using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<BookingExceptionStatus>))]
public enum BookingExceptionStatus
{
    [JsonStringEnumMemberName("OPEN")]
    Open,
    [JsonStringEnumMemberName("RESOLVED")]
    Resolved,
    [JsonStringEnumMemberName("DISMISSED")]
    Dismissed
}
