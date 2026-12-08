using System.Security.Cryptography;
using System.Text.Json;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Booking.Application;

public sealed class BookingOwnerService(AppDbContext db, IServiceProvider services, IClock clock,
    IUnitOfWork unitOfWork, ISharedLock locks, IVehicleScheduleLock scheduleLock, IBookingOccupancyReader occupancy)
{
    private T Require<T>() where T : class => services.GetService<T>()
        ?? throw new BookingRequestException("DEPENDENCY_UNAVAILABLE", 503);

    public async Task RespondAsync(Guid ownerId, Guid bookingId, bool accept, string? reason, string? idempotencyKey, CancellationToken ct)
    {
        if (ownerId == Guid.Empty || bookingId == Guid.Empty)
            throw new BookingRequestException("BOOKING_NOT_FOUND", 404);
        var operation = accept ? "booking.accept" : "booking.reject";
        var key = accept || idempotencyKey is not null ? BookingRequestPolicy.NormalizeKey(idempotencyKey) : null;
        var cleanReason = accept ? null : BookingResponsePolicy.NormalizeRejectReason(reason);
        var hash = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { bookingId, reason = cleanReason }));
        var candidate = await db.Set<RentalBooking>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == bookingId && x.OwnerId == ownerId, ct)
            ?? throw new BookingRequestException("BOOKING_NOT_FOUND", 404);

        await unitOfWork.ExecuteAsync(async token =>
        {
            foreach (var account in new[] { ownerId, candidate.RenterId }.Distinct().OrderBy(x => x.ToString("D"), StringComparer.Ordinal))
                await locks.AcquireAsync($"account:{account:D}", token);
            await scheduleLock.AcquireAsync(candidate.VehicleIdentityId, token);
            await locks.AcquireAsync($"booking:{bookingId:D}", token);
            var booking = await db.Set<RentalBooking>().SingleOrDefaultAsync(x => x.Id == bookingId && x.OwnerId == ownerId, token)
                ?? throw new BookingRequestException("BOOKING_NOT_FOUND", 404);
            if (booking.VehicleIdentityId != candidate.VehicleIdentityId || booking.RenterId != candidate.RenterId)
                throw new BookingRequestException("BOOKING_CHANGED", 409);
            if (key is not null)
            {
                var replay = await db.IdempotencyKeys.AsNoTracking().SingleOrDefaultAsync(x => x.AccountId == ownerId && x.Operation == operation && x.Key == key, token);
                if (replay is not null)
                {
                    if (!CryptographicOperations.FixedTimeEquals(replay.RequestHash, hash))
                        throw new BookingRequestException("IDEMPOTENCY_PAYLOAD_MISMATCH", 409);
                    if (replay.ResourceId != bookingId || replay.ResultStatus != 200)
                        throw new BookingRequestException("BOOKING_REQUEST_PROCESSING", 409);
                    return true;
                }
            }
            var now = clock.UtcNow;
            // A repeated reject without a key is safe only if the recorded reason is identical.
            if (!accept && key is null && booking.BookingStatus == BookingStatus.Rejected && booking.TransitionSource == TransitionSource.Owner)
            {
                var priorReason = await db.Set<BookingStatusHistory>().Where(x => x.BookingId == bookingId && x.StateVersion == booking.StateVersion)
                    .Select(x => x.Reason).SingleOrDefaultAsync(token);
                if (priorReason == cleanReason) return true;
            }
            BookingResponsePolicy.EnsureOwnerCanRespond(booking, ownerId, now);
            var accountReader = Require<IAccountEligibilityService>();
            var owner = await accountReader.GetOwnerEligibilityAsync(ownerId, token);
            if (!owner.IsEligible) throw new BookingRequestException(owner.ReasonCode ?? "OWNER_NOT_ELIGIBLE", 403);
            if (accept)
            {
                var vehicleReader = Require<IVehicleBookingReader>();
                var vehicle = await vehicleReader.GetVehicleBookingInfoAsync(booking.VehicleId, token);
                if (vehicle.VehicleId != booking.VehicleId || vehicle.VehicleIdentityId != booking.VehicleIdentityId || vehicle.OwnerId != ownerId)
                    throw new BookingRequestException("VEHICLE_CHANGED", 409);
                var renter = await accountReader.GetRentalEligibilityAsync(booking.RenterId, WireEnum<VehicleType>.Format(vehicle.VehicleType), booking.ScheduledEndAt, token);
                if (!renter.IsEligible) throw new BookingRequestException(renter.ReasonCode ?? "RENTER_NOT_ELIGIBLE", 409);
                var eligible = await vehicleReader.CheckVehicleEligibilityAsync(booking.VehicleId, booking.ScheduledStartAt, booking.ScheduledEndAt, false, token);
                if (!eligible.IsEligible) throw new BookingRequestException(eligible.ReasonCode ?? "VEHICLE_UNAVAILABLE", 409);
                var conflict = await occupancy.CheckConflictAsync(booking.VehicleId, booking.ScheduledStartAt, booking.ScheduledEndAt, booking.Id, token);
                if (!conflict.IsAvailable) throw new BookingRequestException(conflict.ReasonCode ?? "VEHICLE_UNAVAILABLE", 409);
                if (await db.Set<BookingReservation>().AnyAsync(x => x.BookingId == booking.Id, token))
                    throw new BookingRequestException("RESERVATION_ALREADY_EXISTS", 409);
                now = clock.UtcNow;
                var hold = BookingResponsePolicy.CreateHold(booking, now);
                db.Set<BookingReservation>().Add(hold);
                booking.AcceptedAt = now;
                booking.HoldExpiresAt = hold.HoldExpiresAt;
                db.ScheduledJobs.Add(new ScheduledJob { JobType = "BOOKING_HOLD_EXPIRY", EntityId = booking.Id,
                    JobKey = $"booking:hold-expiry:{booking.Id:D}", DueAt = hold.HoldExpiresAt!.Value, Status = "PENDING" });
                db.ScheduledJobs.Add(new ScheduledJob { JobType = "BOOKING_PAYMENT_REMINDER", EntityId = booking.Id,
                    JobKey = $"booking:payment-reminder:{booking.Id:D}", DueAt = BookingReminderPolicy.DueAt(hold.HoldExpiresAt.Value, TimeSpan.FromMinutes(15), clock.UtcNow), Status = "PENDING" });
            }
            else
            {
                now = clock.UtcNow;
                BookingResponsePolicy.EnsureOwnerCanRespond(booking, ownerId, now);
                if (booking.PromotionId is Guid promotionId)
                {
                    await locks.AcquireAsync($"promotion:{promotionId:D}", token);
                    now = clock.UtcNow;
                    BookingResponsePolicy.EnsureOwnerCanRespond(booking, ownerId, now);
                    await Require<IPromotionRedemptionService>().ReleaseAsync(booking.Id, PromotionReleaseReason.BookingRejected, token);
                }
                // PENDING has no advance session. Payment derives zero payable on REJECTED;
                // status event remains durable for subsequent Payment consumers.
            }
            var next = accept ? BookingStatus.Accepted : BookingStatus.Rejected;
            if (!BookingRules.CanTransition(booking.BookingStatus, next, TransitionSource.Owner))
                throw new BookingRequestException("BOOKING_STATE_CONFLICT", 409);
            var prior = booking.BookingStatus;
            booking.BookingStatus = next;
            booking.TransitionSource = TransitionSource.Owner;
            booking.StateVersion = checked(booking.StateVersion + 1);
            var reasonCode = accept ? "OWNER_ACCEPTED" : "OWNER_REJECTED";
            db.Set<BookingStatusHistory>().Add(new BookingStatusHistory { Id = Guid.NewGuid(), BookingId = booking.Id,
                PreviousStatus = prior, NewStatus = next, TransitionSource = TransitionSource.Owner, ActorId = ownerId,
                ReasonCode = reasonCode, Reason = cleanReason, EffectiveAt = now, RecordedAt = now, StateVersion = booking.StateVersion });
            db.OutboxMessages.Add(new OutboxMessage { EventType = "BOOKING_STATUS_CHANGED", AggregateId = booking.Id,
                SchemaVersion = 1, OccurredAt = now, NextAttemptAt = now,
                PayloadJson = JsonSerializer.Serialize(new { bookingId = booking.Id, previousStatus = WireEnum<BookingStatus>.Format(prior),
                    newStatus = WireEnum<BookingStatus>.Format(next), version = booking.StateVersion, reasonCode }) });
            if (key is not null)
                db.IdempotencyKeys.Add(new IdempotencyKey { AccountId = ownerId, Operation = operation, Key = key, RequestHash = hash,
                    ResourceId = booking.Id, ResultStatus = 200, CreatedAt = now, ExpiresAt = now.AddDays(7) });
            return true;
        }, ct);
    }
}
