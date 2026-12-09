using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class PaymentRefundWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<PaymentRefundWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunBatchAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Payment refund worker iteration failed.");
            }

            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task RunBatchAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var refundService = scope.ServiceProvider.GetRequiredService<PaymentRefundService>();
        var bookingService = scope.ServiceProvider.GetRequiredService<PaymentBookingService>();

        var pendingRefundIds = await db.Set<Refund>().AsNoTracking()
            .Where(r => r.RefundStatus == RefundStatus.Pending)
            .OrderBy(r => r.CreatedAt)
            .Select(r => r.Id)
            .Take(25)
            .ToListAsync(cancellationToken);

        foreach (var id in pendingRefundIds)
            await refundService.ProcessRefundAsync(id, cancellationToken);

        var staleBefore = DateTimeOffset.UtcNow.AddMinutes(-2);
        var unknownRefundIds = await db.Set<Refund>().AsNoTracking()
            .Where(r => r.RefundStatus == RefundStatus.Unknown ||
                (r.RefundStatus == RefundStatus.Pending && db.Set<RefundAttempt>().Any(a =>
                    a.RefundId == r.Id && a.RequestedAt <= staleBefore &&
                    (a.AttemptStatus == RefundStatus.Pending || a.AttemptStatus == RefundStatus.Unknown))))
            .OrderBy(r => r.CreatedAt)
            .Select(r => r.Id)
            .Take(25)
            .ToListAsync(cancellationToken);

        foreach (var id in unknownRefundIds)
            await refundService.ReconcileRefundAsync(id, cancellationToken);

        var pendingCancellationBookings = await db.Set<CancellationSettlement>().AsNoTracking()
            .Where(s => s.ReconciliationPending)
            .Select(s => s.BookingId)
            .Take(25)
            .ToListAsync(cancellationToken);

        foreach (var bookingId in pendingCancellationBookings)
            await bookingService.TryCompletePendingCancellationSettlementAsync(bookingId, cancellationToken);
    }
}