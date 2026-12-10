using System.Text.Json;
using CarRental.Api.Modules.Payment.Infrastructure;
using Microsoft.Extensions.Options;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

public sealed record GatewayRecordOutcome(
    string Code, Guid? TransactionId, DateTimeOffset? GatewayPaidAt, Guid? OutboxId,
    Guid? SettlementBookingId = null);

public sealed class PaymentGatewayResultService(
    AppDbContext db,
    IClock clock,
    IUnitOfWork unitOfWork,
    ISharedLock locks,
    IPaymentGateway gateway,
    IServiceProvider services,
    IBookingPaymentReader bookings,
    ILogger<PaymentGatewayResultService> logger,
    IOptions<VnPayOptions>? options = null)
{
    public const string Recorded = "RECORDED";
    public const string Duplicate = "DUPLICATE";
    public const string NotVerified = "NOT_VERIFIED";
    public const string SessionNotFound = "SESSION_NOT_FOUND";
    public const string AmountMismatch = "AMOUNT_MISMATCH";
    public const string Failed = "FAILED";
    public const string Unknown = "UNKNOWN";
    public const string Unsupported = "UNSUPPORTED";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // Return and IPN share this single idempotent processor.
    public async Task<GatewayRecordOutcome> ProcessCallbackAsync(
        IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        var result = await gateway.VerifyCallbackAsync(parameters, cancellationToken);
        var outcome = await RecordAsync(result, cancellationToken);
        await TryDeliverAsync(outcome.OutboxId, cancellationToken);
        await EvaluateSettlementAsync(outcome, cancellationToken);
        return outcome;
    }

    public Task<ReconciliationResultDto> ReconcileAdvanceAsync(
        Guid bookingId, CancellationToken cancellationToken)
        => ReconcileAsync(bookingId, PaymentKind.Advance, cancellationToken);

    public async Task<ReconciliationResultDto> ReconcileAsync(
        Guid bookingId, PaymentKind kind, CancellationToken cancellationToken)
    {
        // Read without locks; every gateway call below happens outside any transaction.
        var sessions = await (
            from s in db.Set<PaymentSession>().AsNoTracking()
            join p in db.Set<PaymentRecord>().AsNoTracking() on s.PaymentId equals p.Id
            where s.BookingId == bookingId
                && p.PaymentKind == kind
                && s.PaymentMethod == PaymentMethod.Vnpay
            select s).ToListAsync(cancellationToken);

        var sessionIds = sessions.Select(s => s.Id).ToList();
        var verifiedTransactions = await db.Set<PaymentTransaction>().AsNoTracking()
            .Where(t => sessionIds.Contains(t.SessionId)
                && t.TransactionStatus == PaymentTransactionStatus.VerifiedSuccess)
            .OrderBy(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
        var verified = verifiedTransactions.FirstOrDefault();
        Guid? verifiedId = verified?.Id;
        DateTimeOffset? verifiedAt = verified?.GatewayPaidAt;
        if (verified is not null && kind == PaymentKind.Advance)
            await TryDeliverAsync(verified.Id, cancellationToken);

        var unresolved = false;
        var verifiedSessionIds = verifiedTransactions.Select(t => t.SessionId).ToHashSet();
        var open = sessions.Where(s => !verifiedSessionIds.Contains(s.Id) &&
            s.SessionStatus is (PaymentSessionStatus.Pending or PaymentSessionStatus.Unknown or PaymentSessionStatus.Closed));

        foreach (var session in open)
        {
            // Simulated sessions never contact VNPAY, even after switching back to real mode.
            if (LocalPaymentSimulation.IsReference(session.MerchantReference))
            {
                if (!await ReconcileLocalSessionAsync(session, cancellationToken)) unresolved = true;
                continue;
            }
            GatewayTransactionResult result;
            try
            {
                result = await gateway.QueryTransactionAsync(
                    session.MerchantReference, session.CreatedAt, cancellationToken);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested
                && ex is BusinessException or HttpRequestException or TaskCanceledException)
            {
                unresolved = true;
                continue;
            }

            if (!result.IsVerified)
            {
                unresolved = true;
                continue;
            }

            if (result.Status == "SUCCESS")
            {
                var outcome = await RecordAsync(result, cancellationToken);
                if (outcome.Code is Recorded or Duplicate)
                {
                    await TryDeliverAsync(outcome.OutboxId, cancellationToken);
                    await EvaluateSettlementAsync(outcome, cancellationToken);
                    verifiedId ??= outcome.TransactionId;
                    verifiedAt ??= outcome.GatewayPaidAt;
                    continue;
                }
                unresolved = true;
                continue;
            }

            // A failed charge is final. "Not found" is final only after the session has expired,
            // because the customer could still be on the payment page before that.
            var isFinal = result.Status == "FAILED"
                || (result.Status == "NOT_FOUND" && session.ExpiresAt <= clock.UtcNow);
            if (!isFinal)
            {
                unresolved = true;
                continue;
            }

            await CloseSessionAsync(session,
                result.Status == "FAILED" ? PaymentSessionStatus.Failed : PaymentSessionStatus.Expired,
                cancellationToken);
        }

        if (!unresolved)
            await RefreshCancellationSettlementAsync(bookingId, cancellationToken);

        if (verifiedId is not null)
            return new ReconciliationResultDto(ReconciliationStatuses.VerifiedSuccess, verifiedId, verifiedAt);
        return unresolved
            ? new ReconciliationResultDto(ReconciliationStatuses.Unknown, null, null)
            : new ReconciliationResultDto(ReconciliationStatuses.DefinitiveUnpaid, null, null);
    }

    // Persists a verified gateway result. Does not call Booking.
    public Task<GatewayRecordOutcome> RecordAsync(
        GatewayTransactionResult result, CancellationToken cancellationToken)
        => RecordCoreAsync(result, null, cancellationToken);

    public async Task ConfirmLocalAsync(Guid sessionId, Guid renterId, CancellationToken cancellationToken)
    {
        if (options?.Value.EnableLocalSimulation != true)
            throw new PaymentException("RESOURCE_NOT_FOUND", 404);
        var session = await db.Set<PaymentSession>().AsNoTracking()
            .SingleOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
        if (session is null || !LocalPaymentSimulation.IsReference(session.MerchantReference))
            throw new PaymentException("RESOURCE_NOT_FOUND", 404);
        var result = new GatewayTransactionResult(session.MerchantReference, session.MerchantReference,
            session.ExpectedAmount, "SUCCESS", clock.UtcNow, true);
        var outcome = await RecordCoreAsync(result, renterId, cancellationToken);
        if (outcome.Code is not (Recorded or Duplicate))
            throw new PaymentException("PAYMENT_NOT_ELIGIBLE", 409);
        await TryDeliverAsync(outcome.OutboxId, cancellationToken);
        await EvaluateSettlementAsync(outcome, cancellationToken);
    }

    private async Task<GatewayRecordOutcome> RecordCoreAsync(
        GatewayTransactionResult result, Guid? localRenterId, CancellationToken cancellationToken)
    {
        if (!result.IsVerified || LocalPaymentSimulation.IsReference(result.MerchantReference) != localRenterId.HasValue)
            return new GatewayRecordOutcome(NotVerified, null, null, null);

        var known = await db.Set<PaymentSession>().AsNoTracking()
            .Where(s => s.MerchantReference == result.MerchantReference)
            .Select(s => new { s.Id, s.BookingId })
            .SingleOrDefaultAsync(cancellationToken);
        if (known is null)
            return new GatewayRecordOutcome(SessionNotFound, null, null, null);

        return await unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{known.BookingId:D}", token);

            var session = await db.Set<PaymentSession>().SingleAsync(s => s.Id == known.Id, token);
            var payment = await db.Set<PaymentRecord>()
                .SingleAsync(p => p.Id == session.PaymentId, token);
            if (session.PaymentMethod != PaymentMethod.Vnpay)
                return new GatewayRecordOutcome(Unsupported, null, null, null);
            var now = clock.UtcNow;
            if (localRenterId is { } renterId)
            {
                var eligibility = await bookings.GetPaymentEligibilityAsync(session.BookingId, payment.PaymentKind, token);
                if (eligibility.RenterId != renterId)
                    throw new PaymentException("RESOURCE_NOT_FOUND", 404);
                var previous = await db.Set<PaymentTransaction>().AsNoTracking().SingleOrDefaultAsync(t =>
                    t.SessionId == session.Id && t.IsSimulated && t.TransactionStatus == PaymentTransactionStatus.VerifiedSuccess, token);
                if (previous is not null)
                    return new GatewayRecordOutcome(Duplicate, previous.Id, previous.GatewayPaidAt,
                        payment.PaymentKind == PaymentKind.Advance ? previous.Id : null,
                        payment.PaymentKind == PaymentKind.Remaining ? session.BookingId : null);
                now = clock.UtcNow;
                if (!LocalPaymentSimulation.CanConfirm(session, payment, eligibility, now))
                    throw new PaymentException("PAYMENT_NOT_ELIGIBLE", 409);
                result = result with { GatewayPaidAt = now };
            }
            var isOpen = session.SessionStatus is PaymentSessionStatus.Pending or PaymentSessionStatus.Unknown or PaymentSessionStatus.Closed;

            if (result.Status != "SUCCESS")
            {
                if (isOpen && result.Status == "FAILED")
                {
                    session.SessionStatus = PaymentSessionStatus.Failed;
                    session.ClosedAt = now;
                    return new GatewayRecordOutcome(Failed, null, null, null);
                }
                if (session.SessionStatus == PaymentSessionStatus.Pending)
                    session.SessionStatus = PaymentSessionStatus.Unknown;
                return new GatewayRecordOutcome(Unknown, null, null, null);
            }

            // A successful charge needs a gateway reference and a gateway payment time.
            if (string.IsNullOrEmpty(result.GatewayReference) || result.GatewayPaidAt is null)
                return new GatewayRecordOutcome(Unknown, null, null, null);
            if (result.Amount != session.ExpectedAmount)
                return new GatewayRecordOutcome(AmountMismatch, null, null, null);

            var existing = await db.Set<PaymentTransaction>().AsNoTracking()
                .FirstOrDefaultAsync(t => t.PaymentMethod == PaymentMethod.Vnpay
                    && t.GatewayReference == result.GatewayReference
                    && t.TransactionStatus == PaymentTransactionStatus.VerifiedSuccess, token);
            if (existing is not null)
                return new GatewayRecordOutcome(Duplicate, existing.Id, existing.GatewayPaidAt, existing.Id);

            var transaction = new PaymentTransaction
            {
                Id = Guid.NewGuid(),
                PaymentId = payment.Id,
                SessionId = session.Id,
                BookingId = session.BookingId,
                GatewayReference = result.GatewayReference,
                PaymentMethod = PaymentMethod.Vnpay,
                TransactionStatus = PaymentTransactionStatus.VerifiedSuccess,
                ApplicationStatus = PaymentApplicationStatus.PendingApplication,
                Amount = result.Amount,
                Currency = "VND",
                GatewayPaidAt = result.GatewayPaidAt,
                CallbackReceivedAt = localRenterId.HasValue ? null : now,
                VerifiedAt = now,
                IsSimulated = localRenterId.HasValue,
                CreatedAt = now
            };
            db.Set<PaymentTransaction>().Add(transaction);

            if (isOpen)
            {
                session.SessionStatus = PaymentSessionStatus.Succeeded;
                session.ClosedAt = now;
            }
            if (payment.PaymentKind == PaymentKind.Remaining)
                return await ApplyRemainingAsync(payment, session, transaction, now, token);
            // The outbox id equals the transaction id, so delivery is idempotent end to end.
            var paymentEvent = new VerifiedPaymentEventDto(
                transaction.Id, session.BookingId, session.Id, result.GatewayReference,
                result.Amount, result.GatewayPaidAt.Value, session.ExpiresAt, now);
            db.OutboxMessages.Add(new OutboxMessage
            {
                Id = transaction.Id,
                EventType = "ADVANCE_VERIFIED",
                AggregateId = session.BookingId,
                SchemaVersion = 1,
                PayloadJson = JsonSerializer.Serialize(paymentEvent, JsonOptions),
                OccurredAt = now,
                NextAttemptAt = now
            });

            return new GatewayRecordOutcome(Recorded, transaction.Id, result.GatewayPaidAt, transaction.Id);
        }, cancellationToken);
    }

    // Called only after the transaction above has committed and the payment lock is released.
    public async Task TryDeliverAsync(Guid? outboxId, CancellationToken cancellationToken)
    {
        if (outboxId is null) return;
        try
        {
            var handler = services.GetService<IBookingPaymentEventHandler>();
            if (handler is null) return; // The outbox row stays for a later retry.

            var message = await db.OutboxMessages.AsNoTracking()
                .SingleOrDefaultAsync(m => m.Id == outboxId && m.ProcessedAt == null, cancellationToken);
            if (message is null) return;

            var paymentEvent = JsonSerializer.Deserialize<VerifiedPaymentEventDto>(message.PayloadJson, JsonOptions)
                ?? throw new InvalidOperationException("Invalid verified payment event.");

            db.ChangeTracker.Clear();
            await handler.ApplyVerifiedAdvanceAsync(paymentEvent, cancellationToken);

            await unitOfWork.ExecuteAsync(async token =>
            {
                var row = await db.OutboxMessages.SingleAsync(m => m.Id == outboxId, token);
                row.ProcessedAt = clock.UtcNow;
                return true;
            }, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // The verified transaction is already stored; a retry will deliver it again.
            logger.LogWarning(ex, "Verified payment event {OutboxId} was not delivered.", outboxId);
        }
    }

    public async Task ExpireLocalAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await db.Set<PaymentSession>().AsNoTracking().SingleOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
        if (session is null || !LocalPaymentSimulation.IsReference(session.MerchantReference)) return;
        if (await ReconcileLocalSessionAsync(session, cancellationToken))
            await RefreshCancellationSettlementAsync(session.BookingId, cancellationToken);
    }

    private Task<bool> ReconcileLocalSessionAsync(PaymentSession session, CancellationToken cancellationToken)
        => unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{session.BookingId:D}", token);
            var stored = await db.Set<PaymentSession>().SingleAsync(s => s.Id == session.Id, token);
            if (stored.SessionStatus == PaymentSessionStatus.Succeeded) return false; // reread verified transaction next pass
            if (stored.SessionStatus is PaymentSessionStatus.Closed ||
                ((stored.SessionStatus is PaymentSessionStatus.Pending or PaymentSessionStatus.Unknown) && stored.ExpiresAt <= clock.UtcNow))
            {
                stored.SessionStatus = PaymentSessionStatus.Expired;
                stored.ClosedAt = clock.UtcNow;
            }
            return stored.SessionStatus is PaymentSessionStatus.Expired or PaymentSessionStatus.Failed;
        }, cancellationToken);

    private Task<bool> CloseSessionAsync(
        PaymentSession session, PaymentSessionStatus target, CancellationToken cancellationToken)
        => unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{session.BookingId:D}", token);
            var stored = await db.Set<PaymentSession>().SingleAsync(s => s.Id == session.Id, token);
            if (stored.SessionStatus is PaymentSessionStatus.Pending or PaymentSessionStatus.Unknown or PaymentSessionStatus.Closed)
            {
                stored.SessionStatus = target;
                stored.ClosedAt = clock.UtcNow;
            }
            return true;
        }, cancellationToken);
    // The remaining balance is applied here directly: Booking does not decide it.
    private async Task<GatewayRecordOutcome> ApplyRemainingAsync(
        PaymentRecord payment, PaymentSession session, PaymentTransaction transaction,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        var eligibility = await bookings.GetPaymentEligibilityAsync(
            session.BookingId, PaymentKind.Remaining, cancellationToken);
        var canApply = eligibility.IsEligible && !eligibility.HasBlockingException
            && payment.AppliedAmount == 0 && transaction.Amount == payment.ExpectedAmount;

        if (canApply)
        {
            transaction.ApplicationStatus = PaymentApplicationStatus.Applied;
            transaction.AppliedAt = now;
            payment.AppliedAmount = transaction.Amount;
            payment.PaymentRecordStatus = PaymentRecordStatus.Paid;
            payment.PaidAt = transaction.GatewayPaidAt ?? now;
            db.Set<PaymentApplication>().Add(new PaymentApplication
            {
                Id = Guid.NewGuid(),
                TransactionId = transaction.Id,
                BookingId = session.BookingId,
                PaymentId = payment.Id,
                Decision = PaymentApplicationDecision.Apply,
                ReasonCode = "REMAINING_APPLIED",
                DecidedAt = now
            });
            return new GatewayRecordOutcome(
                Recorded, transaction.Id, transaction.GatewayPaidAt, null, session.BookingId);
        }

        // A late or duplicate charge is refunded in full.
        var isDuplicate = payment.AppliedAmount > 0;
        var reason = isDuplicate ? "DUPLICATE_CHARGE" : "BALANCE_NOT_PAYABLE";
        transaction.ApplicationStatus = PaymentApplicationStatus.Unapplied;
        transaction.ReasonCode = reason;
        db.Set<PaymentApplication>().Add(new PaymentApplication
        {
            Id = Guid.NewGuid(),
            TransactionId = transaction.Id,
            BookingId = session.BookingId,
            PaymentId = payment.Id,
            Decision = PaymentApplicationDecision.RefundUnapplied,
            ReasonCode = reason,
            DecidedAt = now
        });
        db.Set<Refund>().Add(new Refund
        {
            Id = Guid.NewGuid(),
            BookingId = session.BookingId,
            TransactionId = transaction.Id,
            RefundPurpose = isDuplicate ? RefundPurpose.Duplicate : RefundPurpose.LateSuccess,
            Amount = transaction.Amount,
            RefundMethod = transaction.IsSimulated ? RefundMethod.CashSimulated : RefundMethod.Vnpay,
            RefundStatus = RefundStatus.Pending,
            ReasonCode = reason,
            CreatedAt = now
        });
        return new GatewayRecordOutcome(Recorded, transaction.Id, transaction.GatewayPaidAt, null);
    }

    // Runs after the payment lock is released. Resolved lazily to avoid a circular dependency.
    private async Task EvaluateSettlementAsync(GatewayRecordOutcome outcome, CancellationToken cancellationToken)
    {
        if (outcome.SettlementBookingId is not { } bookingId) return;
        try
        {
            await services.GetRequiredService<IPaymentBookingService>()
                .OnTripCompletedAsync(bookingId, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Settlement evaluation failed for booking {BookingId}.", bookingId);
        }
    }

    private async Task RefreshCancellationSettlementAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        try
        {
            var bookingService = services.GetService<PaymentBookingService>();
            if (bookingService is not null)
                await bookingService.TryCompletePendingCancellationSettlementAsync(bookingId, cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Cancellation settlement refresh failed for booking {BookingId}.", bookingId);
        }
    }
}