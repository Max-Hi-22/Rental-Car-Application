using System.Text.Json;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Booking.Application;

public static class BookingSnapshotFactory
{
    // Call only after verifying renter/owner/vehicle eligibility and obtaining a validated
    // internal quote from IPaymentQuoteService under the shared transaction locks.
    // This factory performs no database writes, payment or promotion reservation.
    public static RentalBooking CreatePending(Guid renterId, VehicleBookingInfoDto vehicle,
        RentalQuoteDto quote, CollateralType collateralType, bool acknowledged, DateTimeOffset now)
    {
        now = now.ToUniversalTime();
        if (renterId == Guid.Empty || vehicle.OwnerId == Guid.Empty || renterId == vehicle.OwnerId)
            throw new ArgumentException("Invalid booking participants.");
        if (quote.QuoteId == Guid.Empty || vehicle.VehicleId == Guid.Empty || vehicle.VehicleIdentityId == Guid.Empty || quote.VehicleId != vehicle.VehicleId || quote.ExpiresAt <= now)
            throw new ArgumentException("Invalid or expired quote.");
        var start = quote.ScheduledStartAt.ToUniversalTime();
        var end = quote.ScheduledEndAt.ToUniversalTime();
        var periodError = BookingRules.ValidateRentalPeriod(start, end, now);
        if (periodError is not null) throw new ArgumentException(periodError);
        if (!acknowledged || !Enum.IsDefined(collateralType) || !quote.AllowedCollateralTypes.Contains(collateralType))
            throw new ArgumentException("Collateral must be acknowledged and allowed.");
        // Payment must validate the quote and return its complete internal snapshot.
        // Do not calculate, infer or default financial amounts in Booking.
        if (quote.Currency != "VND" || quote.DurationMinutes != (int)(end - start).TotalMinutes)
            throw new ArgumentException("Invalid quote currency or rental duration.");
        if (new[] { quote.BillingPolicyVersion, quote.CancellationPolicyVersion, quote.CollateralPolicyVersion }
            .Any(version => string.IsNullOrWhiteSpace(version) || version.Length > 32))
            throw new ArgumentException("Invalid quote policy version.");
        if (quote.AdminSubsidyAmount is not long subsidy ||
            quote.OwnerDiscountAmount is not long ownerDiscount ||
            quote.OwnerRentalEntitlement is not long entitlement ||
            quote.FundingSource is not FundingSource fundingSource)
            throw new ArgumentException("Payment must provide the complete internal quote snapshot.");
        return new RentalBooking
        {
            Id = Guid.NewGuid(), RenterId = renterId, OwnerId = vehicle.OwnerId,
            TripFlowVersion = 2,
            VehicleId = vehicle.VehicleId, VehicleIdentityId = vehicle.VehicleIdentityId, QuoteId = quote.QuoteId,
            ScheduledStartAt = start, ScheduledEndAt = end, PricingMode = quote.PricingMode,
            DurationMinutes = quote.DurationMinutes, BillableUnits = quote.BillableUnits, UnitRate = quote.UnitRate,
            BaseRentalFee = quote.BaseRentalFee, DiscountAmount = quote.DiscountAmount, TotalRentalFee = quote.TotalRentalFee,
            AdvancePaymentAmount = quote.AdvancePaymentAmount, RemainingRentalFee = quote.RemainingRentalFee,
            AdminSubsidyAmount = subsidy, OwnerDiscountAmount = ownerDiscount, OwnerRentalEntitlement = entitlement,
            Currency = quote.Currency, BillingPolicyVersion = quote.BillingPolicyVersion,
            CancellationPolicyVersion = quote.CancellationPolicyVersion, CollateralPolicyVersion = quote.CollateralPolicyVersion,
            PromotionId = quote.PromotionId, PromotionVersion = quote.PromotionVersion, PromotionCode = quote.PromotionCode,
            FundingSource = fundingSource, CollateralType = collateralType, CollateralAcknowledged = true,
            VehicleSnapshotJson = JsonSerializer.Serialize(new { vehicle.VehicleId, vehicle.VehicleIdentityId,
                vehicle.Brand, vehicle.Model, vehicle.LicensePlate, vehicle.VehicleType, vehicle.ProvinceCode, vehicle.DistrictName },
                new JsonSerializerOptions(JsonSerializerDefaults.Web)),
            PickupAddressSnapshot = vehicle.PickupAddress,
            BookingStatus = BookingStatus.Pending, StateVersion = 1, TransitionSource = TransitionSource.Renter,
            CreatedAt = now, ResponseDeadlineAt = BookingRules.ResponseDeadline(now, start)
        };
    }

    public static BookingStatusHistory InitialHistory(RentalBooking booking, DateTimeOffset recordedAt)
    {
        if (booking.BookingStatus != BookingStatus.Pending || booking.StateVersion != 1)
            throw new InvalidOperationException("Only a new pending booking can have initial history.");
        return new BookingStatusHistory { Id = Guid.NewGuid(), BookingId = booking.Id,
            NewStatus = BookingStatus.Pending, TransitionSource = TransitionSource.Renter,
            ActorId = booking.RenterId, ReasonCode = "BOOKING_SUBMITTED", EffectiveAt = booking.CreatedAt,
            RecordedAt = recordedAt.ToUniversalTime(), StateVersion = 1 };
    }
}
