using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

public class CancellationPolicyTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 15, 1, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(25, 0)]
    [InlineData(24, 0)]
    [InlineData(23, 5000)]
    public void GetFeeRateBps_WhenRenterRequests_FollowsTwentyFourHourWindow(int hoursBefore, int expected)
        => Assert.Equal(expected,
            CancellationPolicy.GetFeeRateBps(CancellationReasonCode.RenterRequest, Start, Start.AddHours(-hoursBefore)));

    [Fact]
    public void GetFeeRateBps_WhenRenterNoShow_ReturnsFullFee()
        => Assert.Equal(10_000,
            CancellationPolicy.GetFeeRateBps(CancellationReasonCode.RenterNoShow, Start, Start.AddHours(1)));

    [Theory]
    [InlineData(CancellationReasonCode.CollateralUnavailable)]
    [InlineData(CancellationReasonCode.OwnerRequest)]
    [InlineData(CancellationReasonCode.NoFault)]
    public void GetFeeRateBps_WhenLegacyOrFaultFreeReason_ReturnsNoFee(CancellationReasonCode reason)
        => Assert.Equal(0, CancellationPolicy.GetFeeRateBps(reason, Start, Start.AddHours(-1)));
}