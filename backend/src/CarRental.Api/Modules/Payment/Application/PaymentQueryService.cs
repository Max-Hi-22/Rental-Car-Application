using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

// Read-only queries. Access is limited to the renter, the owner of the booking, or an admin.
public sealed class PaymentQueryService(
    AppDbContext db,
    IBookingPaymentReader bookings,
    PaymentSummaryService summaries)
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 50;

    public async Task<PaymentSummaryDto> GetSummaryAsync(
        Guid bookingId, Guid accountId, bool isAdmin, CancellationToken cancellationToken)
    {
        await EnsureAccessAsync(bookingId, accountId, isAdmin, cancellationToken);
        return await summaries.GetPaymentSummaryAsync(bookingId, cancellationToken);
    }

    public async Task<PagedDto<PaymentTransactionDto>> GetTransactionsAsync(
        Guid bookingId, Guid accountId, bool isAdmin, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        await EnsureAccessAsync(bookingId, accountId, isAdmin, cancellationToken);

        page = Math.Max(1, page);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var query =
            from t in db.Set<PaymentTransaction>().AsNoTracking()
            join p in db.Set<PaymentRecord>().AsNoTracking() on t.PaymentId equals p.Id
            where t.BookingId == bookingId
            select new { Transaction = t, p.PaymentKind };

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.Transaction.CreatedAt)
            .ThenBy(x => x.Transaction.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows.Select(x => new PaymentTransactionDto(
            x.Transaction.Id, x.Transaction.BookingId, x.PaymentKind,
            x.Transaction.PaymentMethod, x.Transaction.TransactionStatus,
            x.Transaction.ApplicationStatus, x.Transaction.Amount,
            x.Transaction.GatewayPaidAt, x.Transaction.CreatedAt,
            x.Transaction.ReasonCode, x.Transaction.IsSimulated)).ToList();

        return new PagedDto<PaymentTransactionDto>(
            items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    private async Task EnsureAccessAsync(
        Guid bookingId, Guid accountId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (isAdmin) return;

        var snapshot = await bookings.GetBookingFinancialSnapshotAsync(bookingId, cancellationToken);
        // Hide the existence of bookings that belong to other accounts.
        if (snapshot.RenterId != accountId && snapshot.OwnerId != accountId)
            throw new PaymentException("RESOURCE_NOT_FOUND", 404);
    }
}