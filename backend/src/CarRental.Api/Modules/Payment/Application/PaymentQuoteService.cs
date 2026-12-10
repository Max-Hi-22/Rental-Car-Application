using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentQuoteService(
    AppDbContext db,
    IClock clock,
    IVehicleBookingReader vehicles,
    IPromotionValidationService promotions,
    IBookingPaymentReader bookings) : IPaymentQuoteService
{
    public static readonly TimeSpan QuoteTtl = TimeSpan.FromMinutes(10);

    private sealed record Computation(
        VehicleBookingInfoDto Vehicle,
        PricingResult Pricing,
        PromotionBenefitDto? Benefit,
        QuoteMoneyResult Money,
        FundingSource Funding);

    public async Task<RentalQuoteDto> CreateQuoteAsync(QuoteInputDto input, CancellationToken cancellationToken)
    {
        if (input.AccountId == Guid.Empty || input.VehicleId == Guid.Empty)
            throw new PaymentException("VALIDATION_ERROR", 400);

        var start = input.ScheduledStartAt.ToUniversalTime();
        var end = input.ScheduledEndAt.ToUniversalTime();
        var c = await ComputeAsync(input.AccountId, input.VehicleId, start, end, input.PromotionCode, cancellationToken);
        var now = clock.UtcNow;

        var quote = new RentalQuote
        {
            Id = Guid.NewGuid(),
            RenterId = input.AccountId,
            OwnerId = c.Vehicle.OwnerId,
            VehicleId = c.Vehicle.VehicleId,
            ScheduledStartAt = start,
            ScheduledEndAt = end,
            PricingMode = c.Pricing.Mode!.Value,
            DurationMinutes = c.Pricing.DurationMinutes,
            BillableUnits = c.Pricing.BillableUnits,
            UnitRate = c.Pricing.UnitRate,
            PriceVersion = c.Vehicle.PriceVersion,
            BaseRentalFee = c.Money.BaseRentalFee,
            DiscountAmount = c.Money.DiscountAmount,
            TotalRentalFee = c.Money.TotalRentalFee,
            AdvancePaymentAmount = c.Money.AdvancePaymentAmount,
            RemainingRentalFee = c.Money.RemainingRentalFee,
            AdminSubsidyAmount = c.Money.AdminSubsidyAmount,
            OwnerDiscountAmount = c.Money.OwnerDiscountAmount,
            OwnerRentalEntitlement = c.Money.OwnerRentalEntitlement,
            Currency = "VND",
            PromotionId = c.Benefit?.PromotionId,
            PromotionVersion = c.Benefit?.PromotionVersion,
            PromotionCode = c.Benefit?.Code,
            FundingSource = c.Funding,
            BillingPolicyVersion = RentalPricingPolicy.BillingPolicyVersion,
            CancellationPolicyVersion = CancellationPolicy.PolicyVersion,
            CollateralPolicyVersion = CollateralPolicy.PolicyVersion,
            ExpiresAt = now.Add(QuoteTtl),
            CreatedAt = now
        };

        db.Set<RentalQuote>().Add(quote);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(quote);
    }

    public async Task<RentalQuoteDto> GetQuoteAsync(Guid quoteId, CancellationToken cancellationToken)
    {
        var quote = await db.Set<RentalQuote>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == quoteId, cancellationToken)
            ?? throw new PaymentException("RESOURCE_NOT_FOUND", 404);
        return ToDto(quote);
    }

    public async Task<QuoteValidationResultDto> ValidateQuoteAsync(
        Guid quoteId, QuoteInputDto input, CancellationToken cancellationToken)
    {
        var quote = await db.Set<RentalQuote>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == quoteId, cancellationToken);
        if (quote is null) return Invalid("RESOURCE_NOT_FOUND");

        var start = input.ScheduledStartAt.ToUniversalTime();
        var end = input.ScheduledEndAt.ToUniversalTime();
        var requestedCode = input.PromotionCode?.Trim();
        var sameCode = string.Equals(
            string.IsNullOrEmpty(requestedCode) ? null : requestedCode,
            quote.PromotionCode,
            StringComparison.OrdinalIgnoreCase);

        // The quote must belong to this renter and describe exactly the requested terms
        if (quote.RenterId != input.AccountId || quote.VehicleId != input.VehicleId
            || quote.ScheduledStartAt != start || quote.ScheduledEndAt != end || !sameCode)
            return Invalid("QUOTE_CHANGED");

        if (clock.UtcNow >= quote.ExpiresAt) return Invalid("QUOTE_EXPIRED");

        Computation fresh;
        try
        {
            fresh = await ComputeAsync(quote.RenterId, quote.VehicleId, start, end, quote.PromotionCode, cancellationToken);
        }
        catch (BusinessException ex) when (ex.Status is >= 400 and < 500)
        {
            return Invalid(ex.Code);
        }

        if (fresh.Benefit is not null && fresh.Benefit.PromotionVersion != quote.PromotionVersion)
            return Invalid("PROMOTION_CHANGED");
        if (!MatchesStored(quote, fresh)) return Invalid("QUOTE_CHANGED");

        return new QuoteValidationResultDto(true, null, ToDto(quote));
    }

    public async Task<CancellationEstimateDto> GetCancellationEstimateAsync(
        Guid bookingId, CancellationReasonCode reasonCode, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var snapshot = await bookings.GetBookingFinancialSnapshotAsync(bookingId, cancellationToken);
        var rateBps = CancellationPolicy.GetFeeRateBps(reasonCode, snapshot.ScheduledStartAt, now);

        var advance = await db.Set<PaymentRecord>().AsNoTracking()
            .SingleOrDefaultAsync(p => p.BookingId == bookingId && p.PaymentKind == PaymentKind.Advance, cancellationToken);

        var eligible = advance?.AppliedAmount ?? 0;
        var provisional = false;

        if (advance is not null && eligible == 0)
        {
            // A verified charge that is not applied yet still counts for the cancellation estimate
            eligible = await db.Set<PaymentTransaction>().AsNoTracking()
                .Where(t => t.PaymentId == advance.Id
                    && t.TransactionStatus == PaymentTransactionStatus.VerifiedSuccess
                    && (t.ApplicationStatus == PaymentApplicationStatus.PendingApplication
                        || t.ApplicationStatus == PaymentApplicationStatus.CancellationOnly))
                .OrderBy(t => t.GatewayPaidAt)
                .Select(t => t.Amount)
                .FirstOrDefaultAsync(cancellationToken);
            provisional = eligible > 0;
        }

        if (!provisional)
        {
            provisional =
                await db.Set<PaymentTransaction>().AsNoTracking().AnyAsync(
                    t => t.BookingId == bookingId && t.TransactionStatus == PaymentTransactionStatus.Unknown,
                    cancellationToken)
                || await db.Set<PaymentSession>().AsNoTracking().AnyAsync(
                    s => s.BookingId == bookingId && s.SessionStatus == PaymentSessionStatus.Unknown,
                    cancellationToken);
        }

        var fee = RentalPricingPolicy.CalculateCancellationFee(eligible, rateBps);
        var refund = eligible - fee;
        if (snapshot.TripFlowVersion >= 2)
            refund = checked(refund + await db.Set<PaymentRecord>().AsNoTracking()
                .Where(p => p.BookingId == bookingId && p.PaymentKind == PaymentKind.Remaining)
                .SumAsync(p => p.AppliedAmount, cancellationToken));

        return new CancellationEstimateDto(
            bookingId, true, null, CancellationPolicy.PolicyVersion, rateBps,
            eligible, fee, refund, provisional, now);
    }

    private async Task<Computation> ComputeAsync(
        Guid accountId, Guid vehicleId, DateTimeOffset start, DateTimeOffset end,
        string? promotionCode, CancellationToken cancellationToken)
    {
        var vehicle = await vehicles.GetVehicleBookingInfoAsync(vehicleId, cancellationToken);
        if (vehicle.VehicleId != vehicleId)
            throw new PaymentException("VEHICLE_UNAVAILABLE", 409);

        var pricing = RentalPricingPolicy.Calculate(start, end, vehicle.HourlyRate, vehicle.DailyRate);
        if (!pricing.IsValid || pricing.Mode is not { } mode)
            throw new PaymentException(pricing.ReasonCode ?? "INVALID_RENTAL_PERIOD", 400);

        PromotionBenefitDto? benefit = null;
        var discount = 0L;
        var funding = FundingSource.None;
        var code = promotionCode?.Trim();

        if (!string.IsNullOrEmpty(code))
        {
            benefit = await promotions.ValidateAsync(new PromotionValidationInputDto(
                accountId, vehicle.VehicleId, vehicle.OwnerId, start, end,
                mode, pricing.BillableUnits, pricing.BaseRentalFee, code), cancellationToken);

            if (!benefit.IsEligible)
                throw new PaymentException(benefit.ReasonCode ?? "PROMOTION_NOT_ELIGIBLE", 409);
            if (benefit.PromotionId is null || benefit.PromotionVersion is null || benefit.FundingSource is null)
                throw new PaymentException("PROMOTION_INVALID_DISCOUNT", 409);

            discount = benefit.DiscountAmount;
            funding = benefit.FundingSource.Value;
        }

        var money = RentalPricingPolicy.CalculateQuoteMoney(pricing.BaseRentalFee, discount, funding);
        if (!money.IsValid)
        {
            var reason = money.ReasonCode ?? "INVALID_AMOUNT";
            throw new PaymentException(reason, reason == "INVALID_AMOUNT" ? 400 : 409);
        }

        return new Computation(vehicle, pricing, benefit, money, funding);
    }

    private static bool MatchesStored(RentalQuote q, Computation c) =>
        q.OwnerId == c.Vehicle.OwnerId
        && q.PricingMode == c.Pricing.Mode
        && q.BillableUnits == c.Pricing.BillableUnits
        && q.UnitRate == c.Pricing.UnitRate
        && q.PriceVersion == c.Vehicle.PriceVersion
        && q.PromotionId == c.Benefit?.PromotionId
        && q.FundingSource == c.Funding
        && q.BaseRentalFee == c.Money.BaseRentalFee
        && q.DiscountAmount == c.Money.DiscountAmount
        && q.TotalRentalFee == c.Money.TotalRentalFee
        && q.AdvancePaymentAmount == c.Money.AdvancePaymentAmount
        && q.RemainingRentalFee == c.Money.RemainingRentalFee
        && q.AdminSubsidyAmount == c.Money.AdminSubsidyAmount
        && q.OwnerDiscountAmount == c.Money.OwnerDiscountAmount
        && q.OwnerRentalEntitlement == c.Money.OwnerRentalEntitlement;

    private static QuoteValidationResultDto Invalid(string reasonCode) => new(false, reasonCode, null);

    private static RentalQuoteDto ToDto(RentalQuote q) => new(
        q.Id, q.VehicleId, q.ScheduledStartAt, q.ScheduledEndAt, q.PricingMode,
        q.DurationMinutes, q.BillableUnits, q.UnitRate,
        q.BaseRentalFee, q.DiscountAmount, q.TotalRentalFee,
        q.AdvancePaymentAmount, q.RemainingRentalFee,
        q.AdminSubsidyAmount, q.OwnerDiscountAmount, q.OwnerRentalEntitlement,
        q.Currency, q.PromotionCode, q.PromotionId, q.PromotionVersion, q.FundingSource,
        q.ExpiresAt, q.BillingPolicyVersion, q.CancellationPolicyVersion, q.CollateralPolicyVersion,
        CollateralPolicy.RequiredAmount, Enum.GetValues<CollateralType>());
}