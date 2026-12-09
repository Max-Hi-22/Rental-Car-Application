using System.Text.Json;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Infrastructure;

// Consumes the events that Booking writes to the outbox and applies them to Payment.
public sealed class PaymentInboxWorker(
    IServiceScopeFactory scopes, ILogger<PaymentInboxWorker> logger) : BackgroundService
{
    private const string Consumer = "payment";
    private const string BookingCancelled = "BOOKING_CANCELLED";
    private const string TripCompleted = "TRIP_COMPLETED";
    private const string ExceptionChanged = "BOOKING_EXCEPTION_CHANGED";

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);
    private static readonly string[] EventTypes = [BookingCancelled, TripCompleted, ExceptionChanged];
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
                logger.LogWarning(ex, "Payment inbox worker cycle failed.");
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        List<Guid> ids;
        using (var scope = scopes.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            ids = await db.OutboxMessages.AsNoTracking()
                .Where(m => EventTypes.Contains(m.EventType)
                    && !db.ProcessedEvents.Any(p => p.Consumer == Consumer && p.EventId == m.Id))
                .OrderBy(m => m.OccurredAt)
                .Select(m => m.Id)
                .Take(20)
                .ToListAsync(cancellationToken);
        }

        foreach (var id in ids)
        {
            // A fresh scope per message keeps tracked entities from leaking between events.
            using var scope = scopes.CreateScope();
            try
            {
                await HandleAsync(scope.ServiceProvider, id, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                // The event stays unprocessed and is retried on the next cycle.
                logger.LogWarning(ex, "Event {EventId} was not applied to Payment.", id);
            }
        }
    }

    private static async Task HandleAsync(
        IServiceProvider services, Guid eventId, CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var clock = services.GetRequiredService<IClock>();
        var payments = services.GetRequiredService<IPaymentBookingService>();

        var message = await db.OutboxMessages.AsNoTracking()
            .SingleOrDefaultAsync(m => m.Id == eventId, cancellationToken);
        if (message is null) return;

        switch (message.EventType)
        {
            case BookingCancelled:
                var instruction = JsonSerializer.Deserialize<BookingCancellationInstructionDto>(
                    message.PayloadJson, JsonOptions)
                    ?? throw new InvalidOperationException("Invalid cancellation event.");
                await payments.ProcessCancellationAsync(instruction, cancellationToken);
                break;
            case TripCompleted:
                await payments.OnTripCompletedAsync(message.AggregateId, cancellationToken);
                break;
            case ExceptionChanged:
                await payments.OnExceptionChangedAsync(message.AggregateId, cancellationToken);
                break;
            default:
                return;
        }

        // The handlers above are idempotent, so a crash before this line only causes a safe redelivery.
        db.ChangeTracker.Clear();
        db.ProcessedEvents.Add(new ProcessedEvent
        {
            Consumer = Consumer,
            EventId = eventId,
            ProcessedAt = clock.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}