using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<ExceptionResolution>))]
public enum ExceptionResolution
{
    [JsonStringEnumMemberName("DISMISS")]
    Dismiss,
    [JsonStringEnumMemberName("CANCEL_OWNER_FAULT")]
    CancelOwnerFault,
    [JsonStringEnumMemberName("CANCEL_RENTER_NO_SHOW")]
    CancelRenterNoShow,
    [JsonStringEnumMemberName("CANCEL_RENTER_FAULT")]
    CancelRenterFault,
    [JsonStringEnumMemberName("CANCEL_NO_FAULT")]
    CancelNoFault,
    [JsonStringEnumMemberName("COMPLETE_TRIP")]
    CompleteTrip,
    [JsonStringEnumMemberName("CONTINUE_TRIP")]
    ContinueTrip
}
