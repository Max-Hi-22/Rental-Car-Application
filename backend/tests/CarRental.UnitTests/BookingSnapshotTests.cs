using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class BookingSnapshotTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);
    private static VehicleBookingInfoDto Vehicle() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
        "Toyota", "Vios", "TEST", "Test address", "79", "Test district", VehicleType.Sedan,
        100_000, 800_000, 1, ApprovalStatus.Approved, ListingStatus.Active, Now.AddYears(1));
    private static RentalQuoteDto Quote(Guid vehicleId) => new(VehicleId: vehicleId, QuoteId: Guid.NewGuid(),
        ScheduledStartAt: Now.AddDays(2), ScheduledEndAt: Now.AddDays(2).AddHours(2), PricingMode: PricingMode.Hourly,
        DurationMinutes: 120, BillableUnits: 2, UnitRate: 100_000, BaseRentalFee: 200_000, DiscountAmount: 0,
        TotalRentalFee: 200_000, AdvancePaymentAmount: 80_000, RemainingRentalFee: 120_000,
        AdminSubsidyAmount: 0, OwnerDiscountAmount: 0, OwnerRentalEntitlement: 200_000, Currency: "VND",
        PromotionCode: null, PromotionId: null, PromotionVersion: null, FundingSource: FundingSource.None,
        ExpiresAt: Now.AddMinutes(10), BillingPolicyVersion: "BILLING_V1", CancellationPolicyVersion: "CANCEL_V1", CollateralPolicyVersion: "COLLATERAL_V1",
        CollateralRequiredAmount: 15_000_000, AllowedCollateralTypes: [CollateralType.Cash15M]);

    [Fact]
    public void NewBookingCopiesQuoteAndCreatesInitialHistory()
    {
        var vehicle = Vehicle(); var renter = Guid.NewGuid();
        // Payment has already calculated and validated these amounts.
        var quote = Quote(vehicle.VehicleId) with
        {
            PromotionId = Guid.NewGuid(), PromotionVersion = 1, PromotionCode = "ADMIN50",
            FundingSource = FundingSource.Admin, DiscountAmount = 50_000,
            TotalRentalFee = 150_000, AdvancePaymentAmount = 60_000, RemainingRentalFee = 90_000,
            AdminSubsidyAmount = 50_000, OwnerDiscountAmount = 0, OwnerRentalEntitlement = 200_000
        };
        var booking = BookingSnapshotFactory.CreatePending(renter, vehicle, quote, CollateralType.Cash15M, true, Now);
        var history = BookingSnapshotFactory.InitialHistory(booking, Now);
        Assert.Equal(BookingStatus.Pending, booking.BookingStatus);
        Assert.Equal(quote.QuoteId, booking.QuoteId);
        Assert.Equal(quote.TotalRentalFee, booking.TotalRentalFee);
        Assert.Equal(quote.AdvancePaymentAmount, booking.AdvancePaymentAmount);
        Assert.Equal(quote.RemainingRentalFee, booking.RemainingRentalFee);
        Assert.Equal(quote.AdminSubsidyAmount!.Value, booking.AdminSubsidyAmount);
        Assert.Equal(quote.OwnerDiscountAmount!.Value, booking.OwnerDiscountAmount);
        Assert.Equal(quote.OwnerRentalEntitlement!.Value, booking.OwnerRentalEntitlement);
        Assert.Equal(quote.FundingSource!.Value, booking.FundingSource);
        Assert.Equal(quote.CancellationPolicyVersion, booking.CancellationPolicyVersion);
        Assert.Equal(vehicle.VehicleIdentityId, booking.VehicleIdentityId);
        Assert.Equal(Now.AddDays(1), booking.ResponseDeadlineAt);
        Assert.Equal(booking.Id, history.BookingId);
        Assert.Equal(1, history.StateVersion);
        Assert.Null(history.PreviousStatus);
        Assert.Null(booking.HoldExpiresAt);
    }

    [Fact]
    public void RejectsExpiredQuote()
    {
        var v = Vehicle(); var q = Quote(v.VehicleId) with { ExpiresAt = Now };
        Assert.Throws<ArgumentException>(() => BookingSnapshotFactory.CreatePending(Guid.NewGuid(), v, q, CollateralType.Cash15M, true, Now));
    }

    [Fact]
    public void RejectsSelfRental()
    {
        var v = Vehicle();
        Assert.Throws<ArgumentException>(() => BookingSnapshotFactory.CreatePending(v.OwnerId, v, Quote(v.VehicleId), CollateralType.Cash15M, true, Now));
    }

    [Fact]
    public void RejectsMissingCollateralAcknowledgement()
    {
        var v = Vehicle();
        Assert.Throws<ArgumentException>(() => BookingSnapshotFactory.CreatePending(Guid.NewGuid(), v, Quote(v.VehicleId), CollateralType.Cash15M, false, Now));
    }

    [Fact]
    public void RejectsIncompleteInternalQuote()
    {
        var v = Vehicle(); var q = Quote(v.VehicleId) with { OwnerRentalEntitlement = null };
        Assert.Throws<ArgumentException>(() => BookingSnapshotFactory.CreatePending(Guid.NewGuid(), v, q, CollateralType.Cash15M, true, Now));
    }
}
