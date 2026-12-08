using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Booking.Application;
public sealed record CancelBookingRequest(string? Reason, long? AcceptedFeeAmount, string EstimatePolicyVersion, bool AcknowledgeProvisional);
public sealed class BookingCancellationService(AppDbContext db, IServiceProvider services, BookingLifecycleStore store, IUnitOfWork uow, IClock clock)
{
    private T Require<T>() where T : class => services.GetService<T>() ?? throw new BookingRequestException("DEPENDENCY_UNAVAILABLE", 503);
    public async Task<CancellationEstimateDto> EstimateAsync(Guid id, Guid actor, CancellationToken ct)
    {
        var b = await store.FindAsync(id, ct);
        var now = clock.UtcNow;
        var reason = BookingLifecyclePolicy.CancellationReason(b, actor, now);
        if (await store.BlockedAsync(id, ct)) throw new BookingRequestException("BLOCKING_EXCEPTION", 409);
        var estimate = await Require<IPaymentQuoteService>().GetCancellationEstimateAsync(id, reason, now, ct);
        if (estimate.BookingId != id || estimate.CancellationPolicyVersion != b.CancellationPolicyVersion)
            throw new BookingRequestException("CANCELLATION_ESTIMATE_INVALID", 503);
        return estimate;
    }
    public async Task CancelAsync(Guid id, Guid actor, CancelBookingRequest request, CancellationToken ct)
    {
        var text = request.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1000) throw new BookingRequestException("INVALID_CANCELLATION_REASON", 400);
        var candidate = await store.FindAsync(id, ct);
        if (actor == Guid.Empty || (actor != candidate.OwnerId && actor != candidate.RenterId)) throw new BookingRequestException("BOOKING_NOT_FOUND", 404);
        await uow.ExecuteAsync(async token =>
        {
            await store.LockVehicleAsync(candidate, token);
            await store.LockIdsAsync("booking", [id], token);
            var b = await store.LoadAsync(candidate, token);
            var previous = await db.Set<BookingCancellation>().AsNoTracking().SingleOrDefaultAsync(x => x.BookingId == id, token);
            if (previous is not null && b.BookingStatus == BookingStatus.Cancelled)
            {
                if (previous.ActorId == actor && previous.Reason == text && previous.PolicyVersion == request.EstimatePolicyVersion) return true;
                throw new BookingRequestException("BOOKING_ALREADY_CANCELLED", 409);
            }
            var reason = BookingLifecyclePolicy.CancellationReason(b, actor, clock.UtcNow);
            if (await store.BlockedAsync(id, token)) throw new BookingRequestException("BLOCKING_EXCEPTION", 409);
            var release = BookingLifecyclePolicy.CancellationRelease(b, reason);
            if (release.HasValue) await store.LockIdsAsync("promotion", [b.PromotionId!.Value], token);
            await store.LockIdsAsync("payment", [id], token);
            var now = clock.UtcNow;
            reason = BookingLifecyclePolicy.CancellationReason(b, actor, now);
            // Local Payment read only: no gateway calls, no financial formulas in Booking.
            var estimate = await Require<IPaymentQuoteService>().GetCancellationEstimateAsync(id, reason, now, token);
            if (!BookingLifecyclePolicy.MatchesEstimate(b, estimate, request.EstimatePolicyVersion, request.AcceptedFeeAmount, request.AcknowledgeProvisional))
                throw new BookingRequestException("CANCELLATION_ESTIMATE_CHANGED", 409);
            // The estimate was calculated for the exact cancellation timestamp persisted below.
            // If evaluation crossed the trip start, don't commit a normal cancellation.
            BookingLifecyclePolicy.CancellationReason(b, actor, clock.UtcNow);
            var prior = b.BookingStatus;
            var cancellation = new BookingCancellation { Id = Guid.NewGuid(), BookingId = id, ActorId = actor, CancellationReasonCode = reason,
                Reason = text, PreviousStatus = prior, CancelledAt = now, CreatedAt = now, PolicyVersion = estimate.CancellationPolicyVersion, FeeRateBps = estimate.FeeRateBps };
            b.CancelledAt = now; b.CancellationReasonCode = reason;
            store.Transition(b, BookingStatus.Cancelled, actor == b.RenterId ? TransitionSource.Renter : TransitionSource.Owner,
                WireEnum<CancellationReasonCode>.Format(reason), now, now, actor, text);
            BookingLifecycleStore.Release(await store.ReservationAsync(id, token), now);
            if (release.HasValue) await Require<IPromotionRedemptionService>().ReleaseAsync(id, release.Value, token);
            db.Set<BookingCancellation>().Add(cancellation);
            var instruction = new BookingCancellationInstructionDto(id, cancellation.Id, actor, reason, now, estimate.CancellationPolicyVersion, estimate.FeeRateBps, prior, b.StateVersion);
            store.Event(id, "BOOKING_CANCELLED", instruction, now);
            return true;
        }, ct);
    }
}
