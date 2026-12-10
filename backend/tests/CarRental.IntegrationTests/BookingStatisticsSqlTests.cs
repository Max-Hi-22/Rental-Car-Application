using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Statistics.Infrastructure.Overview;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CarRental.IntegrationTests;

public sealed class BookingStatisticsSqlTests
{
    [BookingSqlFact]
    public async Task ReadOnlyReportFiltersOwnerAndVehicleAtSqlServer()
    {
        var connection = Environment.GetEnvironmentVariable("CAR_RENTAL_TEST_SQL")!;
        Assert.StartsWith("CarRentalTest", new SqlConnectionStringBuilder(connection).InitialCatalog);
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options);
        var reader = new BookingStatisticsReader(db);
        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(7)).DateTime);
        var filter = new StatisticsFilterDto(today.AddDays(-365), today, StatisticsGroupBy.Month, null, null);
        var admin = new StatisticsScopeDto(Guid.NewGuid(), true, null);
        var all = await reader.ReadAsync(filter, admin, now, default);
        var actor = Guid.NewGuid();
        var empty = await reader.ReadAsync(filter, new(actor, false, actor), now, default);
        Assert.Empty(empty.Bookings); Assert.Empty(empty.Events); Assert.Empty(empty.Cancellations);
        var sample = await db.Set<RentalBooking>().AsNoTracking().Where(b => b.CreatedAt >= BookingStatisticsAggregation.Midnight(filter.FromDate) && b.CreatedAt <= now).FirstOrDefaultAsync();
        if (sample is null) return; // still exercised translation; populated DB needed to exercise positive owner isolation
        var owned = await reader.ReadAsync(filter, new(sample.OwnerId, false, sample.OwnerId), now, default);
        var adminOwner = await reader.ReadAsync(filter with { OwnerId = sample.OwnerId }, admin, now, default);
        Assert.Contains(owned.Bookings, b => b.Id == sample.Id);
        Assert.Equal(owned.Bookings.Select(b => b.Id).OrderBy(id => id), adminOwner.Bookings.Select(b => b.Id).OrderBy(id => id));
        Assert.All(owned.Bookings, b => Assert.Contains(all.Bookings, x => x.Id == b.Id));
        var oneVehicle = await reader.ReadAsync(filter with { VehicleId = sample.VehicleId }, new(sample.OwnerId, false, sample.OwnerId), now, default);
        Assert.All(oneVehicle.Bookings, b => Assert.Equal(sample.VehicleId, b.VehicleId));
    }
}
