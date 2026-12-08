using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PromotionReleaseReason>))]
public enum PromotionReleaseReason
{
    [JsonStringEnumMemberName("BOOKING_REJECTED")]
    BookingRejected,
    [JsonStringEnumMemberName("BOOKING_EXPIRED")]
    BookingExpired,
    [JsonStringEnumMemberName("PRE_CONFIRM_CANCELLED")]
    PreConfirmCancelled,
    [JsonStringEnumMemberName("OWNER_FAULT")]
    OwnerFault,
    [JsonStringEnumMemberName("NO_FAULT")]
    NoFault
}
