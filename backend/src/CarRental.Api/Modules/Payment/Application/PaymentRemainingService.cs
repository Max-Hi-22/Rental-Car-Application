using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Modules.Payment.Infrastructure;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentRemainingService(
    AppDbContext db,
    IClock clock,
    IUnitOfWork unitOfWork,
    ISharedLock locks,
    IBookingPaymentReader bookings,
    IPaymentBookingService paymentBookings,
    IPaymentGateway gateway,
    IOptions<VnPayOptions> options,
    PaymentGatewayResultService gatewayResults)
{
    private static readonly TimeSpan CashDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(15);

    public async Task<PaymentSessionDto> CreateRemainingSessionAsync(
        Guid bookingId, Guid renterId, PaymentMethod method, string clientIp,
        CancellationToken cancellationToken)
    {
        if (method != PaymentMethod.Vnpay && method != PaymentMethod.CashSimulated)
            throw new PaymentException("VALIDATION_ERROR", 400);

        var returnUrl = options.Value.ReturnUrl;
        if (method == PaymentMethod.Vnpay && !options.Value.EnableLocalSimulation && string.IsNullOrWhiteSpace(returnUrl))
            throw new PaymentException("PROVIDER_NOT_CONFIGURED", 503);

        // Authorize before any gateway reconciliation or other side effects.
        var initialEligibility = await bookings.GetPaymentEligibilityAsync(bookingId, PaymentKind.Remaining, cancellationToken);
        if (initialEligibility.RenterId != renterId)
            throw new PaymentException("RESOURCE_NOT_FOUND", 404);
        if (!initialEligibility.IsEligible || initialEligibility.HasBlockingException)
            throw new PaymentException(initialEligibility.ReasonCode ?? "PAYMENT_NOT_ELIGIBLE", 409);

        if (method == PaymentMethod.Vnpay && options.Value.EnableLocalSimulation)
        {
            var live = await (from s in db.Set<PaymentSession>().AsNoTracking()
                join p in db.Set<PaymentRecord>().AsNoTracking() on s.PaymentId equals p.Id
                where s.BookingId == bookingId && p.PaymentKind == PaymentKind.Remaining
                    && s.MerchantReference.StartsWith(LocalPaymentSimulation.Prefix)
                    && s.SessionStatus == PaymentSessionStatus.Pending && s.ExpiresAt > clock.UtcNow
                select s).SingleOrDefaultAsync(cancellationToken);
            if (live is not null)
                return new PaymentSessionDto(live.Id, bookingId, PaymentKind.Remaining, live.PaymentMethod,
                    live.SessionStatus, live.ExpectedAmount, live.ExpiresAt, LocalPaymentSimulation.CheckoutUrl(live.Id), null, true);
        }

        // Settle any abandoned gateway session first, so the customer can switch method.
        var reconciliation = await gatewayResults.ReconcileAsync(bookingId, PaymentKind.Remaining, cancellationToken);
        if (reconciliation.Status == ReconciliationStatuses.Unknown)
            throw new PaymentException("PAYMENT_RECONCILIATION_PENDING", 409);

        // Step 1: store the session intent under the payment lock. No gateway call inside this transaction.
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
                && (s.SessionStatus == PaymentSessionStatus.Pending || s.SessionStatus == PaymentSessionStatus.Unknown ||
                    (s.PaymentMethod == PaymentMethod.Vnpay && s.SessionStatus == PaymentSessionStatus.Closed)), token);
            if (hasActive)
                throw new PaymentException("PAYMENT_SESSION_ACTIVE", 409);

            var now = clock.UtcNow;
            var id = Guid.NewGuid();
            var created = new PaymentSession
            {
                Id = id,
                PaymentId = payment.Id,
                BookingId = bookingId,
                PaymentMethod = method,
                MerchantReference = method == PaymentMethod.Vnpay && options.Value.EnableLocalSimulation ? LocalPaymentSimulation.Reference(id) : id.ToString("N"),
                ExpectedAmount = payment.ExpectedAmount,
                SessionStatus = PaymentSessionStatus.Pending,
                ExpiresAt = now + SessionLifetime,
                CreatedAt = now,
                CashDueAt = method == PaymentMethod.CashSimulated ? now + CashDelay : null
            };
            db.Set<PaymentSession>().Add(created);
            return created;
        }, cancellationToken);

        if (method == PaymentMethod.CashSimulated)
        {
            return new PaymentSessionDto(
                session.Id, session.BookingId, PaymentKind.Remaining, session.PaymentMethod,
                session.SessionStatus, session.ExpectedAmount, session.ExpiresAt,
                null, session.CashDueAt, true);
        }

        if (LocalPaymentSimulation.IsReference(session.MerchantReference))
            return new PaymentSessionDto(session.Id, session.BookingId, PaymentKind.Remaining,
                session.PaymentMethod, session.SessionStatus, session.ExpectedAmount, session.ExpiresAt,
                LocalPaymentSimulation.CheckoutUrl(session.Id), null, true);

        // Step 2: call the gateway outside any transaction.
        try
        {
            var result = await gateway.CreateSessionAsync(new GatewaySessionRequest(
                session.MerchantReference, session.ExpectedAmount, session.ExpiresAt, returnUrl, clientIp),
                cancellationToken);

            return new PaymentSessionDto(
                session.Id, session.BookingId, PaymentKind.Remaining, session.PaymentMethod,
                session.SessionStatus, session.ExpectedAmount, session.ExpiresAt,
                result.CheckoutUrl, null, false);
        }
        catch
        {
            await CloseFailedSessionAsync(session.Id, session.BookingId);
            throw;
        }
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

    private Task<bool> CloseFailedSessionAsync(Guid sessionId, Guid bookingId)
        => unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{bookingId:D}", token);
            var stored = await db.Set<PaymentSession>().SingleAsync(s => s.Id == sessionId, token);
            if (stored.SessionStatus == PaymentSessionStatus.Pending)
            {
                stored.SessionStatus = PaymentSessionStatus.Failed;
                stored.ClosedAt = clock.UtcNow;
            }
            return true;
        }, CancellationToken.None);
}