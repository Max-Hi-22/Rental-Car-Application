using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

// Read-only: never opens a transaction and never writes.
public sealed class PaymentSummaryService(
    AppDbContext db,
    IClock clock,
    IBookingPaymentReader bookings)
{
    public async Task<PaymentSummaryDto> GetPaymentSummaryAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        var snapshot = await bookings.GetBookingFinancialSnapshotAsync(bookingId, cancellationToken);

        var payments = await db.Set<PaymentRecord>().AsNoTracking()
            .Where(p => p.BookingId == bookingId).ToListAsync(cancellationToken);
        var advance = payments.SingleOrDefault(p => p.PaymentKind == PaymentKind.Advance);
        var remaining = payments.SingleOrDefault(p => p.PaymentKind == PaymentKind.Remaining);
        var appliedAdvance = advance?.AppliedAmount ?? 0;
        var appliedRemaining = remaining?.AppliedAmount ?? 0;

        var settlement = await db.Set<CancellationSettlement>().AsNoTracking()
            .SingleOrDefaultAsync(s => s.BookingId == bookingId, cancellationToken);

        var refunds = await db.Set<Refund>().AsNoTracking()
            .Where(r => r.BookingId == bookingId).ToListAsync(cancellationToken);

        var ordinaryRefunds = refunds.Where(r =>
            r.RefundPurpose is RefundPurpose.Cancellation or RefundPurpose.NoTripCorrection).ToList();
        var succeededOrdinary = ordinaryRefunds.Where(r => r.RefundStatus == RefundStatus.Succeeded).Sum(r => r.Amount);
        var unresolvedOrdinary = ordinaryRefunds.Any(IsUnresolved);

        var succeededRefund = refunds.Where(r => r.RefundStatus == RefundStatus.Succeeded).Sum(r => r.Amount);
        var pendingRefund = refunds.Where(IsUnresolved).Sum(r => r.Amount);

        var hasUnresolvedTransactions =
            await db.Set<PaymentTransaction>().AsNoTracking().AnyAsync(t =>
                t.BookingId == bookingId
                && (t.TransactionStatus == PaymentTransactionStatus.Unknown
                    || t.ApplicationStatus == PaymentApplicationStatus.PendingApplication), cancellationToken)
            || await db.Set<PaymentSession>().AsNoTracking().AnyAsync(s =>
                s.BookingId == bookingId && s.SessionStatus == PaymentSessionStatus.Unknown, cancellationToken)
            || pendingRefund > 0
            || settlement?.ReconciliationPending == true;

        CancellationFacts? facts = settlement is null
            ? null
            : new CancellationFacts(
                settlement.EligibleAdvanceAmount, settlement.CancellationFeeAmount,
                settlement.OrdinaryRefundAmount, succeededOrdinary,
                settlement.ReconciliationPending, unresolvedOrdinary);

        var status = PaymentStatusPolicy.Derive(new PaymentStatusInput(
            snapshot.BookingStatus, snapshot.TotalRentalFee, appliedAdvance, appliedRemaining, facts));
        var outstanding = PaymentStatusPolicy.Outstanding(
            snapshot.BookingStatus, snapshot.TotalRentalFee, appliedAdvance, appliedRemaining);

        var advanceEligibility = await bookings.GetPaymentEligibilityAsync(bookingId, PaymentKind.Advance, cancellationToken);
        var remainingEligibility = await bookings.GetPaymentEligibilityAsync(bookingId, PaymentKind.Remaining, cancellationToken);
        var hasBlocking = advanceEligibility.HasBlockingException || remainingEligibility.HasBlockingException;

                // Booking only reports whether the booking state allows payment; amounts already applied are filtered here.
        var advanceOpen = appliedAdvance < snapshot.AdvancePaymentAmount;
        var remainingOpen = appliedAdvance >= snapshot.AdvancePaymentAmount
            && appliedRemaining < snapshot.RemainingRentalFee;

        var kinds = new List<PaymentKind>();
        if (advanceEligibility.IsEligible && advanceOpen) kinds.Add(PaymentKind.Advance);
        if (remainingEligibility.IsEligible && remainingOpen) kinds.Add(PaymentKind.Remaining);
        var payable = PaymentStatusPolicy.Payable(
            snapshot.BookingStatus, hasBlocking,
            snapshot.AdvancePaymentAmount, appliedAdvance,
            snapshot.RemainingRentalFee, appliedRemaining);

        var remainingDueAt = snapshot.CompletedAt;
        var remainingUnpaid = snapshot.BookingStatus == BookingStatus.Completed
            && appliedRemaining < snapshot.RemainingRentalFee;
        var overdue = remainingUnpaid && remainingDueAt is not null
            && clock.UtcNow >= remainingDueAt.Value + PaymentStatusPolicy.RemainingOverdueAfter;

        return new PaymentSummaryDto(
            snapshot.BookingId,
            snapshot.TotalRentalFee,
            snapshot.AdvancePaymentAmount,
            snapshot.RemainingRentalFee,
            appliedAdvance,
            appliedRemaining,
            settlement?.EligibleAdvanceAmount ?? 0,
            status,
            outstanding,
            payable,
            kinds.Count > 0,
            kinds,
            settlement?.CancellationFeeAmount ?? 0,
            succeededRefund,
            pendingRefund,
            hasUnresolvedTransactions,
            settlement?.ReconciliationPending ?? false,
            remainingDueAt,
            overdue,
            snapshot.Currency,
            true);
    }

    // Pending, unknown and failed refunds are all still owed to the renter.
    private static bool IsUnresolved(Refund r)
        => r.RefundStatus is RefundStatus.Pending or RefundStatus.Unknown or RefundStatus.Failed;
}