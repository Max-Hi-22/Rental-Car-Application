using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentRemainingService(
    AppDbContext db,
    IClock clock,
    IUnitOfWork unitOfWork,
    ISharedLock locks,
    IBookingPaymentReader bookings,
    IPaymentBookingService paymentBookings)
{
    private static readonly TimeSpan CashDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(15);

    public async Task<PaymentSessionDto> CreateRemainingSessionAsync(
        Guid bookingId, Guid renterId, PaymentMethod method, CancellationToken cancellationToken)
    {
        // Paying the remaining balance by gateway is not available yet.
        if (method != PaymentMethod.CashSimulated)
            throw new PaymentException("VALIDATION_ERROR", 400);

        var session = await unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{bookingId:D}", token);

            var eligibility = await bookings.GetPaymentEligibilityAsync(bookingId, PaymentKind.Remaining, token);
            if (eligibility.RenterId != renterId)
                throw new PaymentException("RESOURCE_NOT_FOUND", 404);
            if (!eligibility.IsEligible || eligibility.HasBlockingException)
                throw new PaymentException(eligibility.ReasonCode ?? "PAYMENT_NOT_ELIGIBLE", 409);

            var payment = await db.Set<PaymentRecord>()
                .SingleOrDefaultAsync(p => p.BookingId == bookingId && p.PaymentKind == PaymentKind.Remaining, token)
                ?? throw new PaymentException("PAYMENT_NOT_ELIGIBLE", 409);
            if (payment.AppliedAmount > 0)
                throw new PaymentException("PAYMENT_ALREADY_APPLIED", 409);
            if (payment.ExpectedAmount != eligibility.ExpectedAmount)
                throw new PaymentException("PAYMENT_NOT_ELIGIBLE", 409);

            // Only one balance method at a time.
            var hasActive = await db.Set<PaymentSession>().AsNoTracking().AnyAsync(s =>
                s.PaymentId == payment.Id
                && (s.SessionStatus == PaymentSessionStatus.Pending || s.SessionStatus == PaymentSessionStatus.Unknown), token);
            if (hasActive)
                throw new PaymentException("PAYMENT_SESSION_ACTIVE", 409);

            var now = clock.UtcNow;
            var id = Guid.NewGuid();
            var created = new PaymentSession
            {
                Id = id,
                PaymentId = payment.Id,
                BookingId = bookingId,
                PaymentMethod = PaymentMethod.CashSimulated,
                MerchantReference = id.ToString("N"),
                ExpectedAmount = payment.ExpectedAmount,
                SessionStatus = PaymentSessionStatus.Pending,
                ExpiresAt = now + SessionLifetime,
                CreatedAt = now,
                CashDueAt = now + CashDelay
            };
            db.Set<PaymentSession>().Add(created);
            return created;
        }, cancellationToken);

        return new PaymentSessionDto(
            session.Id, session.BookingId, PaymentKind.Remaining, session.PaymentMethod,
            session.SessionStatus, session.ExpectedAmount, session.ExpiresAt,
            null, session.CashDueAt, true);
    }

    // Called by the cash worker when the simulated confirmation is due.
    public async Task CompleteCashSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var bookingId = await db.Set<PaymentSession>().AsNoTracking()
            .Where(s => s.Id == sessionId)
            .Select(s => (Guid?)s.BookingId)
            .SingleOrDefaultAsync(cancellationToken);
        if (bookingId is null) return;

        var applied = await unitOfWork.ExecuteAsync(
            token => ApplyCashAsync(sessionId, bookingId.Value, token), cancellationToken);

        // Evaluate the owner settlement only after the payment lock has been released.
        if (applied)
            await paymentBookings.OnTripCompletedAsync(bookingId.Value, cancellationToken);
    }

    private async Task<bool> ApplyCashAsync(Guid sessionId, Guid bookingId, CancellationToken cancellationToken)
    {
        await locks.AcquireAsync($"payment:{bookingId:D}", cancellationToken);

        var session = await db.Set<PaymentSession>().SingleAsync(s => s.Id == sessionId, cancellationToken);
        var now = clock.UtcNow;
        // Repeated or early execution changes nothing.
        if (session.PaymentMethod != PaymentMethod.CashSimulated
            || session.SessionStatus != PaymentSessionStatus.Pending
            || session.CashDueAt is not { } dueAt || dueAt > now)
            return false;

        var payment = await db.Set<PaymentRecord>().SingleAsync(p => p.Id == session.PaymentId, cancellationToken);
        var eligibility = await bookings.GetPaymentEligibilityAsync(bookingId, PaymentKind.Remaining, cancellationToken);

        // Recheck at execution time. If no longer payable, close the intent without a payment.
        if (!eligibility.IsEligible || eligibility.HasBlockingException
            || payment.AppliedAmount > 0 || payment.ExpectedAmount != session.ExpectedAmount)
        {
            session.SessionStatus = PaymentSessionStatus.Closed;
            session.ClosedAt = now;
            return false;
        }

        var transaction = new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            PaymentId = payment.Id,
            SessionId = session.Id,
            BookingId = bookingId,
            GatewayReference = $"CASH-{session.Id:N}",
            PaymentMethod = PaymentMethod.CashSimulated,
            TransactionStatus = PaymentTransactionStatus.VerifiedSuccess,
            ApplicationStatus = PaymentApplicationStatus.Applied,
            Amount = session.ExpectedAmount,
            Currency = "VND",
            GatewayPaidAt = now,
            VerifiedAt = now,
            AppliedAt = now,
            ReasonCode = "CASH_SIMULATED",
            IsSimulated = true,
            CreatedAt = now
        };
        db.Set<PaymentTransaction>().Add(transaction);
        db.Set<PaymentApplication>().Add(new PaymentApplication
        {
            Id = Guid.NewGuid(),
            TransactionId = transaction.Id,
            BookingId = bookingId,
            PaymentId = payment.Id,
            Decision = PaymentApplicationDecision.Apply,
            ReasonCode = "REMAINING_APPLIED",
            DecidedAt = now
        });

        payment.AppliedAmount = transaction.Amount;
        payment.PaymentRecordStatus = PaymentRecordStatus.Paid;
        payment.PaidAt = now;
        session.SessionStatus = PaymentSessionStatus.Succeeded;
        session.ClosedAt = now;
        return true;
    }
}