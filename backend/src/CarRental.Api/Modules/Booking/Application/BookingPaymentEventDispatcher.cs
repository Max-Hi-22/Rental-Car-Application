using System.Text.Json;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Persistence;

namespace CarRental.Api.Modules.Booking.Application;

/// <summary>
/// Integration adapter for the shared outbox consumer. The caller must deliver at least once,
/// use a single agreed consumer identity, and persist its processed marker only after success.
/// Payment must implement durable idempotency; never call this inside a Booking transaction.
/// No gateway calls or financial policy are implemented here.
/// </summary>
public sealed class BookingPaymentEventDispatcher(IPaymentBookingService payment)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<bool> DispatchAsync(OutboxMessage message, CancellationToken ct)
    {
        if (message.EventType is not ("BOOKING_CANCELLED" or "TRIP_COMPLETED" or "BOOKING_EXCEPTION_CHANGED"))
            return false;
        if (message.SchemaVersion != 1 || message.AggregateId == Guid.Empty)
            throw new InvalidOperationException("Unsupported booking event envelope.");

        using var json = JsonDocument.Parse(message.PayloadJson);
        if (!json.RootElement.TryGetProperty("bookingId", out var id) || !id.TryGetGuid(out var bookingId) || bookingId != message.AggregateId)
            throw new InvalidOperationException("Booking event aggregate mismatch.");

        switch (message.EventType)
        {
            case "BOOKING_CANCELLED":
                var instruction = json.RootElement.Deserialize<BookingCancellationInstructionDto>(JsonOptions)
                    ?? throw new InvalidOperationException("Missing cancellation instruction.");
                if (instruction.CancellationId == Guid.Empty || instruction.StateVersion < 1)
                    throw new InvalidOperationException("Incomplete cancellation instruction.");
                await payment.ProcessCancellationAsync(instruction, ct);
                break;
            case "TRIP_COMPLETED":
                await payment.OnTripCompletedAsync(bookingId, ct);
                break;
            case "BOOKING_EXCEPTION_CHANGED":
                await payment.OnExceptionChangedAsync(bookingId, ct);
                break;
        }
        return true;
    }
}
