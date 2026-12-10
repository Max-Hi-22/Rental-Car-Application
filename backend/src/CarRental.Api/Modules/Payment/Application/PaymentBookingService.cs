using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentBookingService(
    AppDbContext db,
    IClock clock,
    IUnitOfWork unitOfWork,
    ISharedLock locks,
    IBookingPaymentReader bookings,
    PaymentSummaryService summaries,
    PaymentGatewayResultService gatewayResults) : IPaymentBookingService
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

    public async Task<bool> HasOpenFinancialObligationsAsync(Guid bookingId, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is not null)
            return await ReadOpenFinancialObligationsAsync(bookingId, cancellationToken);

        // Standalone diagnostic reads must not save unrelated tracked changes.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await ReadOpenFinancialObligationsAsync(bookingId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<bool> ReadOpenFinancialObligationsAsync(Guid bookingId, CancellationToken ct)
    {
        // No gateway requests, no writes; hold the payment lock through the caller's commit.
        await locks.AcquireAsync($"payment:{bookingId:D}", ct);
        var snapshot = await bookings.GetBookingFinancialSnapshotAsync(bookingId, ct);
        if (snapshot.BookingStatus is not (BookingStatus.Completed or BookingStatus.Cancelled or BookingStatus.Rejected or BookingStatus.Expired))
            return true;

        // An outbox event is complete only for the relevant consumer. Booking events use processed_events;
        // ADVANCE_VERIFIED is the existing Payment-owned outbox workflow using ProcessedAt.
        var pendingEvents = await db.OutboxMessages.AsNoTracking().AnyAsync(m => m.AggregateId == bookingId &&
            (((m.EventType == "BOOKING_CANCELLED" || m.EventType == "TRIP_COMPLETED" || m.EventType == "BOOKING_EXCEPTION_CHANGED") &&
              !db.ProcessedEvents.Any(p => p.Consumer == "payment" && p.EventId == m.Id)) ||
             (m.EventType == "ADVANCE_VERIFIED" && m.ProcessedAt == null)), ct);
        if (pendingEvents) return true;

        var summary = await summaries.GetPaymentSummaryAsync(bookingId, ct);
        var records = await db.Set<PaymentRecord>().AsNoTracking().Where(p => p.BookingId == bookingId).ToListAsync(ct);
        var sessions = await db.Set<PaymentSession>().AsNoTracking().Where(s => s.BookingId == bookingId).ToListAsync(ct);
        var transactions = await db.Set<PaymentTransaction>().AsNoTracking().Where(t => t.BookingId == bookingId).ToListAsync(ct);
        var refunds = await db.Set<Refund>().AsNoTracking().Where(r => r.BookingId == bookingId).ToListAsync(ct);
        var cancellation = await db.Set<CancellationSettlement>().AsNoTracking().SingleOrDefaultAsync(c => c.BookingId == bookingId, ct);
        var owner = await db.Set<OwnerSettlement>().AsNoTracking().SingleOrDefaultAsync(o => o.BookingId == bookingId, ct);
        var entries = await db.Set<OwnerSettlementEntry>().AsNoTracking().Where(e => e.BookingId == bookingId).ToListAsync(ct);

        // An interrupted refund attempt is unresolved even if its parent row is inconsistent.
        if (await db.Set<RefundAttempt>().AsNoTracking().AnyAsync(a =>
            db.Set<Refund>().Any(r => r.Id == a.RefundId && r.BookingId == bookingId) &&
            (a.AttemptStatus == RefundStatus.Pending || a.AttemptStatus == RefundStatus.Unknown), ct)) return true;

        return FinancialObligationPolicy.HasOpen(snapshot, summary, records, sessions, transactions, refunds, cancellation, owner, entries);
    }

    public Task<ReconciliationResultDto> ReconcileAdvanceAsync(Guid bookingId, CancellationToken cancellationToken)
        => gatewayResults.ReconcileAdvanceAsync(bookingId, cancellationToken);

    // Joins the Booking transaction that is already holding the payment lock. Never commits.
    public async Task ApplyBookingPaymentDecisionAsync(
        PaymentApplicationDecisionDto decision, CancellationToken cancellationToken)
    {
        if (decision.Decision == PaymentApplicationDecision.IgnoreRepeat) return;

        var transaction = await db.Set<PaymentTransaction>()
            .SingleOrDefaultAsync(t => t.Id == decision.TransactionId && t.BookingId == decision.BookingId, cancellationToken)
            ?? throw new PaymentException("RESOURCE_NOT_FOUND", 404);

        // A transaction is decided only once.
        if (await db.Set<PaymentApplication>().AnyAsync(a => a.TransactionId == transaction.Id, cancellationToken))
            return;

        if (transaction.TransactionStatus != PaymentTransactionStatus.VerifiedSuccess
            || transaction.ApplicationStatus != PaymentApplicationStatus.PendingApplication)
            throw new PaymentException("PAYMENT_ALREADY_APPLIED", 409);

        var payment = await db.Set<PaymentRecord>()
            .SingleOrDefaultAsync(p => p.Id == transaction.PaymentId, cancellationToken)
            ?? throw new PaymentException("RESOURCE_NOT_FOUND", 404);

        var now = clock.UtcNow;
        var effective = decision.Decision;
        var reason = decision.ReasonCode;

        if (effective == PaymentApplicationDecision.Apply)
        {
            if (payment.PaymentKind != PaymentKind.Advance
                || payment.AppliedAmount > 0
                || transaction.Amount != payment.ExpectedAmount)
                throw new PaymentException("PAYMENT_NOT_ELIGIBLE", 409);

            payment.AppliedAmount = transaction.Amount;
            payment.PaymentRecordStatus = PaymentRecordStatus.Paid;
            payment.PaidAt = transaction.GatewayPaidAt ?? now;
            transaction.ApplicationStatus = PaymentApplicationStatus.Applied;
            transaction.AppliedAt = now;
        }
        else if (effective == PaymentApplicationDecision.ReconcileCancellation)
        {
            // Only one charge per advance obligation may count toward the cancellation settlement.
            var alreadyEligible = payment.AppliedAmount > 0
                || await db.Set<PaymentApplication>().AnyAsync(a =>
                    a.PaymentId == payment.Id && a.Decision == PaymentApplicationDecision.ReconcileCancellation,
                    cancellationToken);

            if (alreadyEligible)
            {
                effective = PaymentApplicationDecision.RefundUnapplied;
                reason = "DUPLICATE_CHARGE";
            }
            else
            {
                transaction.ApplicationStatus = PaymentApplicationStatus.CancellationOnly;
                await UpdateSettlementForLateEligibleChargeAsync(transaction, now, cancellationToken);
            }
        }

        if (effective == PaymentApplicationDecision.RefundUnapplied)
        {
            reason ??= "ADVANCE_NOT_APPLICABLE";
            transaction.ApplicationStatus = PaymentApplicationStatus.Unapplied;
            transaction.ReasonCode = reason;
            var purpose = payment.AppliedAmount > 0 ? RefundPurpose.Duplicate : RefundPurpose.LateSuccess;
            await AddRefundAsync(transaction, purpose, transaction.Amount, reason, null, now, cancellationToken);
        }

        reason ??= "ADVANCE_APPLIED";
        db.Set<PaymentApplication>().Add(new PaymentApplication
        {
            Id = Guid.NewGuid(),
            TransactionId = transaction.Id,
            BookingId = transaction.BookingId,
            PaymentId = transaction.PaymentId,
            Decision = effective,
            ReasonCode = reason,
            DecidedAt = now
        });

        AddAudit(transaction.BookingId, "PAYMENT_TRANSACTION", transaction.Id,
            WireEnum<PaymentApplicationStatus>.Format(PaymentApplicationStatus.PendingApplication),
            WireEnum<PaymentApplicationStatus>.Format(transaction.ApplicationStatus),
            "BOOKING_DECISION", reason, now);
    }

    // Durable message consumer: owns its own transaction and the payment lock.
    public Task ProcessCancellationAsync(
        BookingCancellationInstructionDto instruction, CancellationToken cancellationToken)
        => unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{instruction.BookingId:D}", token);

            // Redelivery of the same cancellation changes nothing.
            if (await db.Set<CancellationSettlement>().AnyAsync(s => s.CancellationId == instruction.CancellationId, token))
                return true;

            var snapshot = await bookings.GetBookingFinancialSnapshotAsync(instruction.BookingId, token);
            if (snapshot.BookingStatus != BookingStatus.Cancelled)
                throw new PaymentException("BOOKING_STATE_INVALID", 409);

            var now = clock.UtcNow;
            var records = await db.Set<PaymentRecord>()
                .Where(p => p.BookingId == instruction.BookingId).ToListAsync(token);
            var transactions = await db.Set<PaymentTransaction>()
                .Where(t => t.BookingId == instruction.BookingId).ToListAsync(token);
            var advance = records.SingleOrDefault(p => p.PaymentKind == PaymentKind.Advance);
            var remaining = records.SingleOrDefault(p => p.PaymentKind == PaymentKind.Remaining);
            var reasonCode = WireEnum<CancellationReasonCode>.Format(instruction.CancellationReasonCode);

            // Eligible advance: the applied charge, or the single charge classified as cancellation-only.
            long eligible = 0;
            PaymentTransaction? eligibleTransaction = null;
            if (advance is not null)
            {
                if (advance.AppliedAmount > 0)
                {
                    eligible = advance.AppliedAmount;
                    eligibleTransaction = transactions.FirstOrDefault(t =>
                        t.PaymentId == advance.Id && t.ApplicationStatus == PaymentApplicationStatus.Applied);
                }
                else
                {
                    eligibleTransaction = transactions.FirstOrDefault(t =>
                        t.PaymentId == advance.Id && t.ApplicationStatus == PaymentApplicationStatus.CancellationOnly);
                    eligible = eligibleTransaction?.Amount ?? 0;
                }
            }

            var amounts = CancellationSettlementCalculator.Calculate(eligible, instruction.FeeRateBps);
            // No external payment can arrive for an unconfirmed local QR session. Close it under the
            // same lock before evaluating cancellation obligations. Real VNPAY sessions are untouched.
            var localOpen = await db.Set<PaymentSession>().Where(s =>
                s.BookingId == instruction.BookingId && s.MerchantReference.StartsWith(LocalPaymentSimulation.Prefix)
                && (s.SessionStatus == PaymentSessionStatus.Pending || s.SessionStatus == PaymentSessionStatus.Unknown
                    || s.SessionStatus == PaymentSessionStatus.Closed)).ToListAsync(token);
            foreach (var local in localOpen)
            {
                local.SessionStatus = PaymentSessionStatus.Expired;
                local.ClosedAt = now;
            }
            if (localOpen.Count != 0) await db.SaveChangesAsync(token);
            var pending = await HasUnresolvedAsync(instruction.BookingId, null, token);

            var settlement = new CancellationSettlement
            {
                Id = Guid.NewGuid(),
                CancellationId = instruction.CancellationId,
                BookingId = instruction.BookingId,
                EligibleAdvanceAmount = amounts.EligibleAdvanceAmount,
                CancellationFeeAmount = amounts.CancellationFeeAmount,
                OrdinaryRefundAmount = amounts.OrdinaryRefundAmount,
                ReconciliationPending = pending,
                SettledAt = pending ? null : now
            };
            db.Set<CancellationSettlement>().Add(settlement);

            if (eligibleTransaction is not null)
                await AddRefundAsync(eligibleTransaction, RefundPurpose.Cancellation,
                    amounts.OrdinaryRefundAmount, reasonCode, instruction.CancellationId, now, token);

            // False completion correction: refund every applied remaining amount and reverse owner lines.
            if (instruction.PriorStatus == BookingStatus.Completed || snapshot.TripFlowVersion >= 2)
            {
                if (remaining is not null && remaining.AppliedAmount > 0)
                {
                    var remainingTransaction = transactions.FirstOrDefault(t =>
                        t.PaymentId == remaining.Id && t.ApplicationStatus == PaymentApplicationStatus.Applied);
                    if (remainingTransaction is not null)
                        await AddRefundAsync(remainingTransaction, RefundPurpose.NoTripCorrection,
                            remaining.AppliedAmount, reasonCode, instruction.CancellationId, now, token);
                }

                await ReverseRentalEntriesAsync(snapshot, instruction.CancellationId, now, token);
            }

            // No new payment is possible after cancellation.
            foreach (var record in records.Where(r =>
                         r.AppliedAmount == 0 && r.PaymentRecordStatus != PaymentRecordStatus.Closed))
            {
                record.PaymentRecordStatus = PaymentRecordStatus.Closed;
                record.ClosedAt = now;
            }

            var openSessions = await db.Set<PaymentSession>().Where(s =>
                s.BookingId == instruction.BookingId && s.SessionStatus == PaymentSessionStatus.Pending)
                .ToListAsync(token);
            foreach (var session in openSessions)
            {
                session.SessionStatus = PaymentSessionStatus.Closed;
                session.ClosedAt = now;
            }

            if (!pending)
                await RecordCancellationFeeAsync(snapshot, settlement, now, token);

            AddAudit(instruction.BookingId, "CANCELLATION_SETTLEMENT", settlement.Id, null,
                pending ? "RECONCILIATION_PENDING" : "SETTLED", "BOOKING_EVENT", reasonCode, now);
            return true;
        }, cancellationToken);

    // Durable message consumer: recognises rental earnings once the booking is fully paid.
    public Task OnTripCompletedAsync(Guid bookingId, CancellationToken cancellationToken)
        => EvaluateSettlementUnderLockAsync(bookingId, cancellationToken);

    // Durable message consumer: a resolved exception may unblock a pending settlement.
    public Task OnExceptionChangedAsync(Guid bookingId, CancellationToken cancellationToken)
        => EvaluateSettlementUnderLockAsync(bookingId, cancellationToken);

    // Completes a cancellation settlement once all unresolved gateway sessions, transactions, and refunds are settled.
    public Task TryCompletePendingCancellationSettlementAsync(Guid bookingId, CancellationToken cancellationToken)
        => unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{bookingId:D}", token);

            var settlement = await db.Set<CancellationSettlement>()
                .SingleOrDefaultAsync(s => s.BookingId == bookingId, token);
            if (settlement is null || !settlement.ReconciliationPending) return true;

            if (await HasUnresolvedAsync(bookingId, null, token)) return true;

            var hasUnresolvedRefund = await db.Set<Refund>().AsNoTracking()
                .AnyAsync(r => r.BookingId == bookingId
                    && (r.RefundStatus == RefundStatus.Pending || r.RefundStatus == RefundStatus.Unknown || r.RefundStatus == RefundStatus.Failed), token);
            if (hasUnresolvedRefund) return true;

            var now = clock.UtcNow;
            var snapshot = await bookings.GetBookingFinancialSnapshotAsync(bookingId, token);
            settlement.ReconciliationPending = false;
            settlement.SettledAt = now;

            await RecordCancellationFeeAsync(snapshot, settlement, now, token);
            AddAudit(bookingId, "CANCELLATION_SETTLEMENT", settlement.Id,
                "RECONCILIATION_PENDING", "SETTLED", "RECONCILIATION", null, now);
            return true;
        }, cancellationToken);

    private Task EvaluateSettlementUnderLockAsync(Guid bookingId, CancellationToken cancellationToken)
        => unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{bookingId:D}", token);

            var snapshot = await bookings.GetBookingFinancialSnapshotAsync(bookingId, token);
            // A stale message for a booking that is not completed changes nothing.
            if (snapshot.BookingStatus != BookingStatus.Completed) return true;

            await EvaluateRentalSettlementAsync(snapshot, clock.UtcNow, token);
            return true;
        }, cancellationToken);

    private async Task EvaluateRentalSettlementAsync(
        BookingFinancialSnapshotDto snapshot, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var settlement = await EnsureOwnerSettlementAsync(snapshot, cancellationToken);
        if (settlement.SettlementStatus == SettlementStatus.SettledSimulated) return;

        var payments = await db.Set<PaymentRecord>().AsNoTracking()
            .Where(p => p.BookingId == snapshot.BookingId).ToListAsync(cancellationToken);
        var appliedAdvance = payments.Where(p => p.PaymentKind == PaymentKind.Advance).Sum(p => p.AppliedAmount);
        var appliedRemaining = payments.Where(p => p.PaymentKind == PaymentKind.Remaining).Sum(p => p.AppliedAmount);
        var blocking = (await bookings.GetPaymentEligibilityAsync(
            snapshot.BookingId, PaymentKind.Remaining, cancellationToken)).HasBlockingException;

        if (!OwnerSettlementPolicy.CanSettleRental(
                snapshot.BookingStatus, snapshot.TotalRentalFee, appliedAdvance, appliedRemaining, blocking))
            return;

        foreach (var line in OwnerSettlementPolicy.RentalLines(snapshot.TotalRentalFee, snapshot.AdminSubsidyAmount))
            await AddEntryAsync(settlement, snapshot, line.EntryKind, line.Amount,
                snapshot.BookingId, null, now, cancellationToken);

        settlement.SettlementStatus = SettlementStatus.SettledSimulated;
        settlement.RecognizedAt = now;
    }

    // A late eligible charge arrived after the cancellation instruction was already processed.
    private async Task UpdateSettlementForLateEligibleChargeAsync(
        PaymentTransaction transaction, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var settlement = await db.Set<CancellationSettlement>()
            .SingleOrDefaultAsync(s => s.BookingId == transaction.BookingId, cancellationToken);
        // The cancellation instruction has not arrived yet; it will count this charge itself.
        if (settlement is null) return;

        var snapshot = await bookings.GetBookingFinancialSnapshotAsync(transaction.BookingId, cancellationToken);
        if (snapshot.CancellationReasonCode is not { } reason)
            throw new PaymentException("BOOKING_STATE_INVALID", 409);

        var rate = CancellationPolicy.GetFeeRateBps(
            reason, snapshot.ScheduledStartAt, snapshot.CancelledAt ?? now);
        var amounts = CancellationSettlementCalculator.Calculate(transaction.Amount, rate);

        settlement.EligibleAdvanceAmount = amounts.EligibleAdvanceAmount;
        settlement.CancellationFeeAmount = amounts.CancellationFeeAmount;
        settlement.OrdinaryRefundAmount = amounts.OrdinaryRefundAmount;

        await AddRefundAsync(transaction, RefundPurpose.Cancellation, amounts.OrdinaryRefundAmount,
            WireEnum<CancellationReasonCode>.Format(reason), settlement.CancellationId, now, cancellationToken);

        settlement.ReconciliationPending = await HasUnresolvedAsync(transaction.BookingId, transaction.Id, cancellationToken);
        if (!settlement.ReconciliationPending)
        {
            settlement.SettledAt = now;
            await RecordCancellationFeeAsync(snapshot, settlement, now, cancellationToken);
        }
    }

    private async Task RecordCancellationFeeAsync(
        BookingFinancialSnapshotDto snapshot, CancellationSettlement settlement,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (settlement.CancellationFeeAmount <= 0) return;

        var owner = await EnsureOwnerSettlementAsync(snapshot, cancellationToken);
        await AddEntryAsync(owner, snapshot, OwnerSettlementEntryKinds.CancellationFee,
            settlement.CancellationFeeAmount, settlement.CancellationId, null, now, cancellationToken);
        owner.SettlementStatus = SettlementStatus.SettledSimulated;
        owner.RecognizedAt = now;
    }

    // Appends reversal lines that reference the original lines; history is never changed.
    private async Task ReverseRentalEntriesAsync(
        BookingFinancialSnapshotDto snapshot, Guid sourceEventId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var settlement = await db.Set<OwnerSettlement>()
            .SingleOrDefaultAsync(s => s.BookingId == snapshot.BookingId, cancellationToken);
        if (settlement is null || settlement.SettlementStatus != SettlementStatus.SettledSimulated) return;

        var originals = await db.Set<OwnerSettlementEntry>().AsNoTracking()
            .Where(e => e.SettlementId == settlement.Id && e.ReversedEntryId == null
                && e.EntryKind != OwnerSettlementEntryKinds.Reversal)
            .ToListAsync(cancellationToken);

        foreach (var original in originals)
            await AddEntryAsync(settlement, snapshot, OwnerSettlementEntryKinds.Reversal,
                -original.Amount, sourceEventId, original.Id, now, cancellationToken);

        settlement.SettlementStatus = SettlementStatus.ReversedSimulated;
    }

    private async Task<OwnerSettlement> EnsureOwnerSettlementAsync(
        BookingFinancialSnapshotDto snapshot, CancellationToken cancellationToken)
    {
        var local = db.Set<OwnerSettlement>().Local.FirstOrDefault(s => s.BookingId == snapshot.BookingId);
        if (local is not null) return local;

        var existing = await db.Set<OwnerSettlement>()
            .SingleOrDefaultAsync(s => s.BookingId == snapshot.BookingId, cancellationToken);
        if (existing is not null) return existing;

        var created = new OwnerSettlement
        {
            Id = Guid.NewGuid(),
            BookingId = snapshot.BookingId,
            OwnerId = snapshot.OwnerId,
            SettlementStatus = SettlementStatus.Pending
        };
        db.Set<OwnerSettlement>().Add(created);
        return created;
    }

    private async Task AddEntryAsync(
        OwnerSettlement settlement, BookingFinancialSnapshotDto snapshot, string kind, long amount,
        Guid sourceEventId, Guid? reversedEntryId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var exists = db.Set<OwnerSettlementEntry>().Local.Any(e =>
                e.SourceEventId == sourceEventId && e.EntryKind == kind && e.ReversedEntryId == reversedEntryId)
            || await db.Set<OwnerSettlementEntry>().AnyAsync(e =>
                e.SourceEventId == sourceEventId && e.EntryKind == kind && e.ReversedEntryId == reversedEntryId,
                cancellationToken);
        if (exists) return;

        db.Set<OwnerSettlementEntry>().Add(new OwnerSettlementEntry
        {
            Id = Guid.NewGuid(),
            SettlementId = settlement.Id,
            BookingId = snapshot.BookingId,
            OwnerId = snapshot.OwnerId,
            EntryKind = kind,
            Amount = amount,
            ReversedEntryId = reversedEntryId,
            SourceEventId = sourceEventId,
            RecordedAt = now
        });
    }

    private async Task AddRefundAsync(
        PaymentTransaction transaction, RefundPurpose purpose, long amount, string reasonCode,
        Guid? cancellationId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (amount <= 0) return;

        // One refund per transaction and purpose; repeated processing must not create another.
        var duplicate = db.Set<Refund>().Local.Any(r => r.TransactionId == transaction.Id && r.RefundPurpose == purpose)
            || await db.Set<Refund>().AnyAsync(r =>
                r.TransactionId == transaction.Id && r.RefundPurpose == purpose, cancellationToken);
        if (duplicate) return;

        // Total refunds for one transaction can never exceed the verified amount.
        var existingTotal = await db.Set<Refund>().Where(r => r.TransactionId == transaction.Id)
            .SumAsync(r => r.Amount, cancellationToken)
            + db.Set<Refund>().Local.Where(r => r.TransactionId == transaction.Id).Sum(r => r.Amount);
        if (existingTotal + amount > transaction.Amount)
            throw new PaymentException("INVALID_AMOUNT", 409);

        db.Set<Refund>().Add(new Refund
        {
            Id = Guid.NewGuid(),
            BookingId = transaction.BookingId,
            TransactionId = transaction.Id,
            CancellationId = cancellationId,
            RefundPurpose = purpose,
            Amount = amount,
            RefundMethod = !transaction.IsSimulated && transaction.PaymentMethod == PaymentMethod.Vnpay
                ? RefundMethod.Vnpay
                : RefundMethod.CashSimulated,
            RefundStatus = RefundStatus.Pending,
            ReasonCode = reasonCode,
            CreatedAt = now
        });
    }

    // Unresolved means a charge or session whose outcome is not final yet.
    private async Task<bool> HasUnresolvedAsync(Guid bookingId, Guid? excludeTransactionId, CancellationToken cancellationToken)
        => await db.Set<PaymentTransaction>().AsNoTracking().AnyAsync(t =>
               t.BookingId == bookingId
               && (excludeTransactionId == null || t.Id != excludeTransactionId)
               && (t.TransactionStatus == PaymentTransactionStatus.Unknown
                   || t.ApplicationStatus == PaymentApplicationStatus.PendingApplication), cancellationToken)
           || await db.Set<PaymentSession>().AsNoTracking().AnyAsync(s =>
               s.BookingId == bookingId && (s.SessionStatus == PaymentSessionStatus.Unknown ||
                   (s.PaymentMethod == PaymentMethod.Vnpay &&
                    (s.SessionStatus == PaymentSessionStatus.Pending || s.SessionStatus == PaymentSessionStatus.Closed) &&
                    !db.Set<PaymentTransaction>().Any(t => t.SessionId == s.Id &&
                        t.TransactionStatus == PaymentTransactionStatus.VerifiedSuccess))), cancellationToken);

    private void AddAudit(
        Guid bookingId, string entityType, Guid entityId, string? previousStatus, string? newStatus,
        string source, string? reasonCode, DateTimeOffset now)
        => db.Set<PaymentAuditHistory>().Add(new PaymentAuditHistory
        {
            Id = Guid.NewGuid(),
            BookingId = bookingId,
            EntityType = entityType,
            EntityId = entityId,
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            Source = source,
            ReasonCode = reasonCode,
            RecordedAt = now
        });
}