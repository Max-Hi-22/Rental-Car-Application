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

public static class RentalPricingPolicy
{
    public const int MinDurationMinutes = 120;
    public const int MaxDurationMinutes = 43_200;   // 30 ngày (PROPOSED)
    public const int HourlyMaxMinutes = 480;        // <= 8h tính giờ

    public static PricingResult Calculate(
        DateTimeOffset scheduledStartAt, DateTimeOffset scheduledEndAt,
        long hourlyRate, long dailyRate)
    {
        // §9.2: giây/mili-giây phải bằng 0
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

    // 40% làm tròn half-up, số nguyên (§10.2)
    public static long CalculateAdvance(long totalRentalFee)
        => checked(totalRentalFee * 40 + 50) / 100;

    // fee = roundHalfUp(eligibleAdvance * rateBps / 10000) (§10.4)
    public static long CalculateCancellationFee(long eligibleAdvance, int feeRateBps)
        => checked(eligibleAdvance * feeRateBps + 5_000) / 10_000;

    private static bool HasSubMinute(DateTimeOffset t)
        => t.Second != 0 || t.Millisecond != 0 || t.Ticks % TimeSpan.TicksPerMillisecond != 0;

    private static PricingResult Invalid(string code)
        => new(false, code, null, 0, 0, 0, 0);
}