using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<CancellationReasonCode>))]
public enum CancellationReasonCode
{
    [JsonStringEnumMemberName("RENTER_REQUEST")]
    RenterRequest,
    [JsonStringEnumMemberName("OWNER_REQUEST")]
    OwnerRequest,
    [JsonStringEnumMemberName("RENTER_NO_SHOW")]
    RenterNoShow,
    [JsonStringEnumMemberName("OWNER_NO_SHOW")]
    OwnerNoShow,
    [JsonStringEnumMemberName("COLLATERAL_UNAVAILABLE")]
    CollateralUnavailable,
    [JsonStringEnumMemberName("VEHICLE_UNAVAILABLE")]
    VehicleUnavailable,
    [JsonStringEnumMemberName("VEHICLE_MISMATCH")]
    VehicleMismatch,
    [JsonStringEnumMemberName("ELIGIBILITY_FAILED")]
    EligibilityFailed,
    [JsonStringEnumMemberName("NO_FAULT")]
    NoFault,
    [JsonStringEnumMemberName("ADMIN_CORRECTION")]
    AdminCorrection
}
