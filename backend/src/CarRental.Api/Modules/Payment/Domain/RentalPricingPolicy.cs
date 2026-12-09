using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed record PricingResult(
    bool IsValid,
    string? ReasonCode,
    PricingMode? Mode,
    int DurationMinutes,
    int BillableUnits,
    long UnitRate,
    long BaseRentalFee);

public sealed record QuoteMoneyResult(
    bool IsValid,
    string? ReasonCode,
    long BaseRentalFee,
    long DiscountAmount,
    long TotalRentalFee,
    long AdvancePaymentAmount,
    long RemainingRentalFee,
    long AdminSubsidyAmount,
    long OwnerDiscountAmount,
    long OwnerRentalEntitlement);

public static class RentalPricingPolicy
{
    public const int MinDurationMinutes = 120;
    public const int MaxDurationMinutes = 43_200;   // 30 days
    public const int HourlyMaxMinutes = 480;        // Up to 8 hours is billed hourly
    public const long MaxTotalRentalFee = 1_000_000_000;
    public const string BillingPolicyVersion = "BILLING_V1";

    public static PricingResult Calculate(
        DateTimeOffset scheduledStartAt, DateTimeOffset scheduledEndAt,
        long hourlyRate, long dailyRate)
    {
        // Seconds and milliseconds must be zero
        if (HasSubMinute(scheduledStartAt) || HasSubMinute(scheduledEndAt))
            return Invalid("INVALID_RENTAL_PERIOD");

        var totalMinutes = (scheduledEndAt - scheduledStartAt).TotalMinutes;
        if (totalMinutes < MinDurationMinutes || totalMinutes > MaxDurationMinutes)
            return Invalid("INVALID_RENTAL_PERIOD");

        var duration = (int)totalMinutes;

        if (duration <= HourlyMaxMinutes)
        {
            var units = (duration + 59) / 60;           // ceil(minutes/60)
            return new PricingResult(true, null, PricingMode.Hourly, duration,
                units, hourlyRate, checked(units * hourlyRate));
        }

        var days = (duration + 1439) / 1440;            // ceil(minutes/1440)
        return new PricingResult(true, null, PricingMode.Daily, duration,
            days, dailyRate, checked(days * dailyRate));
    }

    // total = base - discount; advance = 40% of total rounded half up; remaining = total - advance
    public static QuoteMoneyResult CalculateQuoteMoney(
        long baseRentalFee, long discountAmount, FundingSource fundingSource)
    {
        if (baseRentalFee <= 0 || discountAmount < 0)
            return InvalidMoney("INVALID_AMOUNT");

        // A discount requires a funding source
        if (fundingSource == FundingSource.None && discountAmount != 0)
            return InvalidMoney("PROMOTION_INVALID_DISCOUNT");

        var total = checked(baseRentalFee - discountAmount);
        if (total <= 0)
            return InvalidMoney("PROMOTION_INVALID_DISCOUNT"); // Never silently clip the discount

        if (total > MaxTotalRentalFee)
            return InvalidMoney("INVALID_AMOUNT");

        var advance = CalculateAdvance(total);
        var remaining = checked(total - advance);
        if (advance < 1 || remaining < 1)                      // Each part must be at least 1 VND
            return InvalidMoney("INVALID_AMOUNT");

        var adminSubsidy = fundingSource == FundingSource.Admin ? discountAmount : 0;
        var ownerDiscount = fundingSource == FundingSource.Owner ? discountAmount : 0;

        return new QuoteMoneyResult(true, null, baseRentalFee, discountAmount, total,
            advance, remaining, adminSubsidy, ownerDiscount, checked(total + adminSubsidy));
    }

    // 40% rounded half up, integer VND
    public static long CalculateAdvance(long totalRentalFee)
        => checked(totalRentalFee * 40 + 50) / 100;

    // fee = roundHalfUp(eligibleAdvance * rateBps / 10000)
    public static long CalculateCancellationFee(long eligibleAdvance, int feeRateBps)
        => checked(eligibleAdvance * feeRateBps + 5_000) / 10_000;

    private static bool HasSubMinute(DateTimeOffset t)
        => t.Second != 0 || t.Millisecond != 0 || t.Ticks % TimeSpan.TicksPerMillisecond != 0;

    private static PricingResult Invalid(string code)
        => new(false, code, null, 0, 0, 0, 0);

    private static QuoteMoneyResult InvalidMoney(string code)
        => new(false, code, 0, 0, 0, 0, 0, 0, 0, 0);
}