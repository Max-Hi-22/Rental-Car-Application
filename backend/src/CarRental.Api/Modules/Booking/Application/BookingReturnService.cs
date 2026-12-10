using System.Text.Json;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Booking.Application;

public sealed record ConfirmReturnRequest(bool VehicleReceived, bool CollateralReturned, bool DamageReported, string? Reason);

// The owner attests to the physical return; the application never holds or transfers collateral.
public sealed class BookingReturnService(AppDbContext db, BookingLifecycleStore store,
    IUnitOfWork uow, IClock clock, IServiceProvider services)
{
    public async Task ConfirmAsync(Guid bookingId, Guid actor, ConfirmReturnRequest request, CancellationToken ct)
    {
        if (!request.VehicleReceived || (!request.DamageReported && !request.CollateralReturned))
            throw new BookingRequestException("RETURN_CONFIRMATION_REQUIRED", 400);
        var reason = request.DamageReported ? ExceptionPolicy.Reason(request.Reason) : null;
        var candidate = await store.FindAsync(bookingId, ct);
        if (actor == Guid.Empty || candidate.OwnerId != actor)
            throw new BookingRequestException("BOOKING_NOT_FOUND", 404);
        await uow.ExecuteAsync(async token =>
        {
            await store.LockVehicleAsync(candidate, token);
            await store.LockIdsAsync("booking", [bookingId], token);
            var b = await store.LoadAsync(candidate, token);
            await store.LockIdsAsync("payment", [bookingId], token);
            var now = clock.UtcNow;
            // Safe response to a retried normal confirmation; never reapply a damage report.
            if (b.TripFlowVersion >= 2 && b.BookingStatus == BookingStatus.Completed &&
                !request.DamageReported && b.CollateralReturned == true && request.CollateralReturned)
                return true;
            if (!TripReturnPolicy.CanConfirmReturn(b, now, services.GetService<BookingTripSimulation>()?.Enabled == true))
                throw new BookingRequestException("RETURN_NOT_READY", 409);
            var payment = services.GetRequiredService<IPaymentBookingService>();
            if (!TripReturnPolicy.FullyPaid(b, await payment.GetPaymentSummaryAsync(b.Id, token)))
                throw new BookingRequestException("BOOKING_PAYMENT_NOT_ELIGIBLE", 409);
            var reservation = await store.ReservationAsync(b.Id, token);
            if (reservation is null || reservation.ReservationStatus != ReservationStatus.Reserved)
                throw new BookingRequestException("RESERVATION_NOT_FOUND", 409);
            var open = await db.Set<BookingException>().SingleOrDefaultAsync(x => x.BookingId == b.Id &&
                x.ExceptionStatus == BookingExceptionStatus.Open, token);
            if (open is not null)
            {
                var types = await db.Set<BookingExceptionReport>().Where(x => x.ExceptionId == open.Id)
                    .Select(x => x.ExceptionType).ToListAsync(token);
                if (!TripReturnPolicy.CanFinishWithException(open.ExceptionType) || types.Any(t => !TripReturnPolicy.CanFinishWithException(t)))
                    throw new BookingRequestException("BLOCKING_EXCEPTION", 409);
            }
            if (request.DamageReported)
            {
                if (open is null)
                {
                    open = new BookingException { Id = Guid.NewGuid(), BookingId = b.Id,
                        ExceptionType = ExceptionType.VehicleDamage, ExceptionStatus = BookingExceptionStatus.Open,
                        IsBlocking = true, OpenedAt = now };
                    db.Set<BookingException>().Add(open);
                }
                open.IsBlocking = true;
                await store.EnsureSafetyBlockAsync(b, open.Id, now, token);
                db.Set<BookingExceptionReport>().Add(new BookingExceptionReport { Id = Guid.NewGuid(), ExceptionId = open.Id,
                    ReporterId = actor, ExceptionType = ExceptionType.VehicleDamage,
                    Reason = reason!, CreatedAt = now });
                store.Event(b.Id, "BOOKING_EXCEPTION_CHANGED", new { bookingId = b.Id, exceptionId = open.Id,
                    isBlocking = true, resolution = (string?)null, version = b.StateVersion }, now);
            }
            b.ReturnReadyAt ??= now;
            b.CollateralReturned = request.CollateralReturned;
            b.CompletedAt = now;
            // Never shorten the original reservation; late returns extend the 120-minute buffer.
            var until = BookingRules.BlockedUntil(now);
            if (until > reservation.BlockedUntilAt) reservation.BlockedUntilAt = until;
            store.Transition(b, BookingStatus.Completed, TransitionSource.Owner,
                request.DamageReported ? "OWNER_RETURN_WITH_DAMAGE" : "OWNER_RETURN_CONFIRMED", now, now, actor);
            store.Event(b.Id, "TRIP_COMPLETED", new { bookingId = b.Id, completedAt = b.CompletedAt,
                transitionSource = TransitionSource.Owner, version = b.StateVersion }, now);
            db.AuditLogs.Add(new AuditLog { ActorId = actor, Module = "Booking", Action = "CONFIRM_RETURN",
                EntityType = "RentalBooking", EntityId = b.Id, ReasonCode = request.DamageReported ? "RETURN_WITH_DAMAGE" : "COLLATERAL_RETURNED",
                MetadataJson = JsonSerializer.Serialize(new { b.CollateralReturned, request.DamageReported, b.CompletedAt }),
                OccurredAt = now, RecordedAt = now });
            return true;
        }, ct);
    }
}
