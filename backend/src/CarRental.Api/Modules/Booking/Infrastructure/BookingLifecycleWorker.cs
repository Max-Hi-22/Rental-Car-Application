using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Booking.Infrastructure;
// Off by default until migrations and cross-module dependencies are ready.
public sealed class BookingLifecycleWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<BookingLifecycleWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("Booking:EnableLifecycleWorker")) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = scope.ServiceProvider.GetRequiredService<IClock>().UtcNow;
                var ids = await db.ScheduledJobs.AsNoTracking().Where(x => BookingScheduledLifecycle.JobTypes.Contains(x.JobType) && x.DueAt <= now &&
                    (x.NextAttemptAt == null || x.NextAttemptAt <= now) && (x.Status == "PENDING" || (x.Status == "RUNNING" && x.LeasedUntil <= now)))
                    .OrderBy(x => x.DueAt).ThenBy(x => x.Id).Select(x => x.Id).Take(50).ToListAsync(stoppingToken);
                foreach (var id in ids) await RunOneAsync(id, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) { logger.LogWarning(ex, "Booking lifecycle poll failed; retrying."); }
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }
    private async Task RunOneAsync(Guid id, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var job = await db.ScheduledJobs.SingleOrDefaultAsync(x => x.Id == id, ct);
        var now = clock.UtcNow;
        if (job is null || job.DueAt > now || job.NextAttemptAt > now ||
            (job.Status != "PENDING" && !(job.Status == "RUNNING" && job.LeasedUntil <= now))) return;
        var lease = now.AddMinutes(2);
        job.Status = "RUNNING"; job.LeasedUntil = lease; job.AttemptCount++;
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { return; }
        db.ChangeTracker.Clear();
        try { await scope.ServiceProvider.GetRequiredService<BookingScheduledLifecycle>().ProcessAsync(id, lease, ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Booking job {JobId} failed; lease will retry.", id);
            db.ChangeTracker.Clear();
            var retry = await db.ScheduledJobs.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (retry is null || retry.Status != "RUNNING" || retry.LeasedUntil != lease) return;
            retry.Status = "PENDING"; retry.LeasedUntil = null; retry.NextAttemptAt = clock.UtcNow.AddSeconds(30);
            retry.LastError = ex.GetType().Name;
            try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { }
        }
    }
}
