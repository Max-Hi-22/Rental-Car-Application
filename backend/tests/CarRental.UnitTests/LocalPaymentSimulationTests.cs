using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

public class LocalPaymentSimulationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 1, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Reference_IsSeparateFromVnpayAndSeedFixtures()
    {
        var id = Guid.NewGuid();
        Assert.True(LocalPaymentSimulation.IsReference(LocalPaymentSimulation.Reference(id)));
        Assert.False(LocalPaymentSimulation.IsReference(id.ToString("N")));
        Assert.False(LocalPaymentSimulation.IsReference("DEMO-" + id.ToString("N")));
        Assert.Equal($"/payment/simulate?sessionId={id:D}", LocalPaymentSimulation.CheckoutUrl(id));
    }

    [Theory]
    [InlineData("valid", true)]
    [InlineData("expired", false)]
    [InlineData("cancelled", false)]
    [InlineData("blocking", false)]
    [InlineData("paid", false)]
    [InlineData("amount", false)]
    [InlineData("real", false)]
    [InlineData("closed", false)]
    [InlineData("holdExpired", false)]
    public void AdvanceConfirmation_ValidatesCurrentState(string scenario, bool expected)
    {
        var id = Guid.NewGuid();
        var session = new PaymentSession { Id = id, MerchantReference = LocalPaymentSimulation.Reference(id),
            PaymentMethod = PaymentMethod.Vnpay, SessionStatus = PaymentSessionStatus.Pending,
            ExpiresAt = Now.AddMinutes(1), ExpectedAmount = 88000 };
        var payment = new PaymentRecord { PaymentKind = PaymentKind.Advance, ExpectedAmount = 88000,
            PaymentRecordStatus = PaymentRecordStatus.Unpaid };
        // Existing session can confirm even with less than 15 minutes left.
        var eligibility = new PaymentEligibilityDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            BookingStatus.Accepted, false, null, 88000, Now.AddMinutes(2), false);
        switch (scenario)
        {
            case "expired": session.ExpiresAt = Now; break;
            case "cancelled": eligibility = eligibility with { BookingStatus = BookingStatus.Cancelled }; break;
            case "blocking": eligibility = eligibility with { HasBlockingException = true }; break;
            case "paid": payment.AppliedAmount = 88000; break;
            case "amount": eligibility = eligibility with { ExpectedAmount = 1 }; break;
            case "real": session.MerchantReference = id.ToString("N"); break;
            case "closed": session.SessionStatus = PaymentSessionStatus.Closed; break;
            case "holdExpired": eligibility = eligibility with { HoldExpiresAt = Now }; break;
        }
        Assert.Equal(expected, LocalPaymentSimulation.CanConfirm(session, payment, eligibility, Now));
    }

    [Fact]
    public void RemainingConfirmation_RequiresEligibleCompletedTrip()
    {
        var session = new PaymentSession { MerchantReference = LocalPaymentSimulation.Reference(Guid.NewGuid()),
            PaymentMethod = PaymentMethod.Vnpay, SessionStatus = PaymentSessionStatus.Pending,
            ExpiresAt = Now.AddMinutes(1), ExpectedAmount = 132000 };
        var payment = new PaymentRecord { PaymentKind = PaymentKind.Remaining, ExpectedAmount = 132000,
            PaymentRecordStatus = PaymentRecordStatus.Unpaid };
        var eligibility = new PaymentEligibilityDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            BookingStatus.Completed, true, null, 132000, null, false);
        Assert.True(LocalPaymentSimulation.CanConfirm(session, payment, eligibility, Now));
        Assert.False(LocalPaymentSimulation.CanConfirm(session, payment, eligibility with { IsEligible = false }, Now));
    }
}
