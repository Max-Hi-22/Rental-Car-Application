using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed record CancellationFacts(
    long EligibleAdvanceAmount,
    long CancellationFeeAmount,
    long OrdinaryRefundAmount,
    long SucceededOrdinaryRefundAmount,
    bool ReconciliationPending,
    bool HasUnresolvedOrdinaryRefund);

public sealed record PaymentStatusInput(
    BookingStatus BookingStatus,
    long TotalRentalFee,
    long AppliedAdvanceAmount,
    long AppliedRemainingAmount,
    CancellationFacts? Cancellation);

// Pure rules that derive the overall payment status and amounts. No database access.
public static class PaymentStatusPolicy
{
    public static readonly TimeSpan RemainingOverdueAfter = TimeSpan.FromHours(72);

    public static OverallPaymentStatus Derive(PaymentStatusInput input)
    {
        switch (input.BookingStatus)
        {
            case BookingStatus.Cancelled:
                return DeriveCancelled(input);
            case BookingStatus.Rejected:
            case BookingStatus.Expired:
                return OverallPaymentStatus.Unpaid;
        }

        var applied = checked(input.AppliedAdvanceAmount + input.AppliedRemainingAmount);
        if (input.AppliedAdvanceAmount > 0 && applied >= input.TotalRentalFee)
            return OverallPaymentStatus.FullyPaid;
        if (input.AppliedAdvanceAmount > 0)
            return OverallPaymentStatus.AdvancePaid;
        return OverallPaymentStatus.Unpaid;
    }

    // Debt is always zero once a booking is rejected, expired or cancelled.
    public static long Outstanding(BookingStatus status, long total, long appliedAdvance, long appliedRemaining)
    {
        if (status is BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.Expired)
            return 0;
        return Math.Max(0, checked(total - appliedAdvance - appliedRemaining));
    }

    // Amount that can be paid right now (outstanding is a separate, wider concept).
    public static long Payable(
        BookingStatus status,
        bool hasBlockingException,
        long advanceExpected,
        long appliedAdvance,
        long remainingExpected,
        long appliedRemaining)
    {
        if (hasBlockingException) return 0;
        if (status == BookingStatus.Accepted && appliedAdvance < advanceExpected)
            return advanceExpected - appliedAdvance;
        if (status == BookingStatus.Completed && appliedAdvance >= advanceExpected && appliedRemaining < remainingExpected)
            return remainingExpected - appliedRemaining;
        return 0;
    }

    private static OverallPaymentStatus DeriveCancelled(PaymentStatusInput input)
    {
        var c = input.Cancellation;
        if (c is null)
            return input.AppliedAdvanceAmount > 0 ? OverallPaymentStatus.RefundPending : OverallPaymentStatus.Unpaid;

        if (c.ReconciliationPending
            || c.HasUnresolvedOrdinaryRefund
            || c.SucceededOrdinaryRefundAmount < c.OrdinaryRefundAmount)
            return OverallPaymentStatus.RefundPending;

        if (c.EligibleAdvanceAmount <= 0) return OverallPaymentStatus.Unpaid;
        if (c.OrdinaryRefundAmount <= 0) return OverallPaymentStatus.CancellationSettled;
        return c.CancellationFeeAmount > 0 ? OverallPaymentStatus.PartiallyRefunded : OverallPaymentStatus.Refunded;
    }
}