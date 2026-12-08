using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<PromotionScope>))]
public enum PromotionScope
{
    [JsonStringEnumMemberName("ALL_PLATFORM")]
    AllPlatform,
    [JsonStringEnumMemberName("ALL_OWNER_VEHICLES")]
    AllOwnerVehicles,
    [JsonStringEnumMemberName("SELECTED_VEHICLES")]
    SelectedVehicles
}
