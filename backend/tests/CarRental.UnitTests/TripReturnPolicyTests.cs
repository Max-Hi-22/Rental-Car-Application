using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Modules.Statistics.Api.Overview;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class TripReturnPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);
    private static RentalBooking Booking(int version = 2) => new()
    {
        Id = Guid.NewGuid(), RenterId = Guid.NewGuid(), OwnerId = Guid.NewGuid(), TripFlowVersion = version,
        ScheduledStartAt = Now.AddHours(1), ScheduledEndAt = Now.AddHours(3), ConfirmedAt = Now.AddMinutes(-5),
        BookingStatus = BookingStatus.Confirmed, TotalRentalFee = 1200000, AdvancePaymentAmount = 480000, RemainingRentalFee = 720000
    };
    private static PaymentSummaryDto Summary(RentalBooking b, long balance) => new(b.Id, b.TotalRentalFee,
        b.AdvancePaymentAmount, b.RemainingRentalFee, b.AdvancePaymentAmount, balance, 0,
        balance == b.RemainingRentalFee ? OverallPaymentStatus.FullyPaid : OverallPaymentStatus.AdvancePaid,
        b.RemainingRentalFee-balance, 0, false, [], 0, 0, 0, false, false, null, false, "VND", true);
    [Fact]
    public void PickupOccupancyUsesPhysicalIdentityAndOnlyOtherActiveTrips()
    {
        var current = new RentalBooking { Id = Guid.NewGuid(), VehicleIdentityId = Guid.NewGuid(),
            VehicleId = Guid.NewGuid(), TripFlowVersion = 2, BookingStatus = BookingStatus.Confirmed };
        var other = new RentalBooking { Id = Guid.NewGuid(), VehicleIdentityId = current.VehicleIdentityId,
            VehicleId = Guid.NewGuid(), TripFlowVersion = 1, BookingStatus = BookingStatus.InProgress };
        var occupied = TripReturnPolicy.OtherActiveTrip(current.Id, current.VehicleIdentityId).Compile();
        Assert.True(occupied(other)); // A legacy trip on another listing still blocks pickup.
        other.BookingStatus = BookingStatus.Completed;
        Assert.False(occupied(other));
        other.BookingStatus = BookingStatus.Confirmed;
        Assert.False(occupied(other));
        other.BookingStatus = BookingStatus.InProgress;
        var differentVehicle = new RentalBooking { Id = Guid.NewGuid(), VehicleIdentityId = Guid.NewGuid(),
            BookingStatus = BookingStatus.InProgress };
        Assert.False(occupied(differentVehicle));
        current.BookingStatus = BookingStatus.InProgress;
        Assert.False(occupied(current));
    }
    [Fact]
    public void NewBookingRequiresPickupAndNotPastEnd()
    {
        var b=Booking(); Assert.False(TripReturnPolicy.CanPayRemaining(b, Now, true));
        b.PickupReadyAt=Now; Assert.False(TripReturnPolicy.CanPayRemaining(b, Now, false));
        Assert.True(TripReturnPolicy.CanPayRemaining(b, Now, true));
        Assert.True(TripReturnPolicy.CanPayRemaining(b, b.ScheduledStartAt, false));
        Assert.False(TripReturnPolicy.CanPayRemaining(b, b.ScheduledEndAt, true));
        b.BookingStatus=BookingStatus.Cancelled; Assert.False(TripReturnPolicy.CanPayRemaining(b, Now, true));
    }
    [Fact]
    public void DemoPickupOnlyOpensBalanceWithoutStartingTrip()
    {
        var b = Booking();
        Assert.True(TripReturnPolicy.TryPrepareDemoPickup(b, Now));
        Assert.Equal(BookingStatus.Confirmed, b.BookingStatus);
        Assert.Null(b.StartedAt);
        Assert.Equal(Now, b.PickupReadyAt!.Value);
        Assert.True(TripReturnPolicy.CanPayRemaining(b, Now, true));
        Assert.False(TripReturnPolicy.FullyPaid(b, Summary(b, 0)));
        Assert.False(TripReturnPolicy.TryPrepareDemoPickup(b, Now));
    }
    [Fact]
    public void DemoPickupRejectsLegacyCancelledAndExpiredRentalWindow()
    {
        Assert.False(TripReturnPolicy.TryPrepareDemoPickup(Booking(1), Now));
        var b = Booking(); b.BookingStatus = BookingStatus.Cancelled;
        Assert.False(TripReturnPolicy.TryPrepareDemoPickup(b, Now));
        b.BookingStatus = BookingStatus.Confirmed;
        Assert.False(TripReturnPolicy.TryPrepareDemoPickup(b, b.ScheduledEndAt));
        Assert.Null(b.PickupReadyAt);
    }
    [Fact]
    public void LegacyBookingStillPaysAfterCompletion()
    {
        var b=Booking(1); Assert.False(TripReturnPolicy.CanPayRemaining(b, Now, true));
        b.BookingStatus=BookingStatus.Completed; Assert.True(TripReturnPolicy.CanPayRemaining(b, Now, false));
    }
    [Fact]
    public void FullPaymentRequiresExactVerifiedAmounts()
    {
        var b=Booking(); Assert.False(TripReturnPolicy.FullyPaid(b,Summary(b,0)));
        Assert.True(TripReturnPolicy.FullyPaid(b,Summary(b,720000)));
        Assert.False(TripReturnPolicy.FullyPaid(b,Summary(b,720000) with {BookingId=Guid.NewGuid()}));
        Assert.False(TripReturnPolicy.FullyPaid(b,Summary(b,720000) with {AppliedAdvanceAmount=0}));
    }
    [Fact]
    public void SkipTwoDoesNotPermitEarlyReturnOutsideDemo()
    {
        var b=Booking(); b.BookingStatus=BookingStatus.InProgress; b.StartedAt=Now;
        Assert.False(TripReturnPolicy.CanConfirmReturn(b,Now,true));
        b.ReturnReadyAt=Now; Assert.True(TripReturnPolicy.CanConfirmReturn(b,Now,true));
        Assert.False(TripReturnPolicy.CanConfirmReturn(b,Now,false));
        Assert.True(TripReturnPolicy.CanConfirmReturn(b,b.ScheduledEndAt,false));
        b.BookingStatus=BookingStatus.Completed; Assert.False(TripReturnPolicy.CanConfirmReturn(b,b.ScheduledEndAt,false));
    }
    [Fact]
    public void DemoActionsDisappearAfterReadinessRecorded()
    {
        var b=Booking(); Assert.Equal("DEMO_START_TRIP",BookingTripSimulationPolicy.Action(b,b.RenterId,false,true));
        b.PickupReadyAt=Now; Assert.Null(BookingTripSimulationPolicy.Action(b,b.RenterId,false,true));
        b.BookingStatus=BookingStatus.InProgress;b.StartedAt=Now;
        Assert.Equal("DEMO_COMPLETE_TRIP",BookingTripSimulationPolicy.Action(b,b.RenterId,false,true));
        b.ReturnReadyAt=Now;Assert.Null(BookingTripSimulationPolicy.Action(b,b.RenterId,false,true));
    }
    [Fact]
    public void CollateralComplaintAndDamageAreDistinctFromFalseTrip()
    {
        Assert.False(ExceptionPolicy.ActorCanReport(ExceptionType.CollateralNotReturned,true,Now,Now));
        Assert.True(ExceptionPolicy.ActorCanReport(ExceptionType.CollateralNotReturned,false,Now,Now));
        Assert.True(TripReturnPolicy.CanFinishWithException(ExceptionType.VehicleDamage));
        Assert.True(TripReturnPolicy.CanFinishWithException(ExceptionType.CollateralNotReturned));
        Assert.False(TripReturnPolicy.CanFinishWithException(ExceptionType.FalseTripStatus));
    }
    [Fact]
    public void RevenueCountsSignedLedgerWithoutCommissionOrCollateral()
    {
        var car=Guid.NewGuid();var totals=RevenueAggregation.Total([
            new(car,Now,OwnerSettlementEntryKinds.CustomerRental,1200000),
            new(car,Now,OwnerSettlementEntryKinds.AdminSubsidy,100000),
            new(car,Now,OwnerSettlementEntryKinds.CancellationFee,480000),
            new(car,Now,OwnerSettlementEntryKinds.CustomerRental,-1200000)]);
        Assert.Equal(580000L,totals.OwnerEarnings);Assert.Equal(0L,totals.CustomerRental);
        Assert.Equal(100000L,totals.AdminSubsidy);Assert.Equal(480000L,totals.CancellationFees);
        Assert.Equal("2026-12-11",RevenueAggregation.Period(Now.AddHours(8),StatisticsGroupBy.Day));
    }
}
