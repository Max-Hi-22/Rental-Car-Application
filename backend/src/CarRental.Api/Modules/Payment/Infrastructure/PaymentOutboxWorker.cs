using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Infrastructure;

// Re-delivers verified advance payments that Booking has not processed yet.
public sealed class PaymentOutboxWorker(
    IServiceScopeFactory scopes, ILogger<PaymentOutboxWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);
    // Leave a fresh event to the immediate delivery attempt.
    private static readonly TimeSpan MinimumAge = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(Interval, stoppingToken);
                await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Payment outbox worker cycle failed.");
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        List<Guid> ids;
        List<Guid> refundIds;
        using (var scope = scopes.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var clock = scope.ServiceProvider.GetRequiredService<IClock>();
            var cutoff = clock.UtcNow - MinimumAge;
            ids = await db.OutboxMessages.AsNoTracking()
                .Where(m => m.EventType == "ADVANCE_VERIFIED" && m.ProcessedAt == null && m.OccurredAt <= cutoff)
                .OrderBy(m => m.OccurredAt)
                .Select(m => m.Id)
                .Take(20)
                .ToListAsync(cancellationToken);
            refundIds = await db.Set<Refund>().AsNoTracking()
                .Where(r => r.RefundStatus == RefundStatus.Pending)
                .OrderBy(r => r.Id)
                .Select(r => r.Id)
                .Take(20)
                .ToListAsync(cancellationToken);
        }

        foreach (var id in ids)
        {
            // A fresh scope per message keeps tracked entities from leaking between deliveries.
            using var scope = scopes.CreateScope();
            var results = scope.ServiceProvider.GetRequiredService<PaymentGatewayResultService>();
            await results.TryDeliverAsync(id, cancellationToken);
        }
        foreach (var refundId in refundIds)
        {
            using var scope = scopes.CreateScope();
            var refunds = scope.ServiceProvider.GetRequiredService<PaymentRefundService>();
            try
            {
                await refunds.ProcessRefundAsync(refundId, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Refund {RefundId} was not processed.", refundId);
            }
        }
    }
}