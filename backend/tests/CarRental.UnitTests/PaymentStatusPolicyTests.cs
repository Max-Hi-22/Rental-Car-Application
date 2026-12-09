using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

public class PaymentStatusPolicyTests
{
    private static PaymentStatusInput Active(BookingStatus s, long adv, long rem)
        => new(s, 1_000_000, adv, rem, null);

    private static PaymentStatusInput Cancelled(CancellationFacts f, long appliedAdvance = 600_000)
        => new(BookingStatus.Cancelled, 1_500_000, appliedAdvance, 0, f);

    [Fact]
    public void Derive_WhenNothingPaid_ReturnsUnpaid()
        => Assert.Equal(OverallPaymentStatus.Unpaid, PaymentStatusPolicy.Derive(Active(BookingStatus.Pending, 0, 0)));

    [Fact]
    public void Derive_WhenAdvanceApplied_ReturnsAdvancePaid()
        => Assert.Equal(OverallPaymentStatus.AdvancePaid, PaymentStatusPolicy.Derive(Active(BookingStatus.Confirmed, 400_000, 0)));

    [Fact]
    public void Derive_WhenAdvanceAndRemainingApplied_ReturnsFullyPaid()
        => Assert.Equal(OverallPaymentStatus.FullyPaid, PaymentStatusPolicy.Derive(Active(BookingStatus.Completed, 400_000, 600_000)));

    [Fact]
    public void Derive_WhenExpired_ReturnsUnpaid()
        => Assert.Equal(OverallPaymentStatus.Unpaid, PaymentStatusPolicy.Derive(Active(BookingStatus.Expired, 0, 0)));

    [Fact]
    public void Derive_WhenCancelledFreeAndRefunded_ReturnsRefunded()
        => Assert.Equal(OverallPaymentStatus.Refunded,
            PaymentStatusPolicy.Derive(Cancelled(new CancellationFacts(600_000, 0, 600_000, 600_000, false, false))));

    [Fact]
    public void Derive_WhenCancelledWithFeeAndRefunded_ReturnsPartiallyRefunded()
        => Assert.Equal(OverallPaymentStatus.PartiallyRefunded,
            PaymentStatusPolicy.Derive(Cancelled(new CancellationFacts(600_000, 300_000, 300_000, 300_000, false, false))));

    [Fact]
    public void Derive_WhenCancelledNoShowFullFee_ReturnsCancellationSettled()
        => Assert.Equal(OverallPaymentStatus.CancellationSettled,
            PaymentStatusPolicy.Derive(Cancelled(new CancellationFacts(600_000, 600_000, 0, 0, false, false))));

    [Fact]
    public void Derive_WhenRefundNotYetSucceeded_ReturnsRefundPending()
        => Assert.Equal(OverallPaymentStatus.RefundPending,
            PaymentStatusPolicy.Derive(Cancelled(new CancellationFacts(600_000, 0, 600_000, 0, false, true))));

    [Fact]
    public void Derive_WhenReconciliationPending_ReturnsRefundPending()
        => Assert.Equal(OverallPaymentStatus.RefundPending,
            PaymentStatusPolicy.Derive(Cancelled(new CancellationFacts(0, 0, 0, 0, true, false), 0)));

    [Fact]
    public void Derive_WhenCancelledWithoutSettlementButAdvancePaid_ReturnsRefundPending()
        => Assert.Equal(OverallPaymentStatus.RefundPending,
            PaymentStatusPolicy.Derive(new PaymentStatusInput(BookingStatus.Cancelled, 1_000_000, 400_000, 0, null)));

    [Theory]
    [InlineData(BookingStatus.Cancelled, 0)]
    [InlineData(BookingStatus.Rejected, 0)]
    [InlineData(BookingStatus.Expired, 0)]
    [InlineData(BookingStatus.Confirmed, 600_000)]
    public void Outstanding_WhenStatusVaries_ReturnsExpected(BookingStatus status, long expected)
        => Assert.Equal(expected, PaymentStatusPolicy.Outstanding(status, 1_000_000, 400_000, 0));

    [Fact]
    public void Payable_WhenAcceptedAndNothingApplied_ReturnsAdvance()
        => Assert.Equal(400_000, PaymentStatusPolicy.Payable(BookingStatus.Accepted, false, 400_000, 0, 600_000, 0));

    [Fact]
    public void Payable_WhenCompletedWithBlockingException_ReturnsZero()
        => Assert.Equal(0, PaymentStatusPolicy.Payable(BookingStatus.Completed, true, 400_000, 400_000, 600_000, 0));

    [Fact]
    public void Payable_WhenCompletedAndRemainingUnpaid_ReturnsRemaining()
        => Assert.Equal(600_000, PaymentStatusPolicy.Payable(BookingStatus.Completed, false, 400_000, 400_000, 600_000, 0));

    [Fact]
    public void Payable_WhenConfirmed_ReturnsZero()
        => Assert.Equal(0, PaymentStatusPolicy.Payable(BookingStatus.Confirmed, false, 400_000, 400_000, 600_000, 0));
}