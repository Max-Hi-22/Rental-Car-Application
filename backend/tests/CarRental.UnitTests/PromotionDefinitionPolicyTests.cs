using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Promotion.Application.Definition;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class PromotionDefinitionPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);
    private static PromotionUpsertRequest Valid => new("SAVE100", "Holiday", null, 100000, PromotionScope.AllOwnerVehicles, [], Now, Now.AddDays(1), 100, 1, null, null);

    [Theory]
    [InlineData(false, PromotionScope.AllOwnerVehicles, true)]
    [InlineData(false, PromotionScope.AllPlatform, false)]
    [InlineData(false, PromotionScope.SelectedVehicles, true)]
    [InlineData(true, PromotionScope.AllOwnerVehicles, false)]
    [InlineData(true, PromotionScope.AllPlatform, true)]
    [InlineData(true, PromotionScope.SelectedVehicles, true)]
    public void ScopeIsRoleBound(bool admin, PromotionScope scope, bool valid) => Assert.Equal(valid, PromotionDefinitionPolicy.ScopeAllowed(admin, scope));

    [Fact]
    public void ValidDefinitionAndExposure()
    {
        PromotionDefinitionPolicy.Validate(Valid, false);
        Assert.Equal(10000000L, PromotionDefinitionPolicy.Exposure(Valid.DiscountAmount, Valid.MaxRedemptions));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, 100001)]
    [InlineData(long.MaxValue, 100000)]
    public void InvalidExposure(long discount, int max) => Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Exposure(discount, max));

    [Fact]
    public void ValidateInvalidScopeAndLimits()
    {
        Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Validate(Valid with { Scope = PromotionScope.SelectedVehicles }, false));
        Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Validate(Valid with { PerAccountLimit = 101 }, false));
        Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Validate(Valid with { MinBillableDays = 0 }, false));
        Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Validate(Valid with { EndsAt = Now }, false));
        var id = Guid.NewGuid();
        Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Validate(Valid with { Scope = PromotionScope.SelectedVehicles, VehicleIds = [id, id] }, false));
        Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Validate(Valid with { Code = "TẾT2026" }, false));
    }

    [Fact]
    public void OwnershipCannotBeBypassedByAdmin()
    {
        var owner = Guid.NewGuid();
        Assert.True(PromotionDefinitionPolicy.CanEdit(false, owner, FundingSource.Owner, owner));
        Assert.False(PromotionDefinitionPolicy.CanEdit(false, Guid.NewGuid(), FundingSource.Owner, owner));
        Assert.False(PromotionDefinitionPolicy.CanEdit(true, Guid.NewGuid(), FundingSource.Owner, owner));
        Assert.True(PromotionDefinitionPolicy.CanEdit(true, Guid.NewGuid(), FundingSource.Admin, null));
    }

    [Theory]
    [InlineData(5, 2, 5, 2, true)]
    [InlineData(4, 2, 5, 2, false)]
    [InlineData(5, 1, 5, 2, false)]
    public void QuotaCannotDropBelowUsed(int max, int per, int used, int highest, bool valid) => Assert.Equal(valid, PromotionDefinitionPolicy.QuotaAllows(max, per, used, highest));

    [Fact]
    public void EffectiveStatusUsesHalfOpenWindow()
    {
        Assert.Equal(PromotionEffectiveStatus.Scheduled, PromotionDefinitionPolicy.Effective(PromotionStatus.Active, Now, Now.AddHours(1), Now.AddTicks(-1)));
        Assert.Equal(PromotionEffectiveStatus.Active, PromotionDefinitionPolicy.Effective(PromotionStatus.Active, Now, Now.AddHours(1), Now));
        Assert.Equal(PromotionEffectiveStatus.Expired, PromotionDefinitionPolicy.Effective(PromotionStatus.Active, Now, Now.AddHours(1), Now.AddHours(1)));
        Assert.Equal(PromotionEffectiveStatus.Inactive, PromotionDefinitionPolicy.Effective(PromotionStatus.Inactive, Now, Now.AddHours(1), Now.AddHours(2)));
    }

    [Theory]
    [InlineData(PromotionStatus.Draft, PromotionAction.Activate, PromotionStatus.Active)]
    [InlineData(PromotionStatus.Active, PromotionAction.Deactivate, PromotionStatus.Inactive)]
    [InlineData(PromotionStatus.Active, PromotionAction.Suspend, PromotionStatus.Suspended)]
    [InlineData(PromotionStatus.Inactive, PromotionAction.Delete, PromotionStatus.Deleted)]
    [InlineData(PromotionStatus.Deleted, PromotionAction.Delete, PromotionStatus.Deleted)]
    public void AllowedTransitions(PromotionStatus current, PromotionAction action, PromotionStatus expected) =>
        Assert.Equal(expected, PromotionDefinitionPolicy.Next(current, null, action, Now.AddDays(1), Now));

    [Fact]
    public void DeletedAndSuspendedCannotBeActivated()
    {
        Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Next(PromotionStatus.Deleted, null, PromotionAction.Activate, Now.AddDays(1), Now));
        Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Next(PromotionStatus.Suspended, PromotionStatus.Active, PromotionAction.Activate, Now.AddDays(1), Now));
        Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Next(PromotionStatus.Draft, null, PromotionAction.Activate, Now, Now));
    }

    [Theory]
    [InlineData(PromotionStatus.Active)]
    [InlineData(PromotionStatus.Inactive)]
    public void ReinstateRestoresPriorStatus(PromotionStatus prior) => Assert.Equal(prior, PromotionDefinitionPolicy.Next(PromotionStatus.Suspended, prior, PromotionAction.Reinstate, Now.AddDays(1), Now));

    [Fact]
    public void ExpiredCannotBeReinstated() => Assert.Throws<BookingRequestException>(() => PromotionDefinitionPolicy.Next(PromotionStatus.Suspended, PromotionStatus.Active, PromotionAction.Reinstate, Now, Now));
}
