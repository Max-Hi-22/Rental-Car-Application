using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Infrastructure;

// Sends in-app reminders for remaining balances that stay unpaid after a trip completes.
public sealed class PaymentReminderWorker(
    IServiceScopeFactory scopes, ILogger<PaymentReminderWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);
    private const string ReminderType = "PAYMENT_BALANCE_REMINDER";
    private const string OverdueType = "PAYMENT_BALANCE_OVERDUE";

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
                logger.LogWarning(ex, "Payment reminder worker cycle failed.");
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        List<Guid> bookingIds;
        using (var scope = scopes.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            // Candidates: a remaining obligation with nothing applied yet.
            bookingIds = await db.Set<PaymentRecord>().AsNoTracking()
                .Where(p => p.PaymentKind == PaymentKind.Remaining
                    && p.AppliedAmount == 0
                    && p.PaymentRecordStatus != PaymentRecordStatus.Closed)
                .Select(p => p.BookingId)
                .Take(100)
                .ToListAsync(cancellationToken);
        }

        foreach (var bookingId in bookingIds)
        {
            using var scope = scopes.CreateScope();
            try
            {
                await RemindAsync(scope.ServiceProvider, bookingId, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Reminder for booking {BookingId} failed.", bookingId);
            }
        }
    }

    private static async Task RemindAsync(
        IServiceProvider services, Guid bookingId, CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var clock = services.GetRequiredService<IClock>();
        var bookings = services.GetRequiredService<IBookingPaymentReader>();

        var snapshot = await bookings.GetBookingFinancialSnapshotAsync(bookingId, cancellationToken);
        if (snapshot.BookingStatus != BookingStatus.Completed || snapshot.CompletedAt is not { } completedAt)
            return;

        var now = clock.UtcNow;
        var stage = BalanceReminderPolicy.GetStage(completedAt, now);
        if (stage == BalanceReminderStage.None) return;

        var type = stage == BalanceReminderStage.Overdue ? OverdueType : ReminderType;
        var title = stage == BalanceReminderStage.Overdue
            ? "Khoản thanh toán còn lại đã quá hạn"
            : "Nhắc thanh toán khoản còn lại";
        var message = $"Bạn còn {snapshot.RemainingRentalFee:N0} VND chưa thanh toán cho chuyến thuê đã hoàn thành.";

        // The event id is the booking id, so each stage is sent once per recipient.
        var exists = await db.Notifications.AnyAsync(n =>
            n.RecipientId == snapshot.RenterId && n.EventId == bookingId && n.NotificationType == type,
            cancellationToken);
        if (exists) return;

        db.Notifications.Add(new Notification
        {
            RecipientId = snapshot.RenterId,
            EventId = bookingId,
            NotificationType = type,
            Title = title,
            Message = message,
            EntityType = "BOOKING",
            EntityId = bookingId,
            CreatedAt = now
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}