using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class DevelopmentPaymentProof(AppDbContext db) : IDevelopmentPaymentProof
{
    public async Task<bool> HasAppliedSimulatedAdvanceAsync(Guid bookingId, long amount, CancellationToken ct)
    {
        if (amount <= 0) return false;
        var transactions = await (from t in db.Set<PaymentTransaction>().AsNoTracking()
                                  join p in db.Set<PaymentRecord>().AsNoTracking() on t.PaymentId equals p.Id
                                  where t.BookingId == bookingId && p.BookingId == bookingId && p.PaymentKind == PaymentKind.Advance &&
                                        t.ApplicationStatus == PaymentApplicationStatus.Applied
                                  select new { t.IsSimulated, t.Amount, t.TransactionStatus }).ToListAsync(ct);
        return transactions.Count == 1 && transactions[0].IsSimulated && transactions[0].Amount == amount &&
               transactions[0].TransactionStatus == PaymentTransactionStatus.VerifiedSuccess;
    }
}
