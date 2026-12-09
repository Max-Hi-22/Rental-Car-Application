using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Modules.Booking.Application;
public static class BookingLifecyclePolicy
{
    public static bool WasOnTime(RentalBooking b, VerifiedPaymentEventDto e) =>
        e.BookingId == b.Id && e.TransactionId != Guid.Empty && e.SessionId != Guid.Empty &&
        b.AcceptedAt is { } accepted && b.HoldExpiresAt is { } hold &&
        e.Amount == b.AdvancePaymentAmount && e.Amount > 0 && e.GatewayPaidAt >= accepted &&
        e.GatewayPaidAt <= e.SessionExpiresAt && e.GatewayPaidAt <= hold && e.GatewayPaidAt <= e.VerifiedAt;

    public static PaymentApplicationDecision DecideAdvance(RentalBooking b, VerifiedPaymentEventDto e,
        DateTimeOffset now, bool blocking, bool held, BookingStatus? cancelledFrom)
    {
        if (!WasOnTime(b, e) || e.VerifiedAt > now) return PaymentApplicationDecision.RefundUnapplied;
        // Payment owns cancellation-only eligibility and fees; never reactivate a terminal booking.
        if (b.BookingStatus == BookingStatus.Cancelled && cancelledFrom == BookingStatus.Accepted &&
            b.ConfirmedAt is null && b.CancelledAt is { } cancelled && e.GatewayPaidAt <= cancelled)
            return PaymentApplicationDecision.ReconcileCancellation;
        if (b.BookingStatus == BookingStatus.Accepted && !blocking && held &&
            now < BookingRules.ReconciliationDeadline(b.HoldExpiresAt!.Value, b.ScheduledStartAt))
            return PaymentApplicationDecision.Apply;
        return PaymentApplicationDecision.RefundUnapplied;
    }
    // Unknown, success, malformed payloads and unrecognized codes never authorize early expiry.
    public static bool IsDefinitivelyUnpaid(ReconciliationResultDto result) =>
        result.Status == ReconciliationStatuses.DefinitiveUnpaid &&
        result.TransactionId is null && result.GatewayPaidAt is null;

    public static bool HasReachedExpiry(RentalBooking b, DateTimeOffset now, bool definitiveUnpaid) => b.BookingStatus switch
    {
        BookingStatus.Pending => now >= b.ResponseDeadlineAt,
        BookingStatus.Accepted when b.HoldExpiresAt is { } hold => now >= hold &&
            (definitiveUnpaid || now >= BookingRules.ReconciliationDeadline(hold, b.ScheduledStartAt)),
        _ => false
    };
    public static CancellationReasonCode CancellationReason(RentalBooking b, Guid actor, DateTimeOffset now)
    {
        if (actor == Guid.Empty || (actor != b.RenterId && actor != b.OwnerId)) throw new BookingRequestException("BOOKING_NOT_FOUND", 404);
        if (!BookingRules.CanCancelNormally(b.BookingStatus, actor == b.RenterId, now, b.ScheduledStartAt))
            throw new BookingRequestException("BOOKING_CANNOT_CANCEL", 409);
        return actor == b.RenterId ? CancellationReasonCode.RenterRequest : CancellationReasonCode.OwnerRequest;
    }
    public static PromotionReleaseReason? CancellationRelease(RentalBooking b, CancellationReasonCode reason) =>
        b.PromotionId is null ? null : b.ConfirmedAt is null ? PromotionReleaseReason.PreConfirmCancelled :
        reason == CancellationReasonCode.OwnerRequest ? PromotionReleaseReason.OwnerFault : null;
    public static bool MatchesEstimate(RentalBooking b, CancellationEstimateDto estimate, string policy, long? fee, bool provisional) =>
        estimate.BookingId == b.Id && estimate.CanCancel && policy == b.CancellationPolicyVersion &&
        estimate.CancellationPolicyVersion == policy && estimate.FeeRateBps is >= 0 and <= 10000 &&
        (fee == estimate.CancellationFeeAmount || (fee is null && estimate.CancellationFeeAmount == 0)) && (!estimate.IsProvisional || provisional);
}
