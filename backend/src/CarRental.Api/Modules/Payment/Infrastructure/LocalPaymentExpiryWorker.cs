using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Infrastructure;

// Expire only locally created QR intents. Never query or alter a real VNPAY intent.
public sealed class LocalPaymentExpiryWorker(IServiceScopeFactory scopes,
    ILogger<LocalPaymentExpiryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                List<Guid> ids;
                using (var scope = scopes.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var now = scope.ServiceProvider.GetRequiredService<IClock>().UtcNow;
                    ids = await db.Set<PaymentSession>().AsNoTracking()
                        .Where(s => s.MerchantReference.StartsWith(LocalPaymentSimulation.Prefix)
                            && (s.SessionStatus == PaymentSessionStatus.Closed ||
                                ((s.SessionStatus == PaymentSessionStatus.Pending || s.SessionStatus == PaymentSessionStatus.Unknown) && s.ExpiresAt <= now)))
                        .OrderBy(s => s.ExpiresAt).Select(s => s.Id).Take(20).ToListAsync(stoppingToken);
                }
                foreach (var id in ids)
                {
                    using var scope = scopes.CreateScope();
                    await scope.ServiceProvider.GetRequiredService<PaymentGatewayResultService>().ExpireLocalAsync(id, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogWarning(ex, "Local payment expiry cycle failed."); }
        }
    }
}
