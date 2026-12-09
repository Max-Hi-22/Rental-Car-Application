namespace CarRental.Api.Modules.Payment.Domain;

public sealed record CancellationAmounts(
    long EligibleAdvanceAmount,
    long CancellationFeeAmount,
    long OrdinaryRefundAmount);

public static class CancellationSettlementCalculator
{
    // The fee never exceeds the eligible advance, and the refund is whatever remains.
    public static CancellationAmounts Calculate(long eligibleAdvance, int feeRateBps)
    {
        if (eligibleAdvance <= 0) return new CancellationAmounts(0, 0, 0);

        var fee = Math.Min(RentalPricingPolicy.CalculateCancellationFee(eligibleAdvance, feeRateBps), eligibleAdvance);
        return new CancellationAmounts(eligibleAdvance, fee, eligibleAdvance - fee);
    }
}