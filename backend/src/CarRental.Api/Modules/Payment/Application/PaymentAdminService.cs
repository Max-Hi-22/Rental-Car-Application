using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

// Admin-only operations. Callers must already be authorized as Admin.
public sealed class PaymentAdminService(
    AppDbContext db,
    PaymentRefundService refunds,
    PaymentGatewayResultService gatewayResults,
    PaymentBookingService bookingService)
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 50;

    public async Task<PagedDto<PaymentTransactionDto>> GetTransactionsAsync(
        Guid? bookingId, PaymentTransactionStatus? status, PaymentMethod? method,
        DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var query =
            from t in db.Set<PaymentTransaction>().AsNoTracking()
            join p in db.Set<PaymentRecord>().AsNoTracking() on t.PaymentId equals p.Id
            select new { Transaction = t, p.PaymentKind };

        if (bookingId is { } b) query = query.Where(x => x.Transaction.BookingId == b);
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

    public async Task<PagedDto<RefundDto>> GetRefundsAsync(
        Guid? bookingId, RefundStatus? status, RefundMethod? method,
        DateTimeOffset? from, DateTimeOffset? to, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = pageSize <= 0 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);

        var query = db.Set<Refund>().AsNoTracking().AsQueryable();
        if (bookingId is { } b) query = query.Where(r => r.BookingId == b);
        if (status is { } s) query = query.Where(r => r.RefundStatus == s);
        if (method is { } m) query = query.Where(r => r.RefundMethod == m);
        if (from is { } f) query = query.Where(r => r.CreatedAt >= f);
        if (to is { } t2) query = query.Where(r => r.CreatedAt < t2);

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

    public async Task<ReconciliationResultDto> ReconcileBookingAsync(
        Guid bookingId, PaymentKind? kind, CancellationToken cancellationToken)
    {
        ReconciliationResultDto result;
        if (kind is { } specificKind)
        {
            result = await gatewayResults.ReconcileAsync(bookingId, specificKind, cancellationToken);
        }
        else
        {
            var advanceResult = await gatewayResults.ReconcileAsync(bookingId, PaymentKind.Advance, cancellationToken);
            var remainingResult = await gatewayResults.ReconcileAsync(bookingId, PaymentKind.Remaining, cancellationToken);
            result = advanceResult.Status == ReconciliationStatuses.Unknown ? advanceResult
                : remainingResult.Status == ReconciliationStatuses.Unknown ? remainingResult
                : advanceResult.Status == ReconciliationStatuses.VerifiedSuccess ? advanceResult : remainingResult;
        }

        await bookingService.TryCompletePendingCancellationSettlementAsync(bookingId, cancellationToken);
        return result;
    }

    public Task<RefundStatus> ReconcileRefundAsync(Guid refundId, CancellationToken cancellationToken)
        => refunds.ReconcileRefundAsync(refundId, cancellationToken);

    // Retry is allowed only for a refund that failed definitively. A refund with an unknown
    // outcome may already have reached the customer and must be reconciled instead.
    public async Task RetryRefundAsync(Guid refundId, CancellationToken cancellationToken)
    {
        var refund = await db.Set<Refund>()
            .SingleOrDefaultAsync(r => r.Id == refundId, cancellationToken)
            ?? throw new PaymentException("RESOURCE_NOT_FOUND", 404);

        if (refund.RefundStatus != RefundStatus.Failed)
            throw new PaymentException("REFUND_RETRY_NOT_SAFE", 409);

        var hasUnresolvedAttempt = await db.Set<RefundAttempt>().AnyAsync(a =>
            a.RefundId == refundId
            && (a.AttemptStatus == RefundStatus.Pending || a.AttemptStatus == RefundStatus.Unknown),
            cancellationToken);
        if (hasUnresolvedAttempt)
            throw new PaymentException("REFUND_RETRY_NOT_SAFE", 409);

        refund.RefundStatus = RefundStatus.Pending;
        await db.SaveChangesAsync(cancellationToken);

        await refunds.ProcessRefundAsync(refundId, cancellationToken);
    }
}