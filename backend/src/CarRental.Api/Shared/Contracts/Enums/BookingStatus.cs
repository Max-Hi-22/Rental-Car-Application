using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<BookingStatus>))]
public enum BookingStatus
{
    [JsonStringEnumMemberName("PENDING")]
    Pending,
    [JsonStringEnumMemberName("ACCEPTED")]
    Accepted,
    [JsonStringEnumMemberName("CONFIRMED")]
    Confirmed,
    [JsonStringEnumMemberName("IN_PROGRESS")]
    InProgress,
    [JsonStringEnumMemberName("COMPLETED")]
    Completed,
    [JsonStringEnumMemberName("REJECTED")]
    Rejected,
    [JsonStringEnumMemberName("CANCELLED")]
    Cancelled,
    [JsonStringEnumMemberName("EXPIRED")]
    Expired
}
