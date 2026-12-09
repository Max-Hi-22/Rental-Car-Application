using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentRefundService(
    AppDbContext db,
    IClock clock,
    IUnitOfWork unitOfWork,
    ISharedLock locks,
    IPaymentGateway gateway,
    IServiceProvider services)
{
    private sealed record RefundRequestData(
        Guid RefundId, Guid AttemptId, Guid BookingId, GatewayRefundRequest Request);

    public async Task ProcessRefundAsync(Guid refundId, CancellationToken cancellationToken)
    {
        var bookingId = await db.Set<Refund>().AsNoTracking()
            .Where(r => r.Id == refundId)
            .Select(r => (Guid?)r.BookingId)
            .SingleOrDefaultAsync(cancellationToken);
        if (bookingId is null) return;

        // Step 1: store the attempt under the payment lock. No gateway call inside this transaction.
        var data = await unitOfWork.ExecuteAsync(
            token => PrepareAttemptAsync(refundId, bookingId.Value, token), cancellationToken);
        if (data is null)
        {
            await RefreshCancellationSettlementIfResolvedAsync(bookingId.Value, cancellationToken);
            return;
        }

        // Step 2: call the gateway outside any transaction.
        GatewayRefundResult? result = null;
        try
        {
            result = await gateway.RequestRefundAsync(data.Request, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested
            && ex is BusinessException or HttpRequestException or TaskCanceledException)
        {
            // The outcome is not known; it is recorded as UNKNOWN below.
        }

        // Step 3: store the outcome.
        await unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{data.BookingId:D}", token);
            var refund = await db.Set<Refund>().SingleAsync(r => r.Id == data.RefundId, token);
            var attempt = await db.Set<RefundAttempt>().SingleAsync(a => a.Id == data.AttemptId, token);
            var now = clock.UtcNow;

            var status = result is { IsVerified: true }
                ? result.Status switch
                {
                    "SUCCESS" => RefundStatus.Succeeded,
                    "FAILED" => RefundStatus.Failed,
                    _ => RefundStatus.Unknown
                }
                : RefundStatus.Unknown;

            attempt.AttemptStatus = status;
            attempt.RespondedAt = now;
            refund.RefundStatus = status;
            if (status == RefundStatus.Succeeded)
            {
                refund.RefundedAt = result?.RefundedAt ?? now;
                await UpdatePaymentRecordAfterRefundAsync(refund, token);
            }
            return true;
        }, cancellationToken);

        await RefreshCancellationSettlementIfResolvedAsync(data.BookingId, cancellationToken);
    }

    // Queries the gateway for an unresolved (UNKNOWN or PENDING) refund attempt without sending a duplicate refund.
    public async Task<RefundStatus> ReconcileRefundAsync(Guid refundId, CancellationToken cancellationToken)
    {
        var refundInfo = await db.Set<Refund>().AsNoTracking()
            .Where(r => r.Id == refundId)
            .Select(r => new { r.Id, r.BookingId, r.RefundStatus, r.RefundMethod })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new PaymentException("RESOURCE_NOT_FOUND", 404);

        if (refundInfo.RefundStatus is RefundStatus.Succeeded or RefundStatus.Failed)
            return refundInfo.RefundStatus;

        if (refundInfo.RefundMethod == RefundMethod.CashSimulated)
        {
            await ProcessRefundAsync(refundId, cancellationToken);
            return await db.Set<Refund>().AsNoTracking()
                .Where(r => r.Id == refundId)
                .Select(r => r.RefundStatus)
                .SingleAsync(cancellationToken);
        }

        var latestAttempt = await db.Set<RefundAttempt>().AsNoTracking()
            .Where(a => a.RefundId == refundId)
            .OrderByDescending(a => a.AttemptNumber)
            .FirstOrDefaultAsync(cancellationToken);

        if (latestAttempt is null)
        {
            await ProcessRefundAsync(refundId, cancellationToken);
            return await db.Set<Refund>().AsNoTracking()
                .Where(r => r.Id == refundId)
                .Select(r => r.RefundStatus)
                .SingleAsync(cancellationToken);
        }

        GatewayRefundResult? queryResult = null;
        try
        {
            queryResult = await gateway.QueryRefundAsync(latestAttempt.ProviderRequestRef, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested
            && ex is BusinessException or HttpRequestException or TaskCanceledException)
        {
            return RefundStatus.Unknown;
        }

        if (queryResult is not { IsVerified: true })
            return RefundStatus.Unknown;

        var resolvedStatus = queryResult.Status switch
        {
            "SUCCESS" => RefundStatus.Succeeded,
            "FAILED" => RefundStatus.Failed,
            _ => RefundStatus.Unknown
        };

        if (resolvedStatus == RefundStatus.Unknown)
            return RefundStatus.Unknown;

        await unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{refundInfo.BookingId:D}", token);
            var refund = await db.Set<Refund>().SingleAsync(r => r.Id == refundId, token);
            var attempt = await db.Set<RefundAttempt>().SingleAsync(a => a.Id == latestAttempt.Id, token);
            if (refund.RefundStatus is RefundStatus.Succeeded or RefundStatus.Failed ||
                attempt.AttemptStatus is RefundStatus.Succeeded or RefundStatus.Failed ||
                await db.Set<RefundAttempt>().AnyAsync(a => a.RefundId == refundId && a.AttemptNumber > attempt.AttemptNumber, token))
                return false;
            var now = clock.UtcNow;

            attempt.AttemptStatus = resolvedStatus;
            attempt.RespondedAt = now;
            refund.RefundStatus = resolvedStatus;
            if (resolvedStatus == RefundStatus.Succeeded)
            {
                refund.RefundedAt = queryResult.RefundedAt ?? now;
                await UpdatePaymentRecordAfterRefundAsync(refund, token);
            }
            return true;
        }, cancellationToken);

        await RefreshCancellationSettlementIfResolvedAsync(refundInfo.BookingId, cancellationToken);
        return await db.Set<Refund>().AsNoTracking().Where(r => r.Id == refundId)
            .Select(r => r.RefundStatus).SingleAsync(cancellationToken);
    }

    private async Task<RefundRequestData?> PrepareAttemptAsync(
        Guid refundId, Guid bookingId, CancellationToken cancellationToken)
    {
        await locks.AcquireAsync($"payment:{bookingId:D}", cancellationToken);

        var refund = await db.Set<Refund>().SingleAsync(r => r.Id == refundId, cancellationToken);
        if (refund.RefundStatus != RefundStatus.Pending) return null;

        // A previous attempt with no final answer may already have refunded the customer.
        // Never send again; reconcile the existing attempt instead.
        var attempts = await db.Set<RefundAttempt>().AsNoTracking()
            .Where(a => a.RefundId == refundId)
            .ToListAsync(cancellationToken);
        if (attempts.Any(a => a.AttemptStatus is RefundStatus.Pending or RefundStatus.Unknown))
            return null;

        var now = clock.UtcNow;
        var transaction = await db.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(t => t.Id == refund.TransactionId, cancellationToken);
        var attemptId = Guid.NewGuid();

        if (transaction.IsSimulated || refund.RefundMethod == RefundMethod.CashSimulated)
        {
            refund.RefundMethod = RefundMethod.CashSimulated;
            // Simulated reversal: nothing leaves the system.
            db.Set<RefundAttempt>().Add(new RefundAttempt
            {
                Id = attemptId,
                RefundId = refundId,
                AttemptNumber = attempts.Count + 1,
                ProviderRequestRef = attemptId.ToString("N"),
                AttemptStatus = RefundStatus.Succeeded,
                RequestedAt = now,
                RespondedAt = now
            });
            refund.RefundStatus = RefundStatus.Succeeded;
            refund.RefundedAt = now;
            await UpdatePaymentRecordAfterRefundAsync(refund, cancellationToken);
            return null;
        }

        var session = await db.Set<PaymentSession>().AsNoTracking()
            .SingleAsync(s => s.Id == transaction.SessionId, cancellationToken);
        if (string.IsNullOrEmpty(transaction.GatewayReference) || transaction.GatewayPaidAt is null)
            throw new PaymentException("PAYMENT_NOT_ELIGIBLE", 409);

        var requestRef = attemptId.ToString("N");
        db.Set<RefundAttempt>().Add(new RefundAttempt
        {
            Id = attemptId,
            RefundId = refundId,
            AttemptNumber = attempts.Count + 1,
            ProviderRequestRef = requestRef,
            AttemptStatus = RefundStatus.Pending,
            RequestedAt = now
        });

        return new RefundRequestData(refundId, attemptId, bookingId, new GatewayRefundRequest(
            requestRef, session.MerchantReference, transaction.GatewayReference,
            refund.Amount, transaction.Amount, transaction.GatewayPaidAt.Value, session.CreatedAt));
    }

    private async Task UpdatePaymentRecordAfterRefundAsync(Refund refund, CancellationToken cancellationToken)
    {
        var transaction = await db.Set<PaymentTransaction>().AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == refund.TransactionId, cancellationToken);
        if (transaction is null || transaction.ApplicationStatus != PaymentApplicationStatus.Applied)
            return;

        var payment = await db.Set<PaymentRecord>()
            .SingleOrDefaultAsync(p => p.Id == transaction.PaymentId, cancellationToken);
        if (payment is null || payment.AppliedAmount <= 0)
            return;

        var totalSucceededRefunds = await db.Set<Refund>()
            .Where(r => r.TransactionId == transaction.Id && r.Id != refund.Id && r.RefundStatus == RefundStatus.Succeeded)
            .SumAsync(r => r.Amount, cancellationToken);
        // The current refund status was set in memory; EF has not saved it yet.
        totalSucceededRefunds += refund.Amount;

        if (totalSucceededRefunds >= payment.AppliedAmount)
            payment.PaymentRecordStatus = PaymentRecordStatus.Refunded;
        else if (totalSucceededRefunds > 0)
            payment.PaymentRecordStatus = PaymentRecordStatus.PartiallyRefunded;
    }

    private async Task RefreshCancellationSettlementIfResolvedAsync(
        Guid bookingId, CancellationToken cancellationToken)
    {
        var bookingService = services.GetService<PaymentBookingService>();
        if (bookingService is not null)
            await bookingService.TryCompletePendingCancellationSettlementAsync(bookingId, cancellationToken);
    }
}