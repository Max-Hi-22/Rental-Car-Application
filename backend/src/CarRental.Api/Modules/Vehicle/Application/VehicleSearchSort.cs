using CarRental.Api.Shared.Contracts;

namespace CarRental.Api.Modules.Vehicle.Application;

public static class VehicleSearchSort
{
    public static void Validate(string? sortBy)
    {
        if (sortBy is not (null or "createdAt" or "hourlyRate" or "dailyRate" or "hourlyRateDesc" or "dailyRateDesc" or "averageRating"))
            throw new VehicleException("INVALID_SORT", 400);
    }

    // The caller supplies rows in CreatedAt descending order; LINQ sorting is stable.
    public static IEnumerable<VehicleSummaryDto> Apply(IEnumerable<VehicleSummaryDto> rows, string? sortBy)
    {
        Validate(sortBy);
        return sortBy switch
        {
            "hourlyRate" => rows.OrderBy(x => x.HourlyRate),
            "dailyRate" => rows.OrderBy(x => x.DailyRate),
            "hourlyRateDesc" => rows.OrderByDescending(x => x.HourlyRate),
            "dailyRateDesc" => rows.OrderByDescending(x => x.DailyRate),
            "averageRating" => rows.OrderBy(x => x.AverageRating == null).ThenByDescending(x => x.AverageRating),
            _ => rows
        };
    }
}
