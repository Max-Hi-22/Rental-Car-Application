using Xunit;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;

public class RentalPricingPolicyTests
{
    private static readonly DateTimeOffset Start =
        new(2026, 12, 15, 1, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(119, false, 0, 0)]
    [InlineData(120, true, 2, 200_000)]
    [InlineData(121, true, 3, 300_000)]
    [InlineData(480, true, 8, 800_000)]
    [InlineData(481, true, 1, 800_000)]    // 8h01 -> DAILY 1 day
    [InlineData(1440, true, 1, 800_000)]
    [InlineData(1441, true, 2, 1_600_000)] // 24h01 -> 2 days
    public void Calculate_WhenDurationVaries_ReturnsExpected(
        int minutes, bool valid, int units, long baseFee)
    {
        var r = RentalPricingPolicy.Calculate(
            Start, Start.AddMinutes(minutes), 100_000, 800_000);

        Assert.Equal(valid, r.IsValid);
        if (valid) { Assert.Equal(units, r.BillableUnits); Assert.Equal(baseFee, r.BaseRentalFee); }
    }

    [Fact]
    public void CalculateAdvance_WhenTotalIs1400001_Returns560000()
    {
        Assert.Equal(560_000, RentalPricingPolicy.CalculateAdvance(1_400_001));
        Assert.Equal(840_001, 1_400_001 - RentalPricingPolicy.CalculateAdvance(1_400_001));
    }

    [Theory]
    [InlineData(600_000, 5000, 300_000)]
    [InlineData(600_000, 10000, 600_000)]
    [InlineData(600_000, 0, 0)]
    public void CalculateCancellationFee_WhenRateGiven_ReturnsExpected(
        long advance, int bps, long fee)
        => Assert.Equal(fee, RentalPricingPolicy.CalculateCancellationFee(advance, bps));
    [Fact]
    public void CalculateQuoteMoney_WhenOwnerFunded_ReturnsExpected()
    {
        var r = RentalPricingPolicy.CalculateQuoteMoney(2_000_000, 500_000, FundingSource.Owner);

        Assert.True(r.IsValid);
        Assert.Equal(1_500_000, r.TotalRentalFee);
        Assert.Equal(600_000, r.AdvancePaymentAmount);
        Assert.Equal(900_000, r.RemainingRentalFee);
        Assert.Equal(0, r.AdminSubsidyAmount);
        Assert.Equal(500_000, r.OwnerDiscountAmount);
        Assert.Equal(1_500_000, r.OwnerRentalEntitlement);
    }

    [Fact]
    public void CalculateQuoteMoney_WhenAdminFunded_EntitlementIncludesSubsidy()
    {
        var r = RentalPricingPolicy.CalculateQuoteMoney(2_000_000, 500_000, FundingSource.Admin);

        Assert.True(r.IsValid);
        Assert.Equal(1_500_000, r.TotalRentalFee);
        Assert.Equal(500_000, r.AdminSubsidyAmount);
        Assert.Equal(0, r.OwnerDiscountAmount);
        Assert.Equal(2_000_000, r.OwnerRentalEntitlement);
    }

    [Fact]
    public void CalculateQuoteMoney_WhenNoPromotion_AdvancePlusRemainingEqualsTotal()
    {
        var r = RentalPricingPolicy.CalculateQuoteMoney(1_400_001, 0, FundingSource.None);

        Assert.True(r.IsValid);
        Assert.Equal(560_000, r.AdvancePaymentAmount);
        Assert.Equal(840_001, r.RemainingRentalFee);
        Assert.Equal(r.TotalRentalFee, r.AdvancePaymentAmount + r.RemainingRentalFee);
    }

    [Theory]
    [InlineData(2_000_000, 2_000_000, FundingSource.Owner, "PROMOTION_INVALID_DISCOUNT")] // total is zero
    [InlineData(2_000_000, 2_500_000, FundingSource.Admin, "PROMOTION_INVALID_DISCOUNT")] // total is negative
    [InlineData(2_000_000, 500_000, FundingSource.None, "PROMOTION_INVALID_DISCOUNT")]    // discount without a funding source
    [InlineData(1, 0, FundingSource.None, "INVALID_AMOUNT")]                              // advance would be zero
    [InlineData(1_000_000_001, 0, FundingSource.None, "INVALID_AMOUNT")]                  // above 1 billion
    public void CalculateQuoteMoney_WhenInputInvalid_ReturnsReasonCode(
        long baseFee, long discount, FundingSource funding, string reason)
    {
        var r = RentalPricingPolicy.CalculateQuoteMoney(baseFee, discount, funding);

        Assert.False(r.IsValid);
        Assert.Equal(reason, r.ReasonCode);
    }
}