using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

public class SettlementPolicyTests
{
    [Theory]
    [InlineData(600_000, 5_000, 600_000, 300_000, 300_000)]
    [InlineData(600_000, 0, 600_000, 0, 600_000)]
    [InlineData(600_000, 10_000, 600_000, 600_000, 0)]
    [InlineData(0, 5_000, 0, 0, 0)]
    [InlineData(1, 5_000, 1, 1, 0)]
    public void Calculate_WhenRateGiven_SplitsFeeAndRefund(
        long eligible, int bps, long expectedEligible, long expectedFee, long expectedRefund)
    {
        var r = CancellationSettlementCalculator.Calculate(eligible, bps);

        Assert.Equal(expectedEligible, r.EligibleAdvanceAmount);
        Assert.Equal(expectedFee, r.CancellationFeeAmount);
        Assert.Equal(expectedRefund, r.OrdinaryRefundAmount);
        Assert.Equal(r.EligibleAdvanceAmount, r.CancellationFeeAmount + r.OrdinaryRefundAmount);
    }

    [Fact]
    public void CanSettleRental_WhenCompletedFullyPaidAndNotBlocked_ReturnsTrue()
        => Assert.True(OwnerSettlementPolicy.CanSettleRental(
            BookingStatus.Completed, 1_500_000, 600_000, 900_000, false));

    [Fact]
    public void CanSettleRental_WhenBlockingExceptionOpen_ReturnsFalse()
        => Assert.False(OwnerSettlementPolicy.CanSettleRental(
            BookingStatus.Completed, 1_500_000, 600_000, 900_000, true));

    [Fact]
    public void CanSettleRental_WhenRemainingUnpaid_ReturnsFalse()
        => Assert.False(OwnerSettlementPolicy.CanSettleRental(
            BookingStatus.Completed, 1_500_000, 600_000, 0, false));

    [Fact]
    public void CanSettleRental_WhenAdvanceMissingOrNotCompleted_ReturnsFalse()
    {
        Assert.False(OwnerSettlementPolicy.CanSettleRental(
            BookingStatus.Completed, 1_500_000, 0, 1_500_000, false));
        Assert.False(OwnerSettlementPolicy.CanSettleRental(
            BookingStatus.Confirmed, 1_500_000, 600_000, 900_000, false));
    }

    [Fact]
    public void RentalLines_WhenAdminFunded_ReturnsCustomerAndSubsidyLines()
    {
        var lines = OwnerSettlementPolicy.RentalLines(1_500_000, 500_000);

        Assert.Equal(2, lines.Count);
        Assert.Contains(lines, l => l.EntryKind == OwnerSettlementEntryKinds.CustomerRental && l.Amount == 1_500_000);
        Assert.Contains(lines, l => l.EntryKind == OwnerSettlementEntryKinds.AdminSubsidy && l.Amount == 500_000);
    }

    [Fact]
    public void RentalLines_WhenNoSubsidy_ReturnsOnlyCustomerLine()
    {
        var lines = OwnerSettlementPolicy.RentalLines(1_400_000, 0);

        var line = Assert.Single(lines);
        Assert.Equal(OwnerSettlementEntryKinds.CustomerRental, line.EntryKind);
    }
}