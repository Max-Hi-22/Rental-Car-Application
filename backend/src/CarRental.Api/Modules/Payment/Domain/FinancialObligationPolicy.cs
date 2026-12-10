using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

// Evaluates persisted evidence only. Unknown or inconsistent financial state is an obligation.
public static class FinancialObligationPolicy
{
    private static bool Success(PaymentTransaction t) => t.TransactionStatus is
        PaymentTransactionStatus.VerifiedSuccess or PaymentTransactionStatus.LateSuccess or PaymentTransactionStatus.DuplicateSuccess;

    public static bool HasOpen(BookingFinancialSnapshotDto snapshot, PaymentSummaryDto summary,
        IReadOnlyList<PaymentRecord> records, IReadOnlyList<PaymentSession> sessions,
        IReadOnlyList<PaymentTransaction> transactions, IReadOnlyList<Refund> refunds,
        CancellationSettlement? cancellation, OwnerSettlement? owner, IReadOnlyList<OwnerSettlementEntry> entries)
    {
        if (summary.BookingId != snapshot.BookingId || summary.OutstandingAmount != 0 || summary.RefundPendingAmount != 0 ||
            summary.HasUnresolvedTransactions || summary.CancellationReconciliationPending || summary.PaymentStatus == OverallPaymentStatus.RefundPending)
            return true;
        // Missing obligations are not evidence of no debt. Every booking initializes both records atomically.
        if (records.Count != 2 || !records.Any(r => r.PaymentKind == PaymentKind.Advance && r.ExpectedAmount == snapshot.AdvancePaymentAmount) ||
            !records.Any(r => r.PaymentKind == PaymentKind.Remaining && r.ExpectedAmount == snapshot.RemainingRentalFee) ||
            records.Any(r => r.AppliedAmount < 0 || r.AppliedAmount > r.ExpectedAmount)) return true;
        if (sessions.Any(s => s.SessionStatus is PaymentSessionStatus.Pending or PaymentSessionStatus.Unknown ||
            // Closed VNPAY means local intent closed, not necessarily definitive gateway failure.
            (s.SessionStatus == PaymentSessionStatus.Closed && s.PaymentMethod == PaymentMethod.Vnpay &&
             !transactions.Any(t => t.SessionId == s.Id && Success(t))) ||
            (s.SessionStatus == PaymentSessionStatus.Succeeded && !transactions.Any(t => t.SessionId == s.Id && Success(t))))) return true;
        if (transactions.Any(t => t.TransactionStatus == PaymentTransactionStatus.Unknown ||
            t.ApplicationStatus == PaymentApplicationStatus.PendingApplication ||
            !records.Any(r => r.Id == t.PaymentId) ||
            !sessions.Any(s => s.Id == t.SessionId && s.PaymentId == t.PaymentId))) return true;
        if (refunds.Any(r => r.RefundStatus != RefundStatus.Succeeded || r.RefundedAt == null || r.Amount <= 0 ||
            !transactions.Any(t => t.Id == r.TransactionId && Success(t)))) return true;
        foreach (var t in transactions.Where(Success))
        {
            var refunded = refunds.Where(r => r.TransactionId == t.Id).Sum(r => r.Amount);
            if (t.Amount <= 0 || refunded > t.Amount) return true;
            if (t.ApplicationStatus == PaymentApplicationStatus.Unapplied && refunded != t.Amount) return true;
        }
        var advance = records.Single(r => r.PaymentKind == PaymentKind.Advance);
        var remaining = records.Single(r => r.PaymentKind == PaymentKind.Remaining);
        if (records.Any(r => transactions.Where(t => t.PaymentId == r.Id && Success(t) && t.ApplicationStatus == PaymentApplicationStatus.Applied)
            .Sum(t => t.Amount) != r.AppliedAmount)) return true;

        var netOwner = entries.Sum(e => e.Amount);
        if (owner is null && entries.Count > 0) return true;
        if (owner is not null && (owner.OwnerId != snapshot.OwnerId || entries.Any(e => e.SettlementId != owner.Id || e.OwnerId != snapshot.OwnerId))) return true;
        var ownerSettled = owner is { SettlementStatus: SettlementStatus.SettledSimulated, RecognizedAt: not null };
        switch (snapshot.BookingStatus)
        {
            case BookingStatus.Completed:
                return cancellation is not null || summary.PaymentStatus != OverallPaymentStatus.FullyPaid ||
                    advance.AppliedAmount != snapshot.AdvancePaymentAmount || remaining.AppliedAmount != snapshot.RemainingRentalFee ||
                    transactions.Any(t => Success(t) && t.ApplicationStatus == PaymentApplicationStatus.CancellationOnly) ||
                    refunds.Any(r => transactions.Any(t => t.Id == r.TransactionId && t.ApplicationStatus == PaymentApplicationStatus.Applied)) ||
                    !ownerSettled || netOwner != snapshot.OwnerRentalEntitlement;
            case BookingStatus.Cancelled:
                if (cancellation is null || cancellation.ReconciliationPending || cancellation.SettledAt == null ||
                    cancellation.EligibleAdvanceAmount < 0 || cancellation.CancellationFeeAmount < 0 || cancellation.OrdinaryRefundAmount < 0 ||
                    cancellation.EligibleAdvanceAmount != cancellation.CancellationFeeAmount + cancellation.OrdinaryRefundAmount) return true;
                var eligible = transactions.Where(t => t.PaymentId == advance.Id && Success(t) &&
                    t.ApplicationStatus is (PaymentApplicationStatus.Applied or PaymentApplicationStatus.CancellationOnly)).ToList();
                var ordinary = refunds.Where(r => r.RefundPurpose == RefundPurpose.Cancellation).ToList();
                var corrections = refunds.Where(r => r.RefundPurpose == RefundPurpose.NoTripCorrection).ToList();
                if (eligible.Count > 1 || eligible.Sum(t => t.Amount) != cancellation.EligibleAdvanceAmount ||
                    ordinary.Sum(r => r.Amount) != cancellation.OrdinaryRefundAmount ||
                    ordinary.Any(r => r.CancellationId != cancellation.CancellationId || !eligible.Any(t => t.Id == r.TransactionId)) ||
                    corrections.Sum(r => r.Amount) != remaining.AppliedAmount ||
                    corrections.Any(r => r.CancellationId != cancellation.CancellationId || !transactions.Any(t => t.Id == r.TransactionId &&
                        t.PaymentId == remaining.Id && Success(t) && t.ApplicationStatus == PaymentApplicationStatus.Applied)))
                    return true;
                if (cancellation.CancellationFeeAmount > 0)
                    return !ownerSettled || netOwner != cancellation.CancellationFeeAmount;
                return netOwner != 0 || (owner is not null && owner.SettlementStatus != SettlementStatus.ReversedSimulated);
            case BookingStatus.Rejected:
            case BookingStatus.Expired:
                return cancellation is not null || advance.AppliedAmount != 0 || remaining.AppliedAmount != 0 ||
                    transactions.Any(t => Success(t) && t.ApplicationStatus != PaymentApplicationStatus.Unapplied) ||
                    owner is not null || netOwner != 0;
            default:
                return true;
        }
    }
}
