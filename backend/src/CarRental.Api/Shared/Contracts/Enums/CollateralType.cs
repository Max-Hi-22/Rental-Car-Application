using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<CollateralType>))]
public enum CollateralType
{
    [JsonStringEnumMemberName("CASH_15M")]
    Cash15M,
    [JsonStringEnumMemberName("MOTORBIKE_REGISTRATION_15M_PLUS")]
    MotorbikeRegistration15MPlus
}
