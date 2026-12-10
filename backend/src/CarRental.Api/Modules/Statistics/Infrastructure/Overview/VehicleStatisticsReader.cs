using CarRental.Api.Modules.Account.Application;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Vehicle.Application;
using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Statistics.Infrastructure.Overview;

public sealed record VehicleStatisticsSnapshot(
    int VehicleCount,
    int ActiveVehicleCount,
    int RentedVehicleCount,
    int SafetyBlockedVehicleCount);

public sealed class VehicleStatisticsReader(AppDbContext db)
{
    public async Task<VehicleStatisticsSnapshot> GetSnapshotAsync(
        StatisticsFilterDto filter,
        StatisticsScopeDto scope,
        DateTimeOffset asOfAt,
        CancellationToken cancellationToken)
    {
        if (!scope.IsAdmin && scope.OwnerId is null)
        {
            throw new InvalidOperationException(
                "Vehicle Owner scope is required.");
        }

        // 1. Load vehicle listings within the requested scope.
        var listingQuery = db.Set<VehicleListing>()
            .AsNoTracking()
            .Where(v => v.DeletedAt == null);

        if (!scope.IsAdmin)
        {
            listingQuery = listingQuery.Where(
                v => v.OwnerId == scope.OwnerId);
        }
        else if (filter.OwnerId.HasValue)
        {
            listingQuery = listingQuery.Where(
                v => v.OwnerId == filter.OwnerId.Value);
        }

        if (filter.VehicleId.HasValue)
        {
            listingQuery = listingQuery.Where(
                v => v.Id == filter.VehicleId.Value);
        }

        var listings = await listingQuery.ToListAsync(
            cancellationToken);

        var vehicleCount = listings
            .Select(v => v.VehicleIdentityId)
            .Distinct()
            .Count();

        // 2. Determine active listings using the existing vehicle policy.
        var eligibleListings = listings
            .Where(v => VehiclePolicy.ListingEligible(
                v,
                existingConfirmed: false))
            .ToList();

        var activeVehicleCount = 0;

        if (eligibleListings.Count > 0)
        {
            var listingIds = eligibleListings
                .Select(v => v.Id)
                .Distinct()
                .ToArray();

            var ownerIds = eligibleListings
                .Select(v => v.OwnerId)
                .Distinct()
                .ToArray();

            var vehicleDocuments = await db.Set<VehicleDocument>()
                .AsNoTracking()
                .Where(d =>
                    d.IsCurrent &&
                    listingIds.Contains(d.VehicleId))
                .ToListAsync(cancellationToken);

            var documentsByVehicle = vehicleDocuments
                .GroupBy(d => d.VehicleId)
                .ToDictionary(g => g.Key, g => g.ToList());

            // Load owner accounts in one query.
            var owners = await db.Users
                .AsNoTracking()
                .Where(u => ownerIds.Contains(u.Id))
                .ToListAsync(cancellationToken);

            // Load current identity documents in one query.
            var identityDocuments = await db.Set<IdentityDocument>()
                .AsNoTracking()
                .Where(d =>
                    d.IsCurrent &&
                    ownerIds.Contains(d.AccountId))
                .ToListAsync(cancellationToken);

            var identityDocumentsByOwner = identityDocuments
                .GroupBy(d => d.AccountId)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<IdentityDocument>)g.ToList());

            // Load role grants in one query.
            var roleGrants = await (
                from userRole in db.Set<IdentityUserRole<Guid>>()
                    .AsNoTracking()
                join role in db.Roles.AsNoTracking()
                    on userRole.RoleId equals role.Id
                where ownerIds.Contains(userRole.UserId)
                select new
                {
                    userRole.UserId,
                    role.Name
                })
                .ToListAsync(cancellationToken);

            var grantsByOwner = roleGrants
                .GroupBy(x => x.UserId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyCollection<string>)g
                        .Where(x => x.Name != null)
                        .Select(x => x.Name!)
                        .ToArray());

            var eligibleOwnerIds = new HashSet<Guid>();

            foreach (var owner in owners)
            {
                var documents = identityDocumentsByOwner.TryGetValue(
                    owner.Id,
                    out var ownerDocuments)
                    ? ownerDocuments
                    : Array.Empty<IdentityDocument>();

                var grants = grantsByOwner.TryGetValue(
                    owner.Id,
                    out var ownerGrants)
                    ? ownerGrants
                    : Array.Empty<string>();

                var verification = AccountPolicy.Verification(
                    owner,
                    documents,
                    asOfAt);

                var effectiveRoles = AccountPolicy.EffectiveRoles(
                    owner.AccountStatus,
                    verification,
                    grants,
                    owner.EmailConfirmed);

                if (effectiveRoles.Contains(RoleNames.VehicleOwner))
                {
                    eligibleOwnerIds.Add(owner.Id);
                }
            }

            activeVehicleCount = eligibleListings
                .Where(v =>
                    eligibleOwnerIds.Contains(v.OwnerId) &&
                    documentsByVehicle.TryGetValue(
                        v.Id,
                        out var documents) &&
                    VehiclePolicy.DocumentsValid(
                        v.InspectionRequired,
                        documents,
                        asOfAt))
                .Select(v => v.VehicleIdentityId)
                .Distinct()
                .Count();
        }

        // 3. Vehicles with an InProgress booking.
        var inProgressQuery = db.Set<RentalBooking>()
            .AsNoTracking()
            .Where(b => b.BookingStatus == BookingStatus.InProgress);

        if (!scope.IsAdmin)
        {
            inProgressQuery = inProgressQuery.Where(
                b => b.OwnerId == scope.OwnerId);
        }
        else if (filter.OwnerId.HasValue)
        {
            inProgressQuery = inProgressQuery.Where(
                b => b.OwnerId == filter.OwnerId.Value);
        }

        if (filter.VehicleId.HasValue)
        {
            inProgressQuery = inProgressQuery.Where(
                b => b.VehicleId == filter.VehicleId.Value);
        }

        var inProgressVehicleIds = await inProgressQuery
            .Select(b => b.VehicleIdentityId)
            .Distinct()
            .ToListAsync(cancellationToken);

        // 4. Vehicles with a safety block active at asOfAt.
        // Use the booking snapshot for OwnerId and VehicleIdentityId.
        var safetyBlockQuery =
            from block in db.Set<VehicleSafetyBlock>().AsNoTracking()
            join booking in db.Set<RentalBooking>().AsNoTracking()
                on block.BookingId equals booking.Id
            where block.BlockedFromAt <= asOfAt &&
                  (block.KnownSafeAt == null ||
                   block.KnownSafeAt > asOfAt - BookingRules.Buffer)
            select new
            {
                block.KnownSafeAt,
                booking.VehicleId,
                booking.OwnerId,
                booking.VehicleIdentityId
            };

        if (!scope.IsAdmin)
        {
            safetyBlockQuery = safetyBlockQuery.Where(
                x => x.OwnerId == scope.OwnerId);
        }
        else if (filter.OwnerId.HasValue)
        {
            safetyBlockQuery = safetyBlockQuery.Where(
                x => x.OwnerId == filter.OwnerId.Value);
        }

        if (filter.VehicleId.HasValue)
        {
            safetyBlockQuery = safetyBlockQuery.Where(
                x => x.VehicleId == filter.VehicleId.Value);
        }

        var safetyBlockCandidates = await safetyBlockQuery
            .ToListAsync(cancellationToken);

        var safetyBlockedVehicleIds = safetyBlockCandidates
            .Where(x =>
                asOfAt < SafetyBlockPolicy.EffectiveEnd(x.KnownSafeAt))
            .Select(x => x.VehicleIdentityId)
            .Distinct()
            .ToHashSet();

        // 5. Rented = InProgress OR actively safety-blocked.
        var rentedVehicleCount = inProgressVehicleIds
            .Concat(safetyBlockedVehicleIds)
            .Distinct()
            .Count();

        return new VehicleStatisticsSnapshot(
            vehicleCount,
            activeVehicleCount,
            rentedVehicleCount,
            safetyBlockedVehicleIds.Count);
    }
}
