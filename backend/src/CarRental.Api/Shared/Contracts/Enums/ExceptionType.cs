using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<ExceptionType>))]
public enum ExceptionType
{
    [JsonStringEnumMemberName("RENTER_NO_SHOW")]
    RenterNoShow,
    [JsonStringEnumMemberName("OWNER_NO_SHOW")]
    OwnerNoShow,
    [JsonStringEnumMemberName("VEHICLE_MISMATCH")]
    VehicleMismatch,
    [JsonStringEnumMemberName("COLLATERAL_UNAVAILABLE")]
    CollateralUnavailable,
    [JsonStringEnumMemberName("VEHICLE_UNAVAILABLE")]
    VehicleUnavailable,
    [JsonStringEnumMemberName("ELIGIBILITY_FAILED")]
    EligibilityFailed,
    [JsonStringEnumMemberName("TRIP_OVERDUE")]
    TripOverdue,
    [JsonStringEnumMemberName("TRIP_EARLY_END")]
    TripEarlyEnd,
    [JsonStringEnumMemberName("FALSE_TRIP_STATUS")]
    FalseTripStatus,
    [JsonStringEnumMemberName("OTHER")]
    Other,
    [JsonStringEnumMemberName("VEHICLE_DAMAGE")]
    VehicleDamage,
    [JsonStringEnumMemberName("COLLATERAL_NOT_RETURNED")]
    CollateralNotReturned
}
