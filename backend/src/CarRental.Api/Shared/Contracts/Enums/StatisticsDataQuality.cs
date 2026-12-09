using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<StatisticsDataQuality>))]
public enum StatisticsDataQuality
{
    [JsonStringEnumMemberName("COMPLETE")]
    Complete,
    [JsonStringEnumMemberName("INSUFFICIENT_HISTORY")]
    InsufficientHistory
}
