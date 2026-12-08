using System.Security.Cryptography;
using System.Text.Json;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Promotion.Application.Redemption;
using CarRental.Api.Modules.Promotion.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Promotion.Application.Definition;

public sealed record PromotionDefinitionDto(Guid PromotionId, Guid CreatorId, Guid? OwnerId, string Code, string Name,
    string? Description, long DiscountAmount, FundingSource FundingSource, PromotionScope Scope, IReadOnlyList<Guid> VehicleIds,
    DateTimeOffset StartsAt, DateTimeOffset EndsAt, PromotionStatus PromotionStatus, PromotionEffectiveStatus EffectiveStatus,
    int MaxRedemptions, int PerAccountLimit, int? MinBillableDays, int ReservedCount, int ConsumedCount, int AvailableCount,
    long MaximumFundingExposure, int PromotionVersion, string Version);

public sealed class PromotionDefinitionService(AppDbContext db, IUnitOfWork uow, ISharedLock locks, IClock clock, IServiceProvider services)
    : IPromotionDefinitionReader
{
    private IQueryable<PromotionDefinition> ReadQuery => db.Set<PromotionDefinition>().AsNoTracking().Include(x => x.Vehicles).AsSingleQuery();
    private const string CreateOperation = "PROMOTION_CREATE";
    private T Require<T>() where T : class => services.GetService<T>() ?? throw new BookingRequestException("PROMOTION_DEPENDENCY_UNAVAILABLE", 503);

    private static PromotionDefinitionSnapshot Snapshot(PromotionDefinition p) => new(p.Id, p.PromotionVersion, p.Code, p.Name,
        p.Description, p.DiscountAmount, p.FundingSource, p.OwnerId, p.Scope, p.Status, p.StartsAt, p.EndsAt, p.MaxRedemptions,
        p.PerAccountLimit, p.MinBillableDays, p.Vehicles.Select(v => v.VehicleId).Order().ToArray());

    public async Task<PromotionDefinitionSnapshot?> FindByCodeAsync(string normalizedCode, CancellationToken ct)
    {
        var p = await ReadQuery.SingleOrDefaultAsync(x => x.NormalizedCode == normalizedCode, ct);
        return p is null ? null : Snapshot(p);
    }

    public async Task<PromotionDefinitionSnapshot?> FindByIdAsync(Guid promotionId, CancellationToken ct)
    {
        var p = await ReadQuery.SingleOrDefaultAsync(x => x.Id == promotionId, ct);
        return p is null ? null : Snapshot(p);
    }

    public async Task<IReadOnlyList<PromotionDefinitionSnapshot>> ListForVehicleAsync(Guid vehicleId, CancellationToken ct)
    {
        var vehicle = await Require<IVehicleBookingReader>().GetVehicleBookingInfoAsync(vehicleId, ct);
        var now = clock.UtcNow;
        var rows = await ReadQuery.Where(p => p.Status == PromotionStatus.Active && p.StartsAt <= now && p.EndsAt > now &&
            (p.OwnerId == null || p.OwnerId == vehicle.OwnerId) &&
            (p.Scope == PromotionScope.AllPlatform || p.Scope == PromotionScope.AllOwnerVehicles || p.Vehicles.Any(v => v.VehicleId == vehicleId))).ToListAsync(ct);
        return rows.Select(Snapshot).ToArray();
    }

    private IQueryable<PromotionDefinition> Visible(Guid actor, bool admin) => ReadQuery.Where(p => admin || p.OwnerId == actor);
    private static BookingRequestException Missing() => new("PROMOTION_NOT_FOUND", 404);
    private async Task<PromotionDefinition> Load(Guid id, Guid actor, bool admin, CancellationToken ct)
    {
        var p = await db.Set<PromotionDefinition>().Include(x => x.Vehicles).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (p is null || !admin && p.OwnerId != actor) throw Missing();
        return p;
    }

    private async Task<PromotionDefinitionDto> Dto(PromotionDefinition p, CancellationToken ct)
    {
        var counts = await db.Set<PromotionRedemption>().Where(x => x.PromotionId == p.Id && x.RedemptionStatus != RedemptionStatus.Released)
            .GroupBy(x => x.RedemptionStatus).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(ct);
        int reserved = counts.Where(x => x.Status == RedemptionStatus.Reserved).Sum(x => x.Count);
        int consumed = counts.Where(x => x.Status == RedemptionStatus.Consumed).Sum(x => x.Count);
        return new(p.Id, p.CreatorId, p.OwnerId, p.Code, p.Name, p.Description, p.DiscountAmount, p.FundingSource, p.Scope,
            p.Vehicles.Select(v => v.VehicleId).Order().ToArray(), p.StartsAt, p.EndsAt, p.Status,
            PromotionDefinitionPolicy.Effective(p.Status, p.StartsAt, p.EndsAt, clock.UtcNow), p.MaxRedemptions, p.PerAccountLimit,
            p.MinBillableDays, reserved, consumed, p.MaxRedemptions - reserved - consumed, p.MaximumFundingExposure,
            p.PromotionVersion, Convert.ToBase64String(p.Version));
    }

    public async Task<PromotionDefinitionDto> Detail(Guid id, Guid actor, bool admin, CancellationToken ct) =>
        await Dto(await Visible(actor, admin).SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw Missing(), ct);

    public async Task<PagedDto<PromotionDefinitionDto>> List(Guid actor, bool admin, string? q, string? status, string? scope,
        string? funding, Guid? ownerId, int page, int pageSize, CancellationToken ct)
    {
        if (page is < 1 or > 1000000 || pageSize is < 1 or > 50 || q?.Length > 100 || !admin && (funding is not null || ownerId.HasValue))
            throw new BookingRequestException("INVALID_PROMOTION_FILTER", 400);
        var query = Visible(actor, admin);
        if (!string.IsNullOrWhiteSpace(q)) { var text = q.Trim(); query = query.Where(p => p.Code.Contains(text) || p.Name.Contains(text)); }
        try
        {
            if (!string.IsNullOrEmpty(status))
            {
                var s = WireEnum<PromotionEffectiveStatus>.Parse(status); var now = clock.UtcNow;
                if (s == PromotionEffectiveStatus.Expired) query = query.Where(p => p.Status == PromotionStatus.Active && p.EndsAt <= now);
                else if (s == PromotionEffectiveStatus.Scheduled) query = query.Where(p => p.Status == PromotionStatus.Active && p.StartsAt > now);
                else if (s == PromotionEffectiveStatus.Active) query = query.Where(p => p.Status == PromotionStatus.Active && p.StartsAt <= now && p.EndsAt > now);
                else { var stored = WireEnum<PromotionStatus>.Parse(status); query = query.Where(p => p.Status == stored); }
            }
            if (!string.IsNullOrEmpty(scope)) { var s = WireEnum<PromotionScope>.Parse(scope); query = query.Where(p => p.Scope == s); }
            if (!string.IsNullOrEmpty(funding)) { var f = WireEnum<FundingSource>.Parse(funding); query = query.Where(p => p.FundingSource == f); }
        }
        catch (ArgumentException) { throw new BookingRequestException("INVALID_PROMOTION_FILTER", 400); }
        if (ownerId.HasValue) query = query.Where(p => p.OwnerId == ownerId);
        var count = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        var result = new List<PromotionDefinitionDto>();
        foreach (var p in rows) result.Add(await Dto(p, ct));
        return new(result, page, pageSize, count, (int)Math.Ceiling(count / (double)pageSize));
    }

    private async Task CheckOwner(Guid actor, bool admin, CancellationToken ct)
    {
        if (!admin && !(await Require<IAccountEligibilityService>().GetOwnerEligibilityAsync(actor, ct)).IsEligible)
            throw new BookingRequestException("OWNER_NOT_ELIGIBLE", 403);
    }

    // Account lock must already be held. Acquire physical vehicle locks in canonical order, then recheck ownership.
    private async Task CheckVehicles(Guid actor, bool admin, IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        if (ids.Count == 0) return;
        var reader = Require<IVehicleBookingReader>();
        var candidates = new List<VehicleBookingInfoDto>();
        foreach (var id in ids.OrderBy(x => x.ToString("D"), StringComparer.Ordinal))
        {
            var v = await reader.GetVehicleBookingInfoAsync(id, ct);
            if (v.VehicleId != id || v.VehicleIdentityId == Guid.Empty) throw new BookingRequestException("PROMOTION_VEHICLE_SCOPE_INVALID", 409);
            candidates.Add(v);
        }
        foreach (var id in candidates.Select(v => v.VehicleIdentityId).Distinct().OrderBy(x => x.ToString("D"), StringComparer.Ordinal))
            await locks.AcquireAsync($"vehicle:{id:D}", ct);
        for (int i = 0; i < candidates.Count; i++)
        {
            var old = candidates[i]; var current = await reader.GetVehicleBookingInfoAsync(old.VehicleId, ct);
            if (!ids.Contains(old.VehicleId) || old.VehicleIdentityId == Guid.Empty || current.VehicleId != old.VehicleId || current.VehicleIdentityId != old.VehicleIdentityId ||
                current.OwnerId != old.OwnerId || !admin && current.OwnerId != actor)
                throw new BookingRequestException("PROMOTION_VEHICLE_SCOPE_INVALID", 409);
        }
    }

    private void Configure(PromotionDefinition p, PromotionUpsertRequest r, DateTimeOffset now)
    {
        p.Name = r.Name.Trim(); p.Description = string.IsNullOrWhiteSpace(r.Description) ? null : r.Description.Trim();
        p.DiscountAmount = r.DiscountAmount; p.Scope = r.Scope; p.StartsAt = r.StartsAt.ToUniversalTime(); p.EndsAt = r.EndsAt.ToUniversalTime();
        p.MaxRedemptions = r.MaxRedemptions; p.PerAccountLimit = r.PerAccountLimit; p.MinBillableDays = r.MinBillableDays;
        p.MaximumFundingExposure = PromotionDefinitionPolicy.Exposure(r.DiscountAmount, r.MaxRedemptions); p.UpdatedAt = now;
        foreach (var existing in p.Vehicles.Where(v => !r.VehicleIds.Contains(v.VehicleId)).ToList())
        {
            p.Vehicles.Remove(existing);
            db.Remove(existing);
        }
        foreach (var id in r.VehicleIds.Where(id => p.Vehicles.All(v => v.VehicleId != id))) p.Vehicles.Add(new() { PromotionId = p.Id, VehicleId = id });
    }

    private void Audit(Guid actor, PromotionDefinition p, string action, string? reason = null, object? before = null)
    {
        db.AuditLogs.Add(new() { ActorId = actor, Module = "Promotion", Action = action, EntityType = "Promotion", EntityId = p.Id,
            ReasonCode = action, MetadataJson = JsonSerializer.Serialize(new { reason, before, after = Snapshot(p), p.MaximumFundingExposure }),
            OccurredAt = clock.UtcNow, RecordedAt = clock.UtcNow });
    }

    public async Task<PromotionDefinitionDto> Create(Guid actor, bool admin, PromotionUpsertRequest r, string? rawKey, CancellationToken ct)
    {
        PromotionDefinitionPolicy.Validate(r, admin);
        var code = RedemptionPolicy.Normalize(r.Code) ?? throw new BookingRequestException("INVALID_PROMOTION_CODE", 400);
        var key = BookingRequestPolicy.NormalizeKey(rawKey);
        var hash = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { admin, request = r with { Code = code, VehicleIds = r.VehicleIds.Order().ToArray() } }));
        Guid id;
        try
        {
            id = await uow.ExecuteAsync(async token =>
            {
                await locks.AcquireAsync($"account:{actor:D}", token);
                var replay = await db.IdempotencyKeys.AsNoTracking().SingleOrDefaultAsync(x => x.AccountId == actor && x.Operation == CreateOperation && x.Key == key, token);
                if (replay is not null)
                {
                    if (!CryptographicOperations.FixedTimeEquals(replay.RequestHash, hash)) throw new BookingRequestException("IDEMPOTENCY_KEY_REUSED", 409);
                    return replay.ResourceId ?? throw new BookingRequestException("REQUEST_IN_PROGRESS", 409);
                }
                await CheckOwner(actor, admin, token);
                await CheckVehicles(actor, admin, r.VehicleIds, token);
                if (await db.Set<PromotionDefinition>().AnyAsync(x => x.NormalizedCode == code, token)) throw new BookingRequestException("PROMOTION_CODE_EXISTS", 409);
                var now = clock.UtcNow;
                var p = new PromotionDefinition { CreatorId = actor, OwnerId = admin ? null : actor, Code = code, NormalizedCode = code,
                    FundingSource = admin ? FundingSource.Admin : FundingSource.Owner, CreatedAt = now };
                Configure(p, r, now); db.Add(p); Audit(actor, p, "CREATE_PROMOTION");
                db.IdempotencyKeys.Add(new() { AccountId = actor, Operation = CreateOperation, Key = key, RequestHash = hash,
                    ResourceId = p.Id, ResultStatus = 201, CreatedAt = now, ExpiresAt = now.AddDays(7) });
                return p.Id;
            }, ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        { throw new BookingRequestException("PROMOTION_CODE_EXISTS", 409); }
        return await Detail(id, actor, admin, ct);
    }

    public async Task<PromotionDefinitionDto> Update(Guid id, Guid actor, bool admin, PromotionUpsertRequest r, CancellationToken ct)
    {
        PromotionDefinitionPolicy.Validate(r, admin);
        await uow.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"account:{actor:D}", token);
            await CheckOwner(actor, admin, token);
            await CheckVehicles(actor, admin, r.VehicleIds, token);
            await locks.AcquireAsync($"promotion:{id:D}", token);
            var p = await Load(id, actor, admin, token);
            if (!PromotionDefinitionPolicy.CanEdit(admin, actor, p.FundingSource, p.OwnerId)) throw new BookingRequestException("PROMOTION_EDIT_FORBIDDEN", 403);
            if (p.Status is not (PromotionStatus.Draft or PromotionStatus.Active or PromotionStatus.Inactive)) throw new BookingRequestException("PROMOTION_EDIT_FORBIDDEN", 409);
            if (r.Version != Convert.ToBase64String(p.Version)) throw new BookingRequestException("VERSION_CONFLICT", 409);
            if (r.Code is not null && RedemptionPolicy.Normalize(r.Code) != p.NormalizedCode) throw new BookingRequestException("PROMOTION_CODE_IMMUTABLE", 409);
            var used = db.Set<PromotionRedemption>().Where(x => x.PromotionId == id && x.RedemptionStatus != RedemptionStatus.Released);
            var counts = await used.GroupBy(x => x.RenterId).Select(g => g.Count()).ToListAsync(token);
            if (!PromotionDefinitionPolicy.QuotaAllows(r.MaxRedemptions, r.PerAccountLimit, counts.Sum(), counts.DefaultIfEmpty(0).Max()))
                throw new BookingRequestException("PROMOTION_QUOTA_BELOW_USAGE", 409);
            var before = Snapshot(p); Configure(p, r, clock.UtcNow); p.PromotionVersion = checked(p.PromotionVersion + 1);
            Audit(actor, p, "UPDATE_PROMOTION", before: before); return true;
        }, ct);
        return await Detail(id, actor, admin, ct);
    }

    public async Task<PromotionDefinitionDto> ChangeStatus(Guid id, Guid actor, bool admin, PromotionAction action, string? reason, CancellationToken ct)
    {
        bool moderation = action is PromotionAction.Suspend or PromotionAction.Reinstate;
        if (moderation && (!admin || string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000))
            throw new BookingRequestException("INVALID_PROMOTION_MODERATION", admin ? 400 : 403);
        await uow.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync($"account:{actor:D}", token);
            if (action == PromotionAction.Activate) await CheckOwner(actor, admin, token);
            // Get scope before acquiring physical vehicle locks. Recheck version after promotion lock.
            var candidate = await Visible(actor, admin).SingleOrDefaultAsync(x => x.Id == id, token) ?? throw Missing();
            if (!moderation && !PromotionDefinitionPolicy.CanEdit(admin, actor, candidate.FundingSource, candidate.OwnerId))
                throw new BookingRequestException("PROMOTION_EDIT_FORBIDDEN", 403);
            if (action is PromotionAction.Activate or PromotionAction.Reinstate)
                await CheckVehicles(candidate.OwnerId ?? actor, candidate.OwnerId is null, candidate.Vehicles.Select(v => v.VehicleId).ToArray(), token);
            await locks.AcquireAsync($"promotion:{id:D}", token);
            var p = await Load(id, actor, admin, token);
            if (!candidate.Version.SequenceEqual(p.Version)) throw new BookingRequestException("VERSION_CONFLICT", 409);
            var next = PromotionDefinitionPolicy.Next(p.Status, p.PriorStatus, action, p.EndsAt, clock.UtcNow);
            if (next == p.Status) return true;
            var before = Snapshot(p);
            p.PriorStatus = next == PromotionStatus.Suspended ? p.Status : null;
            p.Status = next; p.UpdatedAt = clock.UtcNow; p.PromotionVersion = checked(p.PromotionVersion + 1);
            if (next == PromotionStatus.Deleted) p.DeletedAt = p.UpdatedAt;
            Audit(actor, p, $"PROMOTION_{action.ToString().ToUpperInvariant()}", reason?.Trim(), before); return true;
        }, ct);
        return await Detail(id, actor, admin, ct);
    }
}
