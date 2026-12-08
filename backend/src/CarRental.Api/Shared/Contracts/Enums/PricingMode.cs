using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PricingMode>))]
public enum PricingMode
{
    [JsonStringEnumMemberName("HOURLY")]
    Hourly,
    [JsonStringEnumMemberName("DAILY")]
    Daily
}
