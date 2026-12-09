using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Infrastructure;

// Completes simulated cash payments once their due time has passed.
public sealed class PaymentCashWorker(
    IServiceScopeFactory scopes, ILogger<PaymentCashWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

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
                logger.LogWarning(ex, "Payment cash worker cycle failed.");
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        List<Guid> ids;
        using (var scope = scopes.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var clock = scope.ServiceProvider.GetRequiredService<IClock>();
            var now = clock.UtcNow;
            ids = await db.Set<PaymentSession>().AsNoTracking()
                .Where(s => s.PaymentMethod == PaymentMethod.CashSimulated
                    && s.SessionStatus == PaymentSessionStatus.Pending
                    && s.CashDueAt != null && s.CashDueAt <= now)
                .OrderBy(s => s.CashDueAt)
                .Select(s => s.Id)
                .Take(20)
                .ToListAsync(cancellationToken);
        }

        foreach (var id in ids)
        {
            using var scope = scopes.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<PaymentRemainingService>();
            try
            {
                await service.CompleteCashSessionAsync(id, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Cash session {SessionId} was not completed.", id);
            }
        }
    }
}