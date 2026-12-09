using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentBookingService(
    AppDbContext db,
    PaymentSummaryService summaries) : IPaymentBookingService
{
    // Joins the caller's transaction: the caller holds the payment lock and owns the commit.
    public async Task InitializeObligationsAsync(
        BookingFinancialSnapshotDto snapshot, CancellationToken cancellationToken)
    {
        if (!PaymentObligationFactory.TryCreate(
                snapshot.BookingId, snapshot.TotalRentalFee,
                snapshot.AdvancePaymentAmount, snapshot.RemainingRentalFee, out var records))
            throw new PaymentException("INVALID_AMOUNT", 400);

        var existing = await db.Set<PaymentRecord>().AsNoTracking()
            .Where(p => p.BookingId == snapshot.BookingId)
            .ToListAsync(cancellationToken);

        if (existing.Count > 0)
        {
            // A repeated call is accepted only when it describes the same obligations.
            var sameObligations = existing.Count == records.Count
                && records.All(r => existing.Any(e =>
                    e.PaymentKind == r.PaymentKind && e.ExpectedAmount == r.ExpectedAmount));
            if (!sameObligations)
                throw new PaymentException("PAYMENT_NOT_ELIGIBLE", 409);
            return;
        }

        db.Set<PaymentRecord>().AddRange(records);
    }

    public Task<PaymentSummaryDto> GetPaymentSummaryAsync(Guid bookingId, CancellationToken cancellationToken)
        => summaries.GetPaymentSummaryAsync(bookingId, cancellationToken);

    // Not implemented yet.
    public Task<ReconciliationResultDto> ReconcileAdvanceAsync(Guid bookingId, CancellationToken cancellationToken)
        => throw new NotImplementedException();

    // Not implemented yet.
    public Task ApplyBookingPaymentDecisionAsync(PaymentApplicationDecisionDto decision, CancellationToken cancellationToken)
        => throw new NotImplementedException();

    // Not implemented yet.
    public Task ProcessCancellationAsync(BookingCancellationInstructionDto instruction, CancellationToken cancellationToken)
        => throw new NotImplementedException();

    // Not implemented yet.
    public Task OnTripCompletedAsync(Guid bookingId, CancellationToken cancellationToken)
        => throw new NotImplementedException();

    // Not implemented yet.
    public Task OnExceptionChangedAsync(Guid bookingId, CancellationToken cancellationToken)
        => throw new NotImplementedException();
}