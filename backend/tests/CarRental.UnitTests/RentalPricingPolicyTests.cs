using Xunit;
using CarRental.Api.Modules.Payment.Domain;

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
}