using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<ReviewModerationStatus>))]
public enum ReviewModerationStatus
{
    [JsonStringEnumMemberName("VISIBLE")]
    Visible,
    [JsonStringEnumMemberName("HIDDEN")]
    Hidden
}
