using System.Security.Cryptography;
using System.Text.Json;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Modules.Booking.Domain;

namespace CarRental.Api.Modules.Booking.Application;

public sealed class BookingRequestException(string code, int status) : Exception(code)
{
    public string Code { get; } = code;
    public int Status { get; } = status;
}

public static class BookingRequestPolicy
{
    public static string NormalizeKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 128 || key.Any(c => c < 33 || c > 126))
            throw new BookingRequestException("INVALID_IDEMPOTENCY_KEY", 400);
        return key;
    }

    public static byte[] Fingerprint(CreateBookingRequest request) => SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new { request.QuoteId,
            collateralType = WireEnum<CollateralType>.Format(request.CollateralType), request.CollateralAcknowledged }));

    public static void ValidatePeriod(Guid vehicleId, DateTimeOffset start, DateTimeOffset end, DateTimeOffset now)
    {
        if (vehicleId == Guid.Empty) throw new BookingRequestException("INVALID_VEHICLE_ID", 400);
        if (BookingRules.ValidateRentalPeriod(start, end, now) is { } error)
            throw new BookingRequestException(error, 400);
    }

    public static RentalQuoteDto CustomerQuote(RentalQuoteDto quote) => quote with
    {
        AdminSubsidyAmount = null, OwnerDiscountAmount = null, OwnerRentalEntitlement = null
    };

    // Compare authoritative quotes, not recomputed amounts. A change requires explicit re-acceptance.
    public static bool SameTerms(RentalQuoteDto a, RentalQuoteDto b) =>
        a.QuoteId == b.QuoteId && a.VehicleId == b.VehicleId &&
        a.ScheduledStartAt == b.ScheduledStartAt && a.ScheduledEndAt == b.ScheduledEndAt &&
        a.PricingMode == b.PricingMode && a.DurationMinutes == b.DurationMinutes &&
        a.BillableUnits == b.BillableUnits && a.UnitRate == b.UnitRate &&
        a.BaseRentalFee == b.BaseRentalFee && a.DiscountAmount == b.DiscountAmount &&
        a.TotalRentalFee == b.TotalRentalFee && a.AdvancePaymentAmount == b.AdvancePaymentAmount &&
        a.RemainingRentalFee == b.RemainingRentalFee && a.AdminSubsidyAmount == b.AdminSubsidyAmount &&
        a.OwnerDiscountAmount == b.OwnerDiscountAmount && a.OwnerRentalEntitlement == b.OwnerRentalEntitlement &&
        a.Currency == b.Currency && a.PromotionCode == b.PromotionCode && a.PromotionId == b.PromotionId &&
        a.PromotionVersion == b.PromotionVersion && a.FundingSource == b.FundingSource &&
        a.ExpiresAt == b.ExpiresAt && a.BillingPolicyVersion == b.BillingPolicyVersion &&
        a.CancellationPolicyVersion == b.CancellationPolicyVersion && a.CollateralPolicyVersion == b.CollateralPolicyVersion &&
        a.CollateralRequiredAmount == b.CollateralRequiredAmount &&
        a.AllowedCollateralTypes.ToHashSet().SetEquals(b.AllowedCollateralTypes);
}
