using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentRefundService(
    AppDbContext db,
    IClock clock,
    IUnitOfWork unitOfWork,
    ISharedLock locks,
    IPaymentGateway gateway)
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
        if (data is null) return;

        // Step 2: call the gateway outside any transaction.
        GatewayRefundResult? result = null;
        try
        {
            result = await gateway.RequestRefundAsync(data.Request, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested
            && ex is BusinessException or HttpRequestException)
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
                refund.RefundedAt = result?.RefundedAt ?? now;
            return true;
        }, cancellationToken);
    }

    private async Task<RefundRequestData?> PrepareAttemptAsync(
        Guid refundId, Guid bookingId, CancellationToken cancellationToken)
    {
        await locks.AcquireAsync($"payment:{bookingId:D}", cancellationToken);

        var refund = await db.Set<Refund>().SingleAsync(r => r.Id == refundId, cancellationToken);
        if (refund.RefundStatus != RefundStatus.Pending) return null;

        // A previous attempt with no final answer may already have refunded the customer.
        // Never send again; an Admin reconciles it.
        var attempts = await db.Set<RefundAttempt>().AsNoTracking()
            .Where(a => a.RefundId == refundId)
            .ToListAsync(cancellationToken);
        if (attempts.Any(a => a.AttemptStatus is RefundStatus.Pending or RefundStatus.Unknown))
            return null;

        var now = clock.UtcNow;
        var transaction = await db.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(t => t.Id == refund.TransactionId, cancellationToken);
        var attemptId = Guid.NewGuid();

        if (refund.RefundMethod == RefundMethod.CashSimulated)
        {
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
}