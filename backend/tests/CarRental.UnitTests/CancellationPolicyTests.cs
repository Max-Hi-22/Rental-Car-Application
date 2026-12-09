using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

public class CancellationPolicyTests
{
    private static readonly DateTimeOffset Start =
        new(2026, 12, 20, 2, 0, 0, TimeSpan.Zero);

    [Fact]
    public void GetFeeRateBps_WhenRenterCancelsExactly24HoursBefore_ReturnsNoFee()
        => Assert.Equal(0, CancellationPolicy.GetFeeRateBps(
            CancellationReasonCode.RenterRequest, Start, Start.AddHours(-24)));

    [Fact]
    public void GetFeeRateBps_WhenRenterCancels23Hours59Before_ReturnsHalfFee()
        => Assert.Equal(5_000, CancellationPolicy.GetFeeRateBps(
            CancellationReasonCode.RenterRequest, Start, Start.AddHours(-24).AddMinutes(1)));

    [Fact]
    public void GetFeeRateBps_WhenRenterCancelsAfterStart_ReturnsHalfFee()
        => Assert.Equal(5_000, CancellationPolicy.GetFeeRateBps(
            CancellationReasonCode.RenterRequest, Start, Start.AddMinutes(10)));

    [Fact]
    public void GetFeeRateBps_WhenRenterNoShow_ReturnsFullFee()
        => Assert.Equal(10_000, CancellationPolicy.GetFeeRateBps(
            CancellationReasonCode.RenterNoShow, Start, Start.AddHours(3)));

    [Theory]
    [InlineData(CancellationReasonCode.OwnerRequest)]
    [InlineData(CancellationReasonCode.OwnerNoShow)]
    [InlineData(CancellationReasonCode.VehicleUnavailable)]
    [InlineData(CancellationReasonCode.VehicleMismatch)]
    [InlineData(CancellationReasonCode.EligibilityFailed)]
    [InlineData(CancellationReasonCode.NoFault)]
    [InlineData(CancellationReasonCode.AdminCorrection)]
    [InlineData(CancellationReasonCode.CollateralUnavailable)]
    public void GetFeeRateBps_WhenNotRenterFault_ReturnsNoFee(CancellationReasonCode reason)
        => Assert.Equal(0, CancellationPolicy.GetFeeRateBps(reason, Start, Start.AddHours(-1)));

    [Fact]
    public void FeeAndRefund_WhenHalfFeeOnAdvance600000_Splits300000Each()
    {
        var rate = CancellationPolicy.GetFeeRateBps(
            CancellationReasonCode.RenterRequest, Start, Start.AddHours(-10));
        var fee = RentalPricingPolicy.CalculateCancellationFee(600_000, rate);

        Assert.Equal(300_000, fee);
        Assert.Equal(300_000, 600_000 - fee);
    }
}