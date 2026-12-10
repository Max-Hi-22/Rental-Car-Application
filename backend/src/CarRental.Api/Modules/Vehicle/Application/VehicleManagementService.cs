using System.Text.Json;
using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Vehicle.Application;

public sealed record VehicleImageDto(Guid ImageId, Guid FileId, bool IsPrimary, int SortOrder, string Url, string Version);
public sealed record OwnerVehicleDto(Guid VehicleId, Guid VehicleIdentityId, Guid OwnerId, VehicleUpsertRequest Information,
    ApprovalStatus ApprovalStatus, ListingStatus ListingStatus, string? ApprovalReason, int PriceVersion,
    IReadOnlyList<VehicleImageDto> Images, IReadOnlyList<VehicleDocumentDto> Documents, string Version, IReadOnlyList<string> SubmissionIssues);
public sealed record VehicleDetailDto(VehicleSummaryDto Summary, FuelType FuelType, string Description, IReadOnlyList<VehicleImageDto> Images, string OwnerDisplayName);
public sealed record VehiclePeriodRequest(DateTimeOffset StartAt, DateTimeOffset EndAt, string? Reason, string? Version);
public sealed record VehicleDocumentDecision(Guid DocumentId, string Version, string Decision, string? Reason);
public sealed record VehicleReviewRequest(string Decision, string? Reason, IReadOnlyList<VehicleDocumentDecision> DocumentDecisions,
    string? InspectionExemptionReason, Guid? ExistingVehicleIdentityId, string Version);
public sealed record VehicleAvailabilityDto(bool IsAvailable, string? ReasonCode, DateTimeOffset? BlockedUntilAt, IReadOnlyList<OccupancyIntervalDto> Intervals);
public sealed record VehicleSearch(string? Q, string? ProvinceCode, string? DistrictName, VehicleType? VehicleType, string? Brand, int? Seats,
    TransmissionType? TransmissionType, long? MinHourlyRate, long? MaxHourlyRate, long? MinDailyRate, long? MaxDailyRate,
    decimal? MinRating, DateTimeOffset? ScheduledStartAt, DateTimeOffset? ScheduledEndAt, string? SortBy, int Page = 1, int PageSize = 20);

public sealed class VehicleManagementService(AppDbContext db, IUnitOfWork uow, ISharedLock locks, IVehicleScheduleLock scheduleLock,
    VehicleBookingReader reader, IClock clock, IServiceProvider services)
{
    private T Require<T>() where T : class => services.GetService<T>() ?? throw new VehicleException("DEPENDENCY_UNAVAILABLE",503);
    private async Task OwnerEligible(Guid actor, CancellationToken ct)
    {
        if (!(await Require<IAccountEligibilityService>().GetOwnerEligibilityAsync(actor,ct)).IsEligible) throw new VehicleException("OWNER_NOT_ELIGIBLE",403);
    }
    private async Task<VehicleListing> LockVehicle(Guid id, Guid actor, bool admin, CancellationToken ct)
    {
        var initial = await reader.Find(id,ct);
        if (!admin && initial.OwnerId != actor) throw new VehicleException("VEHICLE_NOT_FOUND",404);
        // Canonical order: account(s) before physical vehicle; no other module owns this transaction.
        await locks.AcquireAsync($"account:{initial.OwnerId:D}",ct);
        await scheduleLock.AcquireAsync(initial.VehicleIdentityId,ct);
        var v = await db.Set<VehicleListing>().SingleAsync(x => x.Id == id,ct);
        if (v.VehicleIdentityId != initial.VehicleIdentityId || v.OwnerId != initial.OwnerId || v.DeletedAt != null) throw new VehicleException("VEHICLE_NOT_FOUND",404);
        if (!admin) await OwnerEligible(actor,ct);
        return v;
    }
    private async Task NoObligations(VehicleListing v, CancellationToken ct)
    {
        if (await Require<IBookingOccupancyReader>().HasOpenObligationsAsync(v.Id,ct)) throw new VehicleException("VEHICLE_HAS_OPEN_OBLIGATIONS");
        var intervals = await Require<IBookingOccupancyReader>().GetBlockingIntervalsAsync(v.Id,clock.UtcNow,clock.UtcNow.AddDays(1),ct);
        if (intervals.Any(x => x.Kind != "BLOCKED")) throw new VehicleException("VEHICLE_HAS_OPEN_OBLIGATIONS");
    }
    private async Task<bool> Complete(VehicleListing v, bool approved, CancellationToken ct)
    {
        var images = await db.Set<VehicleImage>().Where(x => x.VehicleId == v.Id && x.DeletedAt == null).ToListAsync(ct);
        return VehiclePolicy.ReviewIssues(images.Count, images.Count(x => x.IsPrimary), v.InspectionRequired,
            await reader.Documents(v.Id,ct), clock.UtcNow, approved).Length == 0;
    }
    private void History(VehicleListing v, Guid actor, string code, bool documentsValid = false)
    {
        var now = clock.UtcNow;
        db.Add(new VehicleListingHistory { VehicleId=v.Id, ApprovalStatus=v.ApprovalStatus, ListingStatus=v.ListingStatus,
            IsDocumentEligible=documentsValid, ReasonCode=code, ActorId=actor, EffectiveAt=now, RecordedAt=now });
        db.AuditLogs.Add(new AuditLog { ActorId=actor, Module="VEHICLE", Action=code, EntityType="VEHICLE", EntityId=v.Id,
            ReasonCode=code, OccurredAt=now, RecordedAt=now });
    }
    private void EligibilityEvent(VehicleListing v, string reason, bool eligible)
    {
        var now=clock.UtcNow;
        db.OutboxMessages.Add(new OutboxMessage { EventType="VEHICLE_ELIGIBILITY_CHANGED", AggregateId=v.Id, SchemaVersion=1,
            PayloadJson=JsonSerializer.Serialize(new { vehicleId=v.Id,ownerId=v.OwnerId,reasonCode=reason,isEligible=eligible,effectiveAt=now }),
            OccurredAt=now,NextAttemptAt=now });
    }
    private static void Apply(VehicleListing v, VehicleUpsertRequest r)
    {
        v.LicensePlate=r.LicensePlate.Trim(); v.NormalizedLicensePlate=VehiclePolicy.NormalizePlate(r.LicensePlate);
        v.Brand=r.Brand.Trim();v.Model=r.Model.Trim();v.ManufactureYear=r.ManufactureYear;v.VehicleType=r.VehicleType;
        v.TransmissionType=r.TransmissionType;v.FuelType=r.FuelType;v.SeatingCapacity=r.SeatingCapacity;
        v.HourlyRate=r.HourlyRate;v.DailyRate=r.DailyRate;v.ProvinceCode=r.ProvinceCode.Trim();v.DistrictName=r.DistrictName.Trim();
        v.PickupAddress=r.PickupAddress.Trim();v.Description=r.Description.Trim();v.InspectionRequired=r.InspectionRequired;
    }
    public async Task<OwnerVehicleDto> Create(Guid actor, VehicleUpsertRequest r, CancellationToken ct)
    {
        VehiclePolicy.Validate(r,clock.UtcNow.Year);
        var id = await uow.ExecuteAsync(async token => {
            await locks.AcquireAsync($"account:{actor:D}",token);
            await OwnerEligible(actor,token);
            var plate=VehiclePolicy.NormalizePlate(r.LicensePlate);
            // Historical plates cannot be relisted automatically; Admin identity resolution is required.
            if (await db.Set<VehicleListing>().AnyAsync(x => x.NormalizedLicensePlate == plate,token)) throw new VehicleException("PLATE_ALREADY_REGISTERED");
            var identity=new VehicleIdentity { CreatedAt=clock.UtcNow };
            var v=new VehicleListing { VehicleIdentityId=identity.Id,OwnerId=actor,CreatedAt=clock.UtcNow };
            Apply(v,r);db.Add(identity);db.Add(v);
            db.Add(new VehicleOwnershipHistory { VehicleIdentityId=identity.Id,VehicleId=v.Id,OwnerId=actor,StartAt=clock.UtcNow,RecordedAt=clock.UtcNow });
            History(v,actor,"VEHICLE_CREATED");return v.Id;
        },ct);
        return await Detail(id,actor,false,ct);
    }
    public async Task<OwnerVehicleDto> Update(Guid id, Guid actor, VehicleUpsertRequest r, CancellationToken ct)
    {
        VehiclePolicy.Validate(r,clock.UtcNow.Year);
        await uow.ExecuteAsync(async token => {
            var v=await LockVehicle(id,actor,false,token);VehiclePolicy.RequireVersion(v.Version,r.Version);
            if (v.ListingStatus==ListingStatus.Suspended || v.ApprovalStatus==ApprovalStatus.Pending) throw new VehicleException("VEHICLE_EDIT_BLOCKED");
            var critical=VehiclePolicy.CriticalChanged(v,r);
            if (critical)
            {
                await NoObligations(v, token);

                var normalizedPlate = VehiclePolicy.NormalizePlate(r.LicensePlate);

                if (normalizedPlate != v.NormalizedLicensePlate)
                {
                    var plateExists = await db.Set<VehicleListing>()
                        .AnyAsync(x => x.Id != id
                            && x.NormalizedLicensePlate == normalizedPlate, token);

                    if (plateExists)
                        throw new VehicleException("PLATE_ALREADY_REGISTERED");
                }

                // Critical changes require Admin reapproval.
                // Preserve the existing physical vehicle identity.
                v.ApprovalStatus = ApprovalStatus.Draft;
                v.ListingStatus = ListingStatus.Hidden;
                v.ApprovalReason = null;

                EligibilityEvent(v, "VEHICLE_CRITICAL_CHANGE", false);
            }
            if(v.HourlyRate!=r.HourlyRate||v.DailyRate!=r.DailyRate)v.PriceVersion=checked(v.PriceVersion+1);
            Apply(v,r);History(v,actor,"VEHICLE_UPDATED");return true;
        },ct);
        return await Detail(id,actor,false,ct);
    }
    public async Task<OwnerVehicleDto> Change(Guid id, Guid actor, bool admin, string action, string? reason, bool publish, CancellationToken ct)
    {
        await uow.ExecuteAsync(async token => {
            var v=await LockVehicle(id,actor,admin,token);
            if (admin && (string.IsNullOrWhiteSpace(reason)||reason.Length>1000)) throw new VehicleException("REASON_REQUIRED",400);
            switch(action) {
                case "submit-review" when !admin && v.ListingStatus!=ListingStatus.Suspended && v.ApprovalStatus is ApprovalStatus.Draft or ApprovalStatus.Rejected:
                    if(!await Complete(v,false,token))throw new VehicleException("VEHICLE_INCOMPLETE");
                    v.ApprovalStatus=ApprovalStatus.Pending;v.PublishOnApproval=publish;v.ApprovalReason=null;break;
                case "hide" when !admin && v.ListingStatus==ListingStatus.Active:
                    v.ListingStatus=ListingStatus.Hidden;break;
                case "restore" when !admin && v.ListingStatus==ListingStatus.Hidden && v.ApprovalStatus==ApprovalStatus.Approved:
                    if(!await Complete(v,true,token))throw new VehicleException("VEHICLE_INCOMPLETE");v.ListingStatus=ListingStatus.Active;break;
                case "delete" when !admin && v.ListingStatus!=ListingStatus.Suspended:
                    await NoObligations(v,token);v.ListingStatus=ListingStatus.Deleted;v.DeletedAt=clock.UtcNow;
                    var ownership=await db.Set<VehicleOwnershipHistory>().SingleAsync(x=>x.VehicleId==id && x.EndAt==null,token);ownership.EndAt=clock.UtcNow;break;
                case "suspend" when admin && v.ListingStatus is ListingStatus.Active or ListingStatus.Hidden:
                    v.PriorListingStatus=v.ListingStatus;v.ListingStatus=ListingStatus.Suspended;v.ApprovalReason=reason;break;
                case "reinstate" when admin && v.ListingStatus==ListingStatus.Suspended:
                    var owner=await Require<IAccountEligibilityService>().GetOwnerEligibilityAsync(v.OwnerId,token);
                    v.ListingStatus=v.PriorListingStatus==ListingStatus.Active && v.ApprovalStatus==ApprovalStatus.Approved && owner.IsEligible && await Complete(v,true,token)
                        ? ListingStatus.Active : ListingStatus.Hidden;v.PriorListingStatus=null;v.ApprovalReason=reason;break;
                default:throw new VehicleException("INVALID_VEHICLE_TRANSITION");
            }
            var documentsValid=VehiclePolicy.DocumentsValid(v.InspectionRequired,await reader.Documents(v.Id,token),clock.UtcNow);
            History(v,actor,action.ToUpperInvariant().Replace('-','_'),documentsValid);
            EligibilityEvent(v,action.ToUpperInvariant().Replace('-','_'),v.ListingStatus==ListingStatus.Active&&v.ApprovalStatus==ApprovalStatus.Approved&&documentsValid);
            return true;
        },ct);
        return await Detail(id,actor,admin,ct);
    }
    public async Task<OwnerVehicleDto> Review(Guid id, Guid actor, VehicleReviewRequest r, CancellationToken ct)
    {
        if (r.Decision is not ("APPROVE" or "REJECT") || r.DocumentDecisions is null)throw new VehicleException("VALIDATION_ERROR",400);
        if(r.ExistingVehicleIdentityId!=null)throw new VehicleException("IDENTITY_REVIEW_NOT_IMPLEMENTED",409);
        await uow.ExecuteAsync(async token=>{
            var v=await LockVehicle(id,actor,true,token);VehiclePolicy.RequireVersion(v.Version,r.Version);
            if(v.ApprovalStatus!=ApprovalStatus.Pending || v.ListingStatus==ListingStatus.Suspended)throw new VehicleException("INVALID_VEHICLE_TRANSITION");
            var docs=await db.Set<VehicleDocument>().Where(x=>x.VehicleId==id&&x.IsCurrent).ToListAsync(token);
            if(r.DocumentDecisions.Select(x=>x.DocumentId).Distinct().Count()!=r.DocumentDecisions.Count)throw new VehicleException("VALIDATION_ERROR",400);
            foreach(var decision in r.DocumentDecisions) {
                var d=docs.SingleOrDefault(x=>x.Id==decision.DocumentId)??throw new VehicleException("DOCUMENT_NOT_FOUND",404);
                VehiclePolicy.RequireVersion(d.Version,decision.Version);
                if(decision.Decision is not ("APPROVE" or "REJECT")||decision.Reason?.Length>1000||decision.Decision=="REJECT"&&string.IsNullOrWhiteSpace(decision.Reason))throw new VehicleException("VALIDATION_ERROR",400);
                d.DocumentStatus=decision.Decision=="APPROVE"?DocumentStatus.Approved:DocumentStatus.Rejected;
                d.ReviewedById=actor;d.ReviewedAt=clock.UtcNow;d.RejectionReason=decision.Decision=="REJECT"?decision.Reason:null;
            }
            if(r.Decision=="APPROVE") {
                if(!v.InspectionRequired && (string.IsNullOrWhiteSpace(r.InspectionExemptionReason)||r.InspectionExemptionReason.Length>1000))throw new VehicleException("INSPECTION_EXEMPTION_REASON_REQUIRED",400);
                await OwnerEligible(v.OwnerId,token);
                // Flush document decisions inside the same transaction before the completeness query.
                await db.SaveChangesAsync(token);
                if(!await Complete(v,true,token))throw new VehicleException("VEHICLE_INCOMPLETE");
                v.ApprovalStatus=ApprovalStatus.Approved;v.ListingStatus=v.PublishOnApproval?ListingStatus.Active:ListingStatus.Hidden;
                v.ApprovalReason=null;
            } else {
                if(string.IsNullOrWhiteSpace(r.Reason)||r.Reason.Length>1000)throw new VehicleException("REASON_REQUIRED",400);
                v.ApprovalStatus=ApprovalStatus.Rejected;v.ListingStatus=ListingStatus.Hidden;v.ApprovalReason=r.Reason;
            }
            History(v,actor,"VEHICLE_REVIEWED",v.ApprovalStatus==ApprovalStatus.Approved);
            db.AuditLogs.Add(new AuditLog{ActorId=actor,Module="VEHICLE",Action="DOCUMENT_REVIEW",EntityType="VEHICLE",EntityId=id,
                MetadataJson=JsonSerializer.Serialize(new{r.Decision,r.Reason,r.InspectionExemptionReason}),OccurredAt=clock.UtcNow,RecordedAt=clock.UtcNow});
            db.Notifications.Add(new Notification{RecipientId=v.OwnerId,EventId=Guid.NewGuid(),NotificationType="VEHICLE_REVIEWED",Title="Kết quả duyệt xe",
                Message=r.Decision=="APPROVE"?"Xe đã được duyệt.":"Xe bị từ chối. Xem lý do trong chi tiết xe.",EntityType="VEHICLE",EntityId=id,CreatedAt=clock.UtcNow});
            EligibilityEvent(v,"VEHICLE_REVIEWED",v.ListingStatus==ListingStatus.Active);return true;
        },ct);
        return await Detail(id,actor,true,ct);
    }
    public async Task<OwnerVehicleDto> Detail(Guid id,Guid actor,bool admin,CancellationToken ct)
    {
        var v=await reader.Find(id,ct);if(!admin&&v.OwnerId!=actor)throw new VehicleException("VEHICLE_NOT_FOUND",404);
        var images=await Images(id,false,ct);var docs=await db.Set<VehicleDocument>().AsNoTracking().Where(x=>x.VehicleId==id).OrderByDescending(x=>x.DocumentVersion).ToListAsync(ct);
        var version=Convert.ToBase64String(v.Version);
        return new(v.Id,v.VehicleIdentityId,v.OwnerId,new(v.LicensePlate,v.Brand,v.Model,v.ManufactureYear,v.VehicleType,v.TransmissionType,v.FuelType,v.SeatingCapacity,v.HourlyRate,v.DailyRate,v.ProvinceCode,v.DistrictName,v.PickupAddress,v.Description,v.InspectionRequired,version),
            v.ApprovalStatus,v.ListingStatus,v.ApprovalReason,v.PriceVersion,images,docs.Select(DocumentDto).ToArray(),version,
            VehiclePolicy.ReviewIssues(images.Count,images.Count(x=>x.IsPrimary),v.InspectionRequired,docs,clock.UtcNow,false));
    }
    internal static VehicleDocumentDto DocumentDto(VehicleDocument d)=>new(d.Id,d.DocumentType,d.DocumentStatus,d.DocumentVersion,d.ExpiresOn,d.RejectionReason,d.UploadedAt,Convert.ToBase64String(d.Version));
    internal async Task<IReadOnlyList<VehicleImageDto>> Images(Guid id,bool publicView,CancellationToken ct) {
        var rows=await db.Set<VehicleImage>().AsNoTracking().Where(x=>x.VehicleId==id&&x.DeletedAt==null).OrderBy(x=>x.SortOrder).ToListAsync(ct);
        return rows.Select(x=>new VehicleImageDto(x.Id,x.FileId,x.IsPrimary,x.SortOrder,publicView?$"/api/v1/files/public/{x.FileId}":$"/api/v1/owner/vehicles/{id}/images/{x.Id}/file",Convert.ToBase64String(x.Version))).ToArray();
    }
    public async Task<PagedDto<OwnerVehicleDto>> List(Guid actor,bool admin,string? q,Guid? ownerId,ApprovalStatus? approval,ListingStatus? listing,int page,int pageSize,CancellationToken ct)
    {
        (page,pageSize)=Page(page,pageSize);
        var query=db.Set<VehicleListing>().AsNoTracking().Where(x=>admin||x.OwnerId==actor);
        if(ownerId!=null&&admin)query=query.Where(x=>x.OwnerId==ownerId);
        if(listing!=null)query=query.Where(x=>x.ListingStatus==listing);else if(!admin)query=query.Where(x=>x.DeletedAt==null);
        if(approval!=null)query=query.Where(x=>x.ApprovalStatus==approval);
        if(!string.IsNullOrWhiteSpace(q)){var key=q.Trim();query=query.Where(x=>x.Brand.Contains(key)||x.Model.Contains(key)||x.LicensePlate.Contains(key));}
        var count=await query.CountAsync(ct);var ids=await query.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).Select(x=>x.Id).ToListAsync(ct);
        var result=new List<OwnerVehicleDto>();foreach(var id in ids)result.Add(await Detail(id,actor,admin,ct));return new(result,page,pageSize,count,(int)Math.Ceiling(count/(double)pageSize));
    }
    internal static (int,int) Page(int page,int size){if(page<1||page>100000||size<1||size>50)throw new VehicleException("VALIDATION_ERROR",400);return(page,size);}
    public async Task<IReadOnlyList<UnavailablePeriodDto>> Periods(Guid id,Guid actor,DateTimeOffset? from,DateTimeOffset? to,CancellationToken ct)
    {
        var v=await reader.Find(id,ct);if(v.OwnerId!=actor)throw new VehicleException("VEHICLE_NOT_FOUND",404);
        var rows=await db.Set<VehicleUnavailablePeriod>().AsNoTracking().Where(x=>x.VehicleId==id&&x.DeletedAt==null&&(!from.HasValue||x.EndAt>from.Value)&&(!to.HasValue||x.StartAt<to.Value)).OrderBy(x=>x.StartAt).ToListAsync(ct);
        return rows.Select(PeriodDto).ToArray();
    }
    private static UnavailablePeriodDto PeriodDto(VehicleUnavailablePeriod p)=>new(p.Id,p.VehicleId,p.StartAt,p.EndAt,p.Reason,Convert.ToBase64String(p.Version));
    public async Task<UnavailablePeriodDto> SavePeriod(Guid id,Guid actor,Guid? periodId,VehiclePeriodRequest r,CancellationToken ct)
    {
        if(r.StartAt<clock.UtcNow||r.EndAt<=r.StartAt||r.EndAt-r.StartAt>TimeSpan.FromDays(366)||string.IsNullOrWhiteSpace(r.Reason)||r.Reason.Length>500)throw new VehicleException("INVALID_PERIOD",400);
        var pId=await uow.ExecuteAsync(async token=>{
            var v=await LockVehicle(id,actor,false,token);if(v.ListingStatus==ListingStatus.Suspended)throw new VehicleException("VEHICLE_EDIT_BLOCKED");
            var hasOverlappingPeriod = await (
                from period in db.Set<VehicleUnavailablePeriod>()
                join listing in db.Set<VehicleListing>()
                    on period.VehicleId equals listing.Id
                where listing.VehicleIdentityId == v.VehicleIdentityId
                    && period.DeletedAt == null
                    && period.Id != periodId
                    && period.StartAt < r.EndAt
                    && r.StartAt < period.EndAt
                select period.Id
            ).AnyAsync(token);

            if (hasOverlappingPeriod)
                throw new VehicleException("CALENDAR_CONFLICT");
            // Raw blocking intervals already contain reservation buffers. Do not apply the buffer twice.
            var conflicts=await Require<IBookingOccupancyReader>().GetBlockingIntervalsAsync(id,r.StartAt,r.EndAt,token);
            if(conflicts.Any(x=>x.Kind!="BLOCKED"))throw new VehicleException("CALENDAR_CONFLICT");
            var p=periodId==null?new VehicleUnavailablePeriod{VehicleId=id}:await db.Set<VehicleUnavailablePeriod>().SingleOrDefaultAsync(x=>x.Id==periodId&&x.VehicleId==id&&x.DeletedAt==null,token)??throw new VehicleException("PERIOD_NOT_FOUND",404);
            if(periodId==null)db.Add(p);else VehiclePolicy.RequireVersion(p.Version,r.Version);
            p.StartAt=r.StartAt.ToUniversalTime();p.EndAt=r.EndAt.ToUniversalTime();p.Reason=r.Reason.Trim();History(v,actor,"CALENDAR_UPDATED");return p.Id;
        },ct);
        return PeriodDto(await db.Set<VehicleUnavailablePeriod>().AsNoTracking().SingleAsync(x=>x.Id==pId,ct));
    }
    public async Task<UnavailablePeriodDto> DeletePeriod(Guid id,Guid actor,Guid periodId,CancellationToken ct)
    {
        await uow.ExecuteAsync(async token=>{var v=await LockVehicle(id,actor,false,token);
            var p=await db.Set<VehicleUnavailablePeriod>().SingleOrDefaultAsync(x=>x.VehicleId==id&&x.Id==periodId&&x.DeletedAt==null,token)??throw new VehicleException("PERIOD_NOT_FOUND",404);
            p.DeletedAt=clock.UtcNow;History(v,actor,"CALENDAR_DELETED");return true;},ct);
        return PeriodDto(await db.Set<VehicleUnavailablePeriod>().AsNoTracking().SingleAsync(x=>x.Id==periodId,ct));
    }
    // File workflows share this same ownership/identity lock and transaction boundary.
    internal Task<VehicleListing> LockForFiles(Guid id,Guid actor,CancellationToken ct)=>LockVehicle(id,actor,false,ct);
    internal Task RequireNoObligations(VehicleListing v,CancellationToken ct)=>NoObligations(v,ct);
    internal void RecordFileChange(VehicleListing v,Guid actor,string action,bool affectsEligibility){History(v,actor,action);if(affectsEligibility)EligibilityEvent(v,action,false);}
}
