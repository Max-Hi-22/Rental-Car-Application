using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Modules.Payment.Infrastructure;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentSessionService(
    AppDbContext db,
    IClock clock,
    IUnitOfWork unitOfWork,
    ISharedLock locks,
    IBookingPaymentReader bookings,
    IPaymentGateway gateway,
    IOptions<VnPayOptions> options)
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(15);

    public async Task<PaymentSessionDto> CreateAdvanceSessionAsync(
        Guid bookingId, Guid renterId, string clientIp, CancellationToken cancellationToken)
    {
        var returnUrl = options.Value.ReturnUrl;
        if (!options.Value.EnableLocalSimulation && string.IsNullOrWhiteSpace(returnUrl))
            throw new PaymentException("PROVIDER_NOT_CONFIGURED", 503);

        // Step 1: store the session intent under the payment lock. No gateway call inside this transaction.
        var session = await unitOfWork.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"payment:{bookingId:D}", token);

            var eligibility = await bookings.GetPaymentEligibilityAsync(bookingId, PaymentKind.Advance, token);
            if (eligibility.RenterId != renterId)
                throw new PaymentException("RESOURCE_NOT_FOUND", 404);
            if (!eligibility.IsEligible || eligibility.HasBlockingException)
                throw new PaymentException(eligibility.ReasonCode ?? "PAYMENT_NOT_ELIGIBLE", 409);

            var now = clock.UtcNow;
            // A new session needs at least 15 minutes left on the hold.
            if (eligibility.HoldExpiresAt is not { } holdExpiresAt || now + SessionLifetime > holdExpiresAt)
                throw new PaymentException("HOLD_EXPIRED", 409);

            var payment = await db.Set<PaymentRecord>()
                .SingleOrDefaultAsync(p => p.BookingId == bookingId && p.PaymentKind == PaymentKind.Advance, token)
                ?? throw new PaymentException("PAYMENT_NOT_ELIGIBLE", 409);
            if (payment.AppliedAmount > 0)
                throw new PaymentException("PAYMENT_ALREADY_APPLIED", 409);
            if (payment.ExpectedAmount != eligibility.ExpectedAmount)
                throw new PaymentException("PAYMENT_NOT_ELIGIBLE", 409);

            var active = await db.Set<PaymentSession>()
                .Where(s => s.PaymentId == payment.Id
                    && (s.SessionStatus == PaymentSessionStatus.Pending || s.SessionStatus == PaymentSessionStatus.Unknown))
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync(token);
            if (active is not null)
            {
                // A live session blocks a new one; a stale one must be reconciled with the gateway first.
                var isLive = active.SessionStatus == PaymentSessionStatus.Pending && active.ExpiresAt > now;
                if (LocalPaymentSimulation.IsReference(active.MerchantReference))
                {
                    if (options.Value.EnableLocalSimulation && isLive) return active;
                    if (active.ExpiresAt <= now)
                    {
                        active.SessionStatus = PaymentSessionStatus.Expired;
                        active.ClosedAt = now;
                        await db.SaveChangesAsync(token);
                    }
                    else throw new PaymentException("PAYMENT_SESSION_ACTIVE", 409);
                }
                else throw new PaymentException(isLive ? "PAYMENT_SESSION_ACTIVE" : "PAYMENT_RECONCILIATION_PENDING", 409);
            }

            var id = Guid.NewGuid();
            var created = new PaymentSession
            {
                Id = id,
                PaymentId = payment.Id,
                BookingId = bookingId,
                PaymentMethod = PaymentMethod.Vnpay,
                // A new merchant reference per attempt, 32 characters.
                MerchantReference = options.Value.EnableLocalSimulation ? LocalPaymentSimulation.Reference(id) : id.ToString("N"),
                ExpectedAmount = payment.ExpectedAmount,
                SessionStatus = PaymentSessionStatus.Pending,
                ExpiresAt = now + SessionLifetime,
                CreatedAt = now
            };
            db.Set<PaymentSession>().Add(created);
            return created;
        }, cancellationToken);

        if (LocalPaymentSimulation.IsReference(session.MerchantReference))
            return new PaymentSessionDto(session.Id, session.BookingId, PaymentKind.Advance,
                session.PaymentMethod, session.SessionStatus, session.ExpectedAmount, session.ExpiresAt,
                LocalPaymentSimulation.CheckoutUrl(session.Id), null, true);

        // Step 2: call the gateway outside any transaction.
        try
        {
            var result = await gateway.CreateSessionAsync(new GatewaySessionRequest(
                session.MerchantReference, session.ExpectedAmount, session.ExpiresAt, returnUrl, clientIp),
                cancellationToken);

            return new PaymentSessionDto(
                session.Id, session.BookingId, PaymentKind.Advance, session.PaymentMethod,
                session.SessionStatus, session.ExpectedAmount, session.ExpiresAt,
                result.CheckoutUrl, null, false);
        }
        catch
        {
            await CloseFailedSessionAsync(session.Id, session.BookingId);
            throw;
        }
    }

        public async Task<PaymentSessionDto> GetSessionAsync(
        Guid sessionId, Guid accountId, bool isAdmin, CancellationToken cancellationToken)
    {
        var row = await (
            from s in db.Set<PaymentSession>().AsNoTracking()
            join p in db.Set<PaymentRecord>().AsNoTracking() on s.PaymentId equals p.Id
            where s.Id == sessionId
            select new { Session = s, p.PaymentKind }).SingleOrDefaultAsync(cancellationToken)
            ?? throw new PaymentException("RESOURCE_NOT_FOUND", 404);

        var session = row.Session;
        var eligibility = await bookings.GetPaymentEligibilityAsync(session.BookingId, row.PaymentKind, cancellationToken);
        if (!isAdmin && accountId != eligibility.RenterId && accountId != eligibility.OwnerId)
            throw new PaymentException("RESOURCE_NOT_FOUND", 404);

        // The checkout link is only returned when the session is created.
        return new PaymentSessionDto(
            session.Id, session.BookingId, row.PaymentKind, session.PaymentMethod,
            session.SessionStatus, session.ExpectedAmount, session.ExpiresAt,
            options.Value.EnableLocalSimulation && LocalPaymentSimulation.IsReference(session.MerchantReference)
                && accountId == eligibility.RenterId && session.SessionStatus == PaymentSessionStatus.Pending
                && session.ExpiresAt > clock.UtcNow ? LocalPaymentSimulation.CheckoutUrl(session.Id) : null,
            session.CashDueAt, session.CashDueAt is not null || LocalPaymentSimulation.IsReference(session.MerchantReference));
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