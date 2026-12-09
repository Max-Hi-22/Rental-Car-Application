using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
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

    public async Task<PagedDto<RefundDto>> GetRefundsAsync(
        Guid bookingId, Guid accountId, bool isAdmin, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        await EnsureAccessAsync(bookingId, accountId, isAdmin, cancellationToken);

        page = Math.Max(1, page);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var query = db.Set<Refund>().AsNoTracking()
            .Where(r => r.BookingId == bookingId);

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = rows.Select(r => new RefundDto(
            r.Id, r.BookingId, r.TransactionId, r.Amount,
            r.RefundStatus, r.RefundMethod, r.ReasonCode,
            r.RefundedAt, r.CreatedAt, r.RefundMethod == RefundMethod.CashSimulated)).ToList();

        return new PagedDto<RefundDto>(
            items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    public async Task<PagedDto<PaymentTransactionDto>> GetMyTransactionsAsync(
        Guid accountId, PaymentTransactionStatus? status, PaymentMethod? method,
        DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var bookingIds = await bookings.GetBookingIdsForAccountAsync(accountId, cancellationToken);
        if (bookingIds.Count == 0)
            return new PagedDto<PaymentTransactionDto>(Array.Empty<PaymentTransactionDto>(), page, pageSize, 0, 0);

        var query =
            from t in db.Set<PaymentTransaction>().AsNoTracking()
            join p in db.Set<PaymentRecord>().AsNoTracking() on t.PaymentId equals p.Id
            where bookingIds.Contains(t.BookingId)
            select new { Transaction = t, p.PaymentKind };

        if (status is { } s) query = query.Where(x => x.Transaction.TransactionStatus == s);
        if (method is { } m) query = query.Where(x => x.Transaction.PaymentMethod == m);
        if (from is { } f) query = query.Where(x => x.Transaction.CreatedAt >= f);
        if (to is { } t2) query = query.Where(x => x.Transaction.CreatedAt < t2);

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

    public async Task<PagedDto<OwnerSettlementDto>> GetOwnerSettlementsAsync(
    private async Task EnsureAccessAsync(
        Guid bookingId, Guid accountId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (isAdmin) return;

        var snapshot = await bookings.GetBookingFinancialSnapshotAsync(bookingId, cancellationToken);
        // Hide the existence of bookings that belong to other accounts.
        if (snapshot.RenterId != accountId && snapshot.OwnerId != accountId)
            throw new PaymentException("RESOURCE_NOT_FOUND", 404);
    }
        public async Task<PagedDto<OwnerSettlementDto>> GetOwnerSettlementsAsync(
        Guid ownerId, SettlementStatus? status, DateTimeOffset? from, DateTimeOffset? to,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);S
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        // The owner comes from the authenticated account, never from the request.
        var query = db.Set<OwnerSettlement>().AsNoTracking().Where(s => s.OwnerId == ownerId);
        if (status is { } st) query = query.Where(s => s.SettlementStatus == st);
        if (from is { } f) query = query.Where(s => s.RecognizedAt >= f);
        if (to is { } t) query = query.Where(s => s.RecognizedAt < t);

        var total = await query.CountAsync(cancellationToken);
        var settlements = await query
            .OrderByDescending(s => s.RecognizedAt)
            .ThenBy(s => s.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var ids = settlements.Select(s => s.Id).ToList();
        var entries = await db.Set<OwnerSettlementEntry>().AsNoTracking()
            .Where(e => ids.Contains(e.SettlementId))
            .ToListAsync(cancellationToken);

        var items = settlements.Select(s =>
        {
            var lines = entries.Where(e => e.SettlementId == s.Id).ToList();
            long Sum(string kind) => lines.Where(e => e.EntryKind == kind).Sum(e => e.Amount);

            var customer = Sum(OwnerSettlementEntryKinds.CustomerRental);
            var subsidy = Sum(OwnerSettlementEntryKinds.AdminSubsidy);
            var fee = Sum(OwnerSettlementEntryKinds.CancellationFee);
            var reversal = Sum(OwnerSettlementEntryKinds.Reversal);

            return new OwnerSettlementDto(
                s.BookingId, s.OwnerId, s.SettlementStatus,
                customer, subsidy, fee, customer + subsidy + fee + reversal,
                s.RecognizedAt, true);
        }).ToList();

        return new PagedDto<OwnerSettlementDto>(
            items, page, pageSize, total, (int)Math.Ceiling(total / (double)pageSize));
    }

    private async Task EnsureAccessAsync(
        Guid bookingId, Guid accountId, bool isAdmin, CancellationToken cancellationToken)
    {
        if (isAdmin) return;

        var snapshot = await bookings.GetBookingFinancialSnapshotAsync(bookingId, cancellationToken);
        if (snapshot.RenterId != accountId && snapshot.OwnerId != accountId)
            throw new PaymentException("RESOURCE_NOT_FOUND", 404);
    }
}