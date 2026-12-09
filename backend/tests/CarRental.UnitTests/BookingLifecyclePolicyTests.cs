using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;
namespace CarRental.UnitTests;
public sealed class BookingLifecyclePolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);
    private static RentalBooking Booking(BookingStatus status = BookingStatus.Accepted) => new()
    { Id = Guid.NewGuid(), RenterId = Guid.NewGuid(), OwnerId = Guid.NewGuid(), BookingStatus = status,
      ScheduledStartAt = Now.AddHours(3), ScheduledEndAt = Now.AddHours(5), AcceptedAt = Now.AddMinutes(-30),
      HoldExpiresAt = Now.AddMinutes(30), ResponseDeadlineAt = Now.AddMinutes(10), AdvancePaymentAmount = 400000, CancellationPolicyVersion = "CANCEL_V1" };
    private static VerifiedPaymentEventDto Payment(RentalBooking b, int paidMinutes = 0, long amount = 400000) =>
        new(Guid.NewGuid(), b.Id, Guid.NewGuid(), "verified", amount, Now.AddMinutes(paidMinutes), Now.AddMinutes(15), Now.AddMinutes(35));
    [Fact] public void VerifiedOnTimeCanApply() { var b = Booking(); Assert.Equal(PaymentApplicationDecision.Apply, BookingLifecyclePolicy.DecideAdvance(b, Payment(b), Now.AddMinutes(35), false, true, null)); }
    [Theory]
    [InlineData(16, 400000)] [InlineData(-31, 400000)] [InlineData(0, 399999)] [InlineData(0, 0)]
    public void WrongAmountOrTimeRefunds(int minute, long amount) { var b = Booking(); Assert.Equal(PaymentApplicationDecision.RefundUnapplied, BookingLifecyclePolicy.DecideAdvance(b, Payment(b, minute, amount), Now.AddMinutes(35), false, true, null)); }
    [Theory] [InlineData(BookingStatus.Pending)] [InlineData(BookingStatus.Confirmed)] [InlineData(BookingStatus.Expired)] [InlineData(BookingStatus.Rejected)] [InlineData(BookingStatus.Completed)] [InlineData(BookingStatus.InProgress)]
    public void OtherStatesNeverConfirm(BookingStatus state) { var b = Booking(state); Assert.Equal(PaymentApplicationDecision.RefundUnapplied, BookingLifecyclePolicy.DecideAdvance(b, Payment(b), Now.AddMinutes(35), false, true, null)); }
    [Theory] [InlineData(true,true)] [InlineData(false,false)]
    public void BlockingOrMissingHoldPreventsApply(bool blocking, bool held) { var b = Booking(); Assert.Equal(PaymentApplicationDecision.RefundUnapplied, BookingLifecyclePolicy.DecideAdvance(b, Payment(b), Now.AddMinutes(35), blocking, held, null)); }
    [Fact] public void ExactSessionDeadlineIsOnTime() { var b = Booking(); Assert.True(BookingLifecyclePolicy.WasOnTime(b, Payment(b, 15))); }
    [Fact] public void ExactHoldDeadlineIsOnTime() { var b = Booking(); var e = Payment(b, 30) with { SessionExpiresAt = Now.AddMinutes(30) }; Assert.True(BookingLifecyclePolicy.WasOnTime(b, e)); }
    [Fact] public void OneTickAfterHoldIsLate() { var b = Booking(); var e = Payment(b, 30) with { GatewayPaidAt = Now.AddMinutes(30).AddTicks(1), SessionExpiresAt = Now.AddMinutes(31) }; Assert.False(BookingLifecyclePolicy.WasOnTime(b, e)); }
    [Fact] public void GraceBoundaryCannotApply() { var b = Booking(); Assert.Equal(PaymentApplicationDecision.RefundUnapplied, BookingLifecyclePolicy.DecideAdvance(b, Payment(b), Now.AddHours(1), false, true, null)); }
    [Fact] public void PreCancellationChargeGoesToPaymentReconciliationOnly() { var b = Booking(BookingStatus.Cancelled); b.CancelledAt = Now.AddMinutes(5); Assert.Equal(PaymentApplicationDecision.ReconcileCancellation, BookingLifecyclePolicy.DecideAdvance(b, Payment(b), Now.AddMinutes(35), false, false, BookingStatus.Accepted)); }
    [Fact] public void PostCancellationChargeIsUnapplied() { var b = Booking(BookingStatus.Cancelled); b.CancelledAt = Now.AddMinutes(-1); Assert.Equal(PaymentApplicationDecision.RefundUnapplied, BookingLifecyclePolicy.DecideAdvance(b, Payment(b), Now.AddMinutes(35), false, false, BookingStatus.Accepted)); }
    [Theory] [InlineData(29,true,false)] [InlineData(30,true,true)] [InlineData(30,false,false)] [InlineData(59,false,false)] [InlineData(60,false,true)]
    public void HoldExpiryBoundary(int minutes, bool unpaid, bool expected) => Assert.Equal(expected, BookingLifecyclePolicy.HasReachedExpiry(Booking(), Now.AddMinutes(minutes), unpaid));
    [Fact] public void PendingExpiresAtDeadline() => Assert.True(BookingLifecyclePolicy.HasReachedExpiry(Booking(BookingStatus.Pending), Now.AddMinutes(10), false));
    [Fact] public void WrongActorCannotCancel() { var b = Booking(); Assert.Equal(404, Assert.Throws<BookingRequestException>(() => BookingLifecyclePolicy.CancellationReason(b, Guid.NewGuid(), Now)).Status); }
    [Fact] public void OwnerCannotCancelPending() { var b = Booking(BookingStatus.Pending); Assert.Throws<BookingRequestException>(() => BookingLifecyclePolicy.CancellationReason(b, b.OwnerId, Now)); }
    [Fact] public void RenterCanCancelPending() { var b = Booking(BookingStatus.Pending); Assert.Equal(CancellationReasonCode.RenterRequest, BookingLifecyclePolicy.CancellationReason(b, b.RenterId, Now)); }
    [Fact] public void ExactTripStartRejectsOrdinaryCancel() { var b = Booking(); Assert.Throws<BookingRequestException>(() => BookingLifecyclePolicy.CancellationReason(b, b.RenterId, b.ScheduledStartAt)); }
    [Fact] public void CancellationRateIsPassedThroughNotCalculated() { var b = Booking(); var estimate = new CancellationEstimateDto(b.Id,true,null,"CANCEL_V1",1234,400000,12345,387655,false,Now); Assert.True(BookingLifecyclePolicy.MatchesEstimate(b,estimate,"CANCEL_V1",12345,false)); Assert.False(BookingLifecyclePolicy.MatchesEstimate(b,estimate,"CANCEL_V1",0,false)); }
    [Fact] public void ProvisionalRequiresAcknowledgement() { var b = Booking(); var estimate = new CancellationEstimateDto(b.Id,true,null,"CANCEL_V1",0,0,0,0,true,Now); Assert.False(BookingLifecyclePolicy.MatchesEstimate(b,estimate,"CANCEL_V1",0,false)); Assert.True(BookingLifecyclePolicy.MatchesEstimate(b,estimate,"CANCEL_V1",0,true)); }
}
