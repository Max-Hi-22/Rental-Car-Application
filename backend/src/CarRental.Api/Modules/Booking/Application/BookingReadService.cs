using System.Text.Json;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Booking.Application;

public sealed record BookingVehicleSnapshot(Guid VehicleId, string Brand, string Model, VehicleType VehicleType,
    string ProvinceCode, string DistrictName, string? LicensePlate);
public sealed record BookingParticipantContact(string DisplayName, string? Phone, string Email);
public sealed record BookingDetailDto(Guid BookingId, Guid VehicleId, Guid? RenterId, Guid? OwnerId,
    string VehicleName, DateTimeOffset ScheduledStartAt, DateTimeOffset ScheduledEndAt, BookingStatus BookingStatus,
    OverallPaymentStatus PaymentStatus, long TotalRentalFee, string Currency, DateTimeOffset ResponseDeadlineAt,
    DateTimeOffset? HoldExpiresAt, bool HasBlockingException, DateTimeOffset CreatedAt, string Version,
    RentalQuoteDto PriceSnapshot, BookingVehicleSnapshot VehicleSnapshot, CollateralType CollateralType,
    bool CollateralAcknowledged, string? PickupAddress, BookingParticipantContact? ParticipantContact,
    DateTimeOffset? ConfirmedAt, DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt, DateTimeOffset? CancelledAt,
    CancellationReasonCode? CancellationReasonCode, IReadOnlyList<BookingHistoryDto> StatusHistory,
    PaymentSummaryDto PaymentSummary, IReadOnlyList<string> AllowedActions, int TripFlowVersion = 1,
    DateTimeOffset? PickupReadyAt = null, DateTimeOffset? ReturnReadyAt = null, bool? CollateralReturned = null);

public static class BookingReadPolicy
{
    public static BookingStatus? ParseStatus(string? value)
    {
        if (string.IsNullOrEmpty(value)) return null;
        try { return WireEnum<BookingStatus>.Parse(value); }
        catch (ArgumentException) { throw new BookingRequestException("INVALID_BOOKING_FILTER", 400); }
    }
    public static bool CanView(RentalBooking booking, Guid actorId, bool isAdmin)
        => actorId != Guid.Empty && (isAdmin || booking.RenterId == actorId || booking.OwnerId == actorId);
    public static bool CanSeePickup(RentalBooking booking, Guid actorId, bool isAdmin)
        => CanView(booking, actorId, isAdmin) && booking.ConfirmedAt.HasValue;
    // Conservative interim policy: live counterparty contact only for confirmed/in-progress trips.
    public static bool CanSeeContact(RentalBooking booking, Guid actorId)
        => booking.ConfirmedAt.HasValue && (booking.BookingStatus is BookingStatus.Confirmed or BookingStatus.InProgress) &&
           (booking.RenterId == actorId || booking.OwnerId == actorId);
    public static BookingVehicleSnapshot ProjectVehicle(RentalBooking booking, bool showPlate)
    {
        using var doc = JsonDocument.Parse(booking.VehicleSnapshotJson);
        var data = doc.RootElement;
        return new(booking.VehicleId, data.GetProperty("brand").GetString() ?? "", data.GetProperty("model").GetString() ?? "",
            data.GetProperty("vehicleType").Deserialize<VehicleType>(), data.GetProperty("provinceCode").GetString() ?? "",
            data.GetProperty("districtName").GetString() ?? "", showPlate ? data.GetProperty("licensePlate").GetString() : null);
    }
}

public sealed class BookingReadService(AppDbContext db, IServiceProvider services, IClock clock)
{
    private T Require<T>() where T : class => services.GetService<T>()
        ?? throw new BookingRequestException("DEPENDENCY_UNAVAILABLE", 503);

    private async Task<PaymentSummaryDto> PaymentAsync(Guid bookingId, CancellationToken ct)
    {
        var result = await Require<IPaymentBookingService>().GetPaymentSummaryAsync(bookingId, ct);
        if (result.BookingId != bookingId) throw new BookingRequestException("PAYMENT_SUMMARY_INVALID", 503);
        return result;
    }

    private static BookingSummaryDto Summary(RentalBooking b, Guid actorId, bool admin, PaymentSummaryDto payment, bool blocking)
    {
        var v = BookingReadPolicy.ProjectVehicle(b, false);
        // Blocking state is read from persisted exception cases.
        return new(b.Id, b.VehicleId, admin || b.RenterId == actorId ? b.RenterId : null,
            admin || b.OwnerId == actorId ? b.OwnerId : null, $"{v.Brand} {v.Model}".Trim(), b.ScheduledStartAt,
            b.ScheduledEndAt, b.BookingStatus, payment.PaymentStatus, b.TotalRentalFee, b.Currency, b.ResponseDeadlineAt,
            b.HoldExpiresAt, blocking, b.CreatedAt, Convert.ToBase64String(b.Version));
    }

    public async Task<PagedDto<BookingSummaryDto>> ListAsync(Guid actorId, bool ownerView, Guid? vehicleId, BookingStatus? status,
        DateTimeOffset? fromDate, DateTimeOffset? toDate, string? q, int page, int pageSize, CancellationToken ct, bool adminView = false, Guid? ownerId = null, Guid? renterId = null)
    {
        if (actorId == Guid.Empty || page < 1 || page > 1_000_000 || pageSize < 1 || pageSize > 50 ||
            (fromDate.HasValue && toDate.HasValue && fromDate.Value >= toDate.Value) ||
            (status.HasValue && !Enum.IsDefined(status.Value)))
            throw new BookingRequestException("INVALID_BOOKING_FILTER", 400);
        var query = db.Set<RentalBooking>().AsNoTracking().AsQueryable();
        if (!adminView) query = query.Where(x => ownerView ? x.OwnerId == actorId : x.RenterId == actorId);
        if (adminView && ownerId.HasValue) query = query.Where(x => x.OwnerId == ownerId.Value);
        if (adminView && renterId.HasValue) query = query.Where(x => x.RenterId == renterId.Value);
        if (vehicleId.HasValue) query = query.Where(x => x.VehicleId == vehicleId.Value);
        if (status.HasValue) query = query.Where(x => x.BookingStatus == status.Value);
        if (fromDate.HasValue) query = query.Where(x => x.ScheduledStartAt >= fromDate.Value);
        if (toDate.HasValue) query = query.Where(x => x.ScheduledStartAt < toDate.Value);
        var term = q?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(term))
        {
            if (term.Length > 36 || term.Any(c => !Uri.IsHexDigit(c) && c != '-'))
                throw new BookingRequestException("INVALID_BOOKING_SEARCH", 400);
            query = query.Where(x => x.Id.ToString().ToLower().StartsWith(term));
        }
        var count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var items = new List<BookingSummaryDto>(rows.Count);
        // Existing Payment contract exposes a single-booking read only. Bounded, sequential calls;
        // do not run parallel operations on the same scoped DbContext.
        var ids = rows.Select(x => x.Id).ToArray();
        var blocked = await db.Set<BookingException>().AsNoTracking().Where(x => ids.Contains(x.BookingId) && x.ExceptionStatus == BookingExceptionStatus.Open && x.IsBlocking).Select(x => x.BookingId).ToListAsync(ct);
        foreach (var row in rows) items.Add(Summary(row, actorId, adminView, await PaymentAsync(row.Id, ct), blocked.Contains(row.Id)));
        return new(items, page, pageSize, count, (int)Math.Ceiling(count / (double)pageSize));
    }

    public async Task<BookingDetailDto> DetailAsync(Guid bookingId, Guid actorId, bool admin, bool effectiveOwner, CancellationToken ct)
    {
        var b = await db.Set<RentalBooking>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == bookingId, ct);
        if (b is null || !BookingReadPolicy.CanView(b, actorId, admin)) throw new BookingRequestException("BOOKING_NOT_FOUND", 404);
        var payment = await PaymentAsync(bookingId, ct);
        var blocking = await db.Set<BookingException>().AnyAsync(x => x.BookingId == b.Id && x.ExceptionStatus == BookingExceptionStatus.Open && x.IsBlocking, ct);
        var s = Summary(b, actorId, admin, payment, blocking);
        // Historical amounts come from the immutable Booking snapshot. Only missing quote metadata
        // is retrieved from the original Payment quote, not a new quote or the current rate.
        var original = await Require<IPaymentQuoteService>().GetQuoteAsync(b.QuoteId, ct);
        if (original.QuoteId != b.QuoteId || original.VehicleId != b.VehicleId || original.ScheduledStartAt != b.ScheduledStartAt || original.ScheduledEndAt != b.ScheduledEndAt)
            throw new BookingRequestException("QUOTE_HISTORY_UNAVAILABLE", 503);
        var price = original with { PricingMode = b.PricingMode, DurationMinutes = b.DurationMinutes,
            BillableUnits = b.BillableUnits, UnitRate = b.UnitRate, BaseRentalFee = b.BaseRentalFee,
            DiscountAmount = b.DiscountAmount, TotalRentalFee = b.TotalRentalFee, AdvancePaymentAmount = b.AdvancePaymentAmount,
            RemainingRentalFee = b.RemainingRentalFee, AdminSubsidyAmount = b.AdminSubsidyAmount, OwnerDiscountAmount = b.OwnerDiscountAmount,
            OwnerRentalEntitlement = b.OwnerRentalEntitlement, Currency = b.Currency, PromotionCode = b.PromotionCode,
            PromotionId = b.PromotionId, PromotionVersion = b.PromotionVersion, FundingSource = b.FundingSource,
            BillingPolicyVersion = b.BillingPolicyVersion, CancellationPolicyVersion = b.CancellationPolicyVersion,
            CollateralPolicyVersion = b.CollateralPolicyVersion };
        if (!admin && actorId != b.OwnerId) price = BookingRequestPolicy.CustomerQuote(price);
        var showPickup = BookingReadPolicy.CanSeePickup(b, actorId, admin);
        BookingParticipantContact? contact = null;
        if (BookingReadPolicy.CanSeeContact(b, actorId))
        {
            var other = actorId == b.RenterId ? b.OwnerId : b.RenterId;
            var info = await Require<IAccountEligibilityService>().GetAccountContactAsync(other, ct);
            if (info.AccountId == other) contact = new(info.DisplayName, info.Phone, info.Email);
        }
        var history = await db.Set<BookingStatusHistory>().AsNoTracking().Where(x => x.BookingId == bookingId)
            .OrderBy(x => x.StateVersion).Select(x => new BookingHistoryDto(x.PreviousStatus, x.NewStatus, x.TransitionSource,
                x.EffectiveAt, x.RecordedAt, x.ReasonCode)).ToListAsync(ct);
        var actions = new List<string>();
        if (effectiveOwner && actorId == b.OwnerId && b.BookingStatus == BookingStatus.Pending && BookingRules.CanRespond(clock.UtcNow, b.ResponseDeadlineAt))
        { actions.Add("ACCEPT"); actions.Add("REJECT"); }
        if (!blocking && (actorId == b.RenterId || actorId == b.OwnerId) && BookingRules.CanCancelNormally(b.BookingStatus, actorId == b.RenterId, clock.UtcNow, b.ScheduledStartAt)) actions.Add("CANCEL");
        // Server advertises available actions; the target service still revalidates every write.
        var isRenter = actorId == b.RenterId;
        var isOwner = actorId == b.OwnerId && effectiveOwner;
        if (isOwner && !admin && TripReturnPolicy.CanConfirmReturn(b, clock.UtcNow, services.GetService<BookingTripSimulation>()?.Enabled == true)
            && TripReturnPolicy.FullyPaid(b, payment)) actions.Add("CONFIRM_RETURN");
        if ((isRenter || isOwner) && ExceptionPolicy.CanReport(b.BookingStatus, b.CompletedAt, clock.UtcNow))
        {
            actions.Add("REPORT_EXCEPTION");
            if (await db.Set<BookingException>().AnyAsync(x => x.BookingId == b.Id && x.ExceptionStatus == BookingExceptionStatus.Open, ct)) actions.Add("APPEND_EXCEPTION_REPORT");
        }
        var review = await db.Set<VehicleReview>().AsNoTracking().SingleOrDefaultAsync(x => x.BookingId == b.Id, ct);
        var reviewEligible = ReviewPolicy.Eligible(b.BookingStatus, blocking);
        if (isRenter)
        {
            if (!admin && services.GetService<BookingTripSimulation>() is { } simulation &&
                await simulation.AvailableActionAsync(b, actorId, blocking, ct) is { } demoAction)
                actions.Add(demoAction);
            if (review is null && reviewEligible) actions.Add("SUBMIT_REVIEW");
            if (review is { DeletedAt: null })
            {
                actions.Add("DELETE_REVIEW");
                if (reviewEligible) actions.Add("UPDATE_REVIEW");
            }
            if (payment.PaymentEligible && payment.EligiblePaymentKinds.Contains(PaymentKind.Advance)) actions.Add("PAY_ADVANCE");
            if (payment.PaymentEligible && payment.EligiblePaymentKinds.Contains(PaymentKind.Remaining)) actions.Add("PAY_REMAINING");
        }
        if (isOwner && review is not null)
        {
            var reply = await db.Set<VehicleReviewReply>().AsNoTracking().SingleOrDefaultAsync(x => x.ReviewId == review.Id, ct);
            if (reply is { DeletedAt: null }) actions.Add("DELETE_REVIEW_REPLY");
            if (reviewEligible && review.DeletedAt is null && review.ModerationStatus == ReviewModerationStatus.Visible)
            {
                if (reply is null) actions.Add("SUBMIT_REVIEW_REPLY");
                else if (reply.DeletedAt is null) actions.Add("UPDATE_REVIEW_REPLY");
            }
        }
        return new(s.BookingId, s.VehicleId, s.RenterId, s.OwnerId, s.VehicleName, s.ScheduledStartAt, s.ScheduledEndAt,
            s.BookingStatus, s.PaymentStatus, s.TotalRentalFee, s.Currency, s.ResponseDeadlineAt, s.HoldExpiresAt,
            s.HasBlockingException, s.CreatedAt, s.Version, price, BookingReadPolicy.ProjectVehicle(b, showPickup),
            b.CollateralType, b.CollateralAcknowledged, showPickup ? b.PickupAddressSnapshot : null, contact,
            b.ConfirmedAt, b.StartedAt, b.CompletedAt, b.CancelledAt, b.CancellationReasonCode, history, payment, actions, b.TripFlowVersion, b.PickupReadyAt, b.ReturnReadyAt, b.CollateralReturned);
    }
}
