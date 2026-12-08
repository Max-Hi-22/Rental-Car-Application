using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Promotion.Application.Redemption;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Promotion.Application.Definition;

public enum PromotionAction { Activate, Deactivate, Delete, Suspend, Reinstate }

public static class PromotionDefinitionPolicy
{
    public static bool ScopeAllowed(bool admin, PromotionScope scope) => scope == PromotionScope.SelectedVehicles ||
        (admin ? scope == PromotionScope.AllPlatform : scope == PromotionScope.AllOwnerVehicles);

    public static long Exposure(long discount, int max)
    {
        // JavaScript DTOs use integer numbers. Keep exposure exactly representable.
        if (discount <= 0 || max is < 1 or > 100000 || discount > 9_007_199_254_740_991L / max)
            throw new BookingRequestException("INVALID_PROMOTION_EXPOSURE", 400);
        return discount * max;
    }

    public static void Validate(PromotionUpsertRequest request, bool admin)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 100 || request.Description?.Trim().Length > 500 ||
            !ScopeAllowed(admin, request.Scope) || request.StartsAt == default || request.EndsAt <= request.StartsAt ||
            request.PerAccountLimit < 1 || request.PerAccountLimit > request.MaxRedemptions || request.MinBillableDays is <= 0 ||
            request.VehicleIds is null || request.VehicleIds.Any(x => x == Guid.Empty) || request.VehicleIds.Distinct().Count() != request.VehicleIds.Count ||
            (request.Scope == PromotionScope.SelectedVehicles ? request.VehicleIds.Count == 0 : request.VehicleIds.Count != 0))
            throw new BookingRequestException("INVALID_PROMOTION_CONFIGURATION", 400);
        _ = Exposure(request.DiscountAmount, request.MaxRedemptions);
        if (request.Code is not null && RedemptionPolicy.Normalize(request.Code) is null)
            throw new BookingRequestException("INVALID_PROMOTION_CODE", 400);
    }

    public static bool CanEdit(bool admin, Guid actor, FundingSource funding, Guid? owner) =>
        admin ? funding == FundingSource.Admin : funding == FundingSource.Owner && owner == actor;

    public static bool QuotaAllows(int max, int perAccount, int used, int highestPersonal) => max >= used && perAccount >= highestPersonal;

    public static PromotionEffectiveStatus Effective(PromotionStatus status, DateTimeOffset starts, DateTimeOffset ends, DateTimeOffset now) =>
        status == PromotionStatus.Active && now >= ends ? PromotionEffectiveStatus.Expired :
        status == PromotionStatus.Active && now < starts ? PromotionEffectiveStatus.Scheduled :
        WireEnum<PromotionEffectiveStatus>.Parse(WireEnum<PromotionStatus>.Format(status));

    public static PromotionStatus Next(PromotionStatus status, PromotionStatus? prior, PromotionAction action, DateTimeOffset ends, DateTimeOffset now) => action switch
    {
        PromotionAction.Activate when (status is PromotionStatus.Draft or PromotionStatus.Inactive or PromotionStatus.Active) && ends > now => PromotionStatus.Active,
        PromotionAction.Deactivate when status is PromotionStatus.Active or PromotionStatus.Inactive => PromotionStatus.Inactive,
        PromotionAction.Delete when status is PromotionStatus.Draft or PromotionStatus.Active or PromotionStatus.Inactive or PromotionStatus.Deleted => PromotionStatus.Deleted,
        PromotionAction.Suspend when status is PromotionStatus.Active or PromotionStatus.Inactive or PromotionStatus.Suspended => PromotionStatus.Suspended,
        PromotionAction.Reinstate when status == PromotionStatus.Suspended && (prior is PromotionStatus.Active or PromotionStatus.Inactive) && ends > now => prior.GetValueOrDefault(),
        _ => throw new BookingRequestException("PROMOTION_STATUS_TRANSITION_NOT_ALLOWED", 409)
    };
}
