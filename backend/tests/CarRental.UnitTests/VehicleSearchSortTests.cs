using CarRental.Api.Modules.Vehicle.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.UnitTests;

public sealed class VehicleSearchSortTests
{
    private static VehicleSummaryDto Vehicle(string model, long hourly, long daily, decimal? rating) =>
        new(Guid.NewGuid(), "Demo", model, 2025, VehicleType.Sedan, TransmissionType.Automatic,
            5, hourly, daily, "79", "Quận 7", null, rating, 0, null, 0);

    [Theory]
    [InlineData("dailyRate", "B,C,A")]
    [InlineData("dailyRateDesc", "A,C,B")]
    [InlineData("hourlyRate", "C,A,B")]
    [InlineData("hourlyRateDesc", "B,A,C")]
    [InlineData("averageRating", "C,A,B")]
    [InlineData("createdAt", "A,B,C")]
    [InlineData(null, "A,B,C")]
    public void OrdersAllRowsBeforePagination(string? sort, string expected)
    {
        VehicleSummaryDto[] rows = [Vehicle("A", 100000, 900000, 4), Vehicle("B", 200000, 500000, null), Vehicle("C", 50000, 700000, 5)];
        var sorted = VehicleSearchSort.Apply(rows, sort).Select(x => x.Model).ToArray();
        Assert.Equal(expected.Split(','), sorted);
        Assert.Equal(expected.Split(',')[1], sorted.Skip(1).Take(1).Single());
    }

    [Fact]
    public void InvalidSortStillRejected() => Assert.Throws<VehicleException>(() => VehicleSearchSort.Validate("unknown"));
}
