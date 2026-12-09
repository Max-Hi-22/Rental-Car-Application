using CarRental.Api.Shared.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CarRental.IntegrationTests;

public sealed class BookingSqlFactAttribute : FactAttribute
{
    public BookingSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CAR_RENTAL_TEST_SQL")))
            Skip = "Set CAR_RENTAL_TEST_SQL to an existing isolated SQL Server test database.";
    }
}
public sealed class BookingSqlIntegrationTests
{
    private static AppDbContext Context(string connection) => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options);
    [Fact]
    public void Model_RegistersBookingAndRedemptionTables()
    {
        using var db = Context("Server=localhost;Database=CarRentalTestUnused;Trusted_Connection=True;TrustServerCertificate=True;");
        var names = db.Model.GetEntityTypes().Select(e => e.GetTableName()).ToHashSet();
        foreach (var name in new[] { "bookings", "booking_reservations", "booking_status_history", "booking_cancellations", "booking_exceptions", "exception_reports", "vehicle_safety_blocks", "vehicle_reviews", "vehicle_review_replies", "review_history", "promotion_redemptions", "promotion_redemption_history" }) Assert.Contains(name, names);
    }
    [BookingSqlFact]
    public async Task SqlServer_ExclusiveLock_RejectsConcurrentHolder_AndReleasesOnRollback()
    {
        var connection = Environment.GetEnvironmentVariable("CAR_RENTAL_TEST_SQL")!;
        var parsed = new SqlConnectionStringBuilder(connection);
        Assert.StartsWith("CarRentalTest", parsed.InitialCatalog);
        await using var first = Context(connection);
        await using var second = Context(connection);
        var key = $"vehicle:{Guid.NewGuid():D}";
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = cts.Token;
        await using var a = await first.Database.BeginTransactionAsync(ct);
        await new SqlSharedLock(first).AcquireAsync(key, ct);
        await using (var b = await second.Database.BeginTransactionAsync(ct))
        {
            await Assert.ThrowsAsync<TimeoutException>(() => new SqlSharedLock(second).AcquireAsync(key, ct));
            await b.RollbackAsync(ct);
        }
        await a.RollbackAsync(ct);
        await using var c = await second.Database.BeginTransactionAsync(ct);
        await new SqlSharedLock(second).AcquireAsync(key, ct);
        await c.RollbackAsync(ct);
    }
}
