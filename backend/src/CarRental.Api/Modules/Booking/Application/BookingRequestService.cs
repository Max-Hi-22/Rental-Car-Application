using System.Security.Cryptography;
using System.Text.Json;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Booking.Application;

public sealed record BookingSubmissionResult(Guid BookingId, bool IsReplay);

public sealed class BookingRequestService(AppDbContext db, IServiceProvider services, IClock clock,
    IUnitOfWork unitOfWork, ISharedLock locks, IVehicleScheduleLock scheduleLock, IBookingOccupancyReader occupancy)
{
    private const string Operation = "booking.submit";
    // Do not expose quote ownership or internal resource identifiers.
    private static string QuoteRejectionCode(string? code) => code switch
    {
        "QUOTE_EXPIRED" => ErrorCodes.QuoteExpired,
        "PROMOTION_NOT_FOUND" or "PROMOTION_EXPIRED" or "PROMOTION_NOT_ELIGIBLE" or
        "PROMOTION_QUOTA_EXHAUSTED" or "PROMOTION_ACCOUNT_LIMIT" or "PROMOTION_CHANGED" or
        "PROMOTION_INVALID_DISCOUNT" or "VEHICLE_UNAVAILABLE" or "VEHICLE_SCHEDULE_CONFLICT" => code,
        _ => ErrorCodes.QuoteChanged
    };
    private T Require<T>() where T : class => services.GetService<T>()
        ?? throw new BookingRequestException("DEPENDENCY_UNAVAILABLE", 503);

    private async Task CheckEligibilityAsync(Guid renterId, VehicleBookingInfoDto vehicle, DateTimeOffset start,
        DateTimeOffset end, CancellationToken ct)
    {
        if (renterId == Guid.Empty || renterId == vehicle.OwnerId)
            throw new BookingRequestException("SELF_RENTAL_NOT_ALLOWED", 403);
        var account = Require<IAccountEligibilityService>();
        var renter = await account.GetRentalEligibilityAsync(renterId, WireEnum<VehicleType>.Format(vehicle.VehicleType), end, ct);
        if (!renter.IsEligible) throw new BookingRequestException(renter.ReasonCode ?? "RENTER_NOT_ELIGIBLE", 403);
        var owner = await account.GetOwnerEligibilityAsync(vehicle.OwnerId, ct);
        if (!owner.IsEligible) throw new BookingRequestException(owner.ReasonCode ?? "OWNER_NOT_ELIGIBLE", 409);
        var eligible = await Require<IVehicleBookingReader>().CheckVehicleEligibilityAsync(vehicle.VehicleId, start, end, false, ct);
        if (!eligible.IsEligible) throw new BookingRequestException(eligible.ReasonCode ?? "VEHICLE_UNAVAILABLE", 409);
        var available = await occupancy.CheckConflictAsync(vehicle.VehicleId, start, end, null, ct);
        if (!available.IsAvailable) throw new BookingRequestException(available.ReasonCode ?? "VEHICLE_UNAVAILABLE", 409);
    }

    public async Task<RentalQuoteDto> QuoteAsync(Guid renterId, QuoteRequest request, CancellationToken ct)
    {
        var start = request.ScheduledStartAt.ToUniversalTime(); var end = request.ScheduledEndAt.ToUniversalTime();
        BookingRequestPolicy.ValidatePeriod(request.VehicleId, start, end, clock.UtcNow);
        var vehicle = await Require<IVehicleBookingReader>().GetVehicleBookingInfoAsync(request.VehicleId, ct);
        if (vehicle.VehicleId != request.VehicleId) throw new BookingRequestException("VEHICLE_UNAVAILABLE", 409);
        await CheckEligibilityAsync(renterId, vehicle, start, end, ct);
        var quote = await Require<IPaymentQuoteService>().CreateQuoteAsync(new(renterId, request.VehicleId, start, end, request.PromotionCode), ct);
        if (quote.VehicleId != request.VehicleId || quote.ScheduledStartAt != start || quote.ScheduledEndAt != end || quote.QuoteId == Guid.Empty || quote.ExpiresAt <= clock.UtcNow)
            throw new BookingRequestException("QUOTE_INVALID", 409);
        return BookingRequestPolicy.CustomerQuote(quote);
    }

    private async Task<BookingSubmissionResult?> ReplayAsync(Guid renterId, string key, byte[] hash, CancellationToken ct)
    {
        var row = await db.IdempotencyKeys.AsNoTracking().SingleOrDefaultAsync(x => x.AccountId == renterId && x.Operation == Operation && x.Key == key, ct);
        if (row is null) return null;
        if (!CryptographicOperations.FixedTimeEquals(row.RequestHash, hash))
            throw new BookingRequestException("IDEMPOTENCY_PAYLOAD_MISMATCH", 409);
        if (row.ResourceId is not Guid id || row.ResultStatus != 201)
            throw new BookingRequestException("BOOKING_REQUEST_PROCESSING", 409);
        return new(id, true);
    }

    // Internal application command. Public POST /bookings is wired only after BookingDetailDto is ready.
    public async Task<BookingSubmissionResult> SubmitAsync(Guid renterId, CreateBookingRequest request, string? idempotencyKey, CancellationToken ct)
    {
        if (renterId == Guid.Empty || request.QuoteId == Guid.Empty || !request.CollateralAcknowledged || !Enum.IsDefined(request.CollateralType))
            throw new BookingRequestException("INVALID_BOOKING_REQUEST", 400);
        var key = BookingRequestPolicy.NormalizeKey(idempotencyKey);
        var hash = BookingRequestPolicy.Fingerprint(request);
        if (await ReplayAsync(renterId, key, hash, ct) is { } replay) return replay;
        var payment = Require<IPaymentQuoteService>();
        var initial = await payment.GetQuoteAsync(request.QuoteId, ct);
        var candidate = await Require<IVehicleBookingReader>().GetVehicleBookingInfoAsync(initial.VehicleId, ct);
        return await unitOfWork.ExecuteAsync(async token =>
        {
            foreach (var account in new[] { renterId, candidate.OwnerId }.Distinct().OrderBy(x => x.ToString("D"), StringComparer.Ordinal))
                await locks.AcquireAsync($"account:{account:D}", token);
            if (await ReplayAsync(renterId, key, hash, token) is { } existing) return existing;
            await scheduleLock.AcquireAsync(candidate.VehicleIdentityId, token);
            var vehicle = await Require<IVehicleBookingReader>().GetVehicleBookingInfoAsync(initial.VehicleId, token);
            if (vehicle.VehicleIdentityId != candidate.VehicleIdentityId || vehicle.OwnerId != candidate.OwnerId || vehicle.VehicleId != initial.VehicleId)
                throw new BookingRequestException("VEHICLE_CHANGED", 409);
            var now = clock.UtcNow;
            BookingRequestPolicy.ValidatePeriod(vehicle.VehicleId, initial.ScheduledStartAt, initial.ScheduledEndAt, now);
            await CheckEligibilityAsync(renterId, vehicle, initial.ScheduledStartAt, initial.ScheduledEndAt, token);
            // Validation MUST bind quote to renter and current terms. GetQuote alone is not authorization.
            var validation = await payment.ValidateQuoteAsync(request.QuoteId, new(renterId, vehicle.VehicleId,
                initial.ScheduledStartAt, initial.ScheduledEndAt, initial.PromotionCode), token);
            if (!validation.IsValid)
                throw new BookingRequestException(QuoteRejectionCode(validation.ReasonCode), 409);
            if (validation.Quote is not { } quote || quote.QuoteId != request.QuoteId ||
                !BookingRequestPolicy.SameTerms(initial, quote))
                throw new BookingRequestException(ErrorCodes.QuoteChanged, 409);
            if (quote.ExpiresAt <= clock.UtcNow)
                throw new BookingRequestException(ErrorCodes.QuoteExpired, 409);
            if (await db.Set<RentalBooking>().AnyAsync(x => x.QuoteId == request.QuoteId, token))
                throw new BookingRequestException("QUOTE_ALREADY_USED", 409);
            if (!quote.AllowedCollateralTypes.Contains(request.CollateralType))
                throw new BookingRequestException("INVALID_COLLATERAL", 400);
            var booking = BookingSnapshotFactory.CreatePending(renterId, vehicle, quote, request.CollateralType, true, clock.UtcNow);
            await locks.AcquireAsync($"booking:{booking.Id:D}", token);
            db.Set<RentalBooking>().Add(booking);
            db.Set<BookingStatusHistory>().Add(BookingSnapshotFactory.InitialHistory(booking, booking.CreatedAt));
            // Flush within the SAME outer SQL transaction so dependent services can read FK targets. No commit here.
            await db.SaveChangesAsync(token);
            if (booking.PromotionId is Guid promotionId)
            {
                if (booking.PromotionVersion is not int version || booking.PromotionCode is not { } code)
                    throw new BookingRequestException("QUOTE_INVALID", 409);
                await locks.AcquireAsync($"promotion:{promotionId:D}", token);
                await Require<IPromotionRedemptionService>().ReserveAsync(new(booking.Id, booking.QuoteId,
                    renterId, booking.VehicleId, booking.OwnerId, booking.ScheduledStartAt, booking.ScheduledEndAt,
                    booking.PricingMode, booking.BillableUnits, booking.BaseRentalFee, promotionId, version, code, booking.DiscountAmount), token);
            }
            await locks.AcquireAsync($"payment:{booking.Id:D}", token);
            await Require<IPaymentBookingService>().InitializeObligationsAsync(new(booking.Id, booking.RenterId, booking.OwnerId,
                booking.VehicleId, booking.VehicleIdentityId, booking.BookingStatus, booking.ScheduledStartAt, booking.ScheduledEndAt,
                null, null, null, booking.BaseRentalFee, booking.DiscountAmount, booking.TotalRentalFee, booking.AdvancePaymentAmount,
                booking.RemainingRentalFee, booking.AdminSubsidyAmount, booking.OwnerDiscountAmount, booking.OwnerRentalEntitlement,
                booking.FundingSource, booking.PromotionId, booking.PromotionVersion, booking.Currency, booking.BillingPolicyVersion,
                booking.CancellationPolicyVersion, null, booking.StateVersion), token);
            db.OutboxMessages.Add(new OutboxMessage { EventType = "BOOKING_STATUS_CHANGED", AggregateId = booking.Id,
                SchemaVersion = 1, OccurredAt = booking.CreatedAt, NextAttemptAt = booking.CreatedAt,
                PayloadJson = JsonSerializer.Serialize(new { bookingId = booking.Id, previousStatus = (string?)null,
                    newStatus = "PENDING", version = booking.StateVersion, reasonCode = "BOOKING_SUBMITTED" }) });
            db.ScheduledJobs.Add(new ScheduledJob { JobType = "BOOKING_PENDING_EXPIRY", EntityId = booking.Id,
                JobKey = $"booking:pending-expiry:{booking.Id:D}", DueAt = booking.ResponseDeadlineAt, Status = "PENDING" });
            db.ScheduledJobs.Add(new ScheduledJob { JobType = "BOOKING_RESPONSE_REMINDER", EntityId = booking.Id,
                JobKey = $"booking:response-reminder:{booking.Id:D}", DueAt = BookingReminderPolicy.DueAt(booking.ResponseDeadlineAt, TimeSpan.FromHours(1), booking.CreatedAt), Status = "PENDING" });
            db.IdempotencyKeys.Add(new IdempotencyKey { AccountId = renterId, Operation = Operation, Key = key,
                RequestHash = hash, ResultStatus = 201, ResourceId = booking.Id, CreatedAt = booking.CreatedAt,
                ExpiresAt = booking.CreatedAt.AddDays(7) });
            return new BookingSubmissionResult(booking.Id, false);
        }, ct);
    }
}
