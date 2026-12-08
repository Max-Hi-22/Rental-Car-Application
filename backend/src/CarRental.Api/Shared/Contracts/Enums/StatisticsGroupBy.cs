using System.Text.Json.Serialization;

namespace CarRental.Api.Shared.Contracts.Enums;

[JsonConverter(typeof(StrictWireEnumConverter<StatisticsGroupBy>))]
public enum StatisticsGroupBy
{
    [JsonStringEnumMemberName("DAY")]
    Day,
    [JsonStringEnumMemberName("MONTH")]
    Month,
    [JsonStringEnumMemberName("YEAR")]
    Year
}
