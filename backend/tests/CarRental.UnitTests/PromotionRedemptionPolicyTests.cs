using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Promotion.Application.Redemption;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class PromotionRedemptionPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Account = Guid.NewGuid(), Owner = Guid.NewGuid(), Vehicle = Guid.NewGuid(), Promo = Guid.NewGuid();
    private static PromotionDefinitionSnapshot Definition() => new(Promo, 1, "SAVE100", "Save", null, 100_000,
        FundingSource.Owner, Owner, PromotionScope.AllOwnerVehicles, PromotionStatus.Active,
        Now, Now.AddDays(1), 10, 1, null, []);
    private static PromotionValidationInputDto Input() => new(Account, Vehicle, Owner, Now.AddDays(1), Now.AddDays(2),
        PricingMode.Daily, 1, 1_000_000, "SAVE100");

    [Theory]
    [InlineData(" save-100 ", "SAVE-100")]
    [InlineData("ſAVE100", null)]
    [InlineData("ＡBCD", null)]
    [InlineData("ABC", null)]
    [InlineData("ABC_123", null)]
    public void CodeNormalizationIsAscii(string value, string? expected) => Assert.Equal(expected, RedemptionPolicy.Normalize(value));

    [Theory]
    [InlineData(10, 0, "PROMOTION_QUOTA_EXHAUSTED")]
    [InlineData(9, 1, "PROMOTION_ACCOUNT_LIMIT")]
    [InlineData(9, 0, null)]
    public void QuotaReasons(int total, int personal, string? expected) =>
        Assert.Equal(expected, RedemptionPolicy.QuotaReason(total, personal, 10, 1));

    [Fact] public void StartIsInclusiveAndTripMayEndAfterExpiry() => Assert.Null(RedemptionPolicy.ValidationReason(Definition(), Input(), Now));
    [Fact] public void EndIsExclusive() => Assert.Equal("PROMOTION_EXPIRED", RedemptionPolicy.ValidationReason(Definition(), Input(), Now.AddDays(1)));
    [Fact] public void MissingCode() => Assert.Equal("PROMOTION_NOT_FOUND", RedemptionPolicy.ValidationReason(null, Input(), Now));
    [Fact] public void InactiveVoucher() => Assert.Equal("PROMOTION_NOT_ELIGIBLE", RedemptionPolicy.ValidationReason(Definition() with { Status = PromotionStatus.Inactive }, Input(), Now));
    [Fact] public void SelfRental() => Assert.Equal("PROMOTION_NOT_ELIGIBLE", RedemptionPolicy.ValidationReason(Definition(), Input() with { AccountId = Owner }, Now));
    [Fact] public void DifferentOwner() => Assert.Equal("PROMOTION_NOT_ELIGIBLE", RedemptionPolicy.ValidationReason(Definition(), Input() with { OwnerId = Guid.NewGuid() }, Now));
    [Fact] public void HourlyDoesNotMeetDailyMinimum() => Assert.Equal("PROMOTION_NOT_ELIGIBLE", RedemptionPolicy.ValidationReason(Definition() with { MinBillableDays = 1 }, Input() with { PricingMode = PricingMode.Hourly }, Now));
    [Fact] public void DiscountMustLeavePositiveTotal() => Assert.Equal("PROMOTION_INVALID_DISCOUNT", RedemptionPolicy.ValidationReason(Definition() with { DiscountAmount = 1_000_000 }, Input(), Now));
    [Fact] public void SelectedScopeRejectsOtherVehicles() => Assert.Equal("PROMOTION_NOT_ELIGIBLE", RedemptionPolicy.ValidationReason(Definition() with { Scope = PromotionScope.SelectedVehicles, VehicleIds = [Guid.NewGuid()] }, Input(), Now));

    [Theory]
    [InlineData(FundingSource.Owner, true)]
    [InlineData(FundingSource.Admin, false)]
    public void ReserveMustMatchFundingSnapshot(FundingSource funding, bool expected)
    {
        var i = Input(); var p = Definition();
        var b = new RentalBooking { Id = Guid.NewGuid(), QuoteId = Guid.NewGuid(), RenterId = Account, OwnerId = Owner,
            VehicleId = Vehicle, ScheduledStartAt = i.ScheduledStartAt, ScheduledEndAt = i.ScheduledEndAt,
            PricingMode = i.PricingMode, BillableUnits = i.BillableUnits, BaseRentalFee = i.BaseRentalFee,
            PromotionId = Promo, PromotionVersion = 1, PromotionCode = p.Code, DiscountAmount = p.DiscountAmount,
            FundingSource = funding, BookingStatus = BookingStatus.Pending };
        var command = new PromotionReservationCommandDto(b.Id, b.QuoteId, Account, Vehicle, Owner,
            i.ScheduledStartAt, i.ScheduledEndAt, i.PricingMode, i.BillableUnits, i.BaseRentalFee, Promo, 1, p.Code, p.DiscountAmount);
        Assert.Equal(expected, RedemptionPolicy.MatchesBooking(b, command, p));
        Assert.False(RedemptionPolicy.MatchesBooking(b, command with { QuoteId = Guid.NewGuid() }, p));
    }
}
