using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Vehicle.Application;

public sealed class VehicleDocumentWorker(IServiceScopeFactory scopes,IConfiguration configuration,ILogger<VehicleDocumentWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("Vehicle:EnableDocumentWorker")) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Scan(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception e) { logger.LogError(e,"Vehicle document scan failed"); }
            await Task.Delay(TimeSpan.FromHours(1),stoppingToken);
        }
    }
    private async Task Scan(CancellationToken ct)
    {
        Guid[] ids;
        using (var scope=scopes.CreateScope())
        {
            var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var date=VehiclePolicy.LocalDate(scope.ServiceProvider.GetRequiredService<IClock>().UtcNow);
            ids=await (from d in db.Set<VehicleDocument>().AsNoTracking()
                       join v in db.Set<VehicleListing>().AsNoTracking() on d.VehicleId equals v.Id
                       where v.DeletedAt==null && d.IsCurrent && d.DocumentStatus==DocumentStatus.Approved && d.ExpiresOn!=null && d.ExpiresOn<=date.AddDays(30)
                       select d.Id).ToArrayAsync(ct);
        }
        foreach(var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            try { await Process(id,ct); }
            catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}
            catch(Exception e){logger.LogError(e,"Vehicle document processing failed for {DocumentId}",id);}
        }
    }
    public static int? ReminderDays(DateOnly expiry,DateOnly today)
    {
        var days=expiry.DayNumber-today.DayNumber;
        return days<0 ? null : days<=7 ? 7 : days<=30 ? 30 : null;
    }
    private async Task Process(Guid id,CancellationToken ct)
    {
        using var scope=scopes.CreateScope();var sp=scope.ServiceProvider;
        var db=sp.GetRequiredService<AppDbContext>();var uow=sp.GetRequiredService<IUnitOfWork>();var clock=sp.GetRequiredService<IClock>();
        await uow.ExecuteAsync(async token=>{
            var candidate = await (
                from document in db.Set<VehicleDocument>().AsNoTracking()
                join vehicle in db.Set<VehicleListing>().AsNoTracking()
                    on document.VehicleId equals vehicle.Id
                where document.Id == id
                select new
                {
                    vehicle.OwnerId,
                    vehicle.VehicleIdentityId,
                    vehicle.Id
                }
            ).SingleOrDefaultAsync(token);
            if(candidate==null)return false;
            await sp.GetRequiredService<ISharedLock>().AcquireAsync($"account:{candidate.OwnerId:D}",token);
            await sp.GetRequiredService<IVehicleScheduleLock>().AcquireAsync(candidate.VehicleIdentityId,token);
            var v=await db.Set<VehicleListing>().SingleAsync(x=>x.Id==candidate.Id,token);
            var d=await db.Set<VehicleDocument>().SingleAsync(x=>x.Id==id,token);
            if(v.DeletedAt!=null||v.VehicleIdentityId!=candidate.VehicleIdentityId||v.OwnerId!=candidate.OwnerId||!d.IsCurrent||d.DocumentStatus!=DocumentStatus.Approved||d.ExpiresOn==null)return false;
            var now=clock.UtcNow;var date=VehiclePolicy.LocalDate(now);var expired=d.ExpiresOn.Value<date;var days=ReminderDays(d.ExpiresOn.Value,date);
            if(!expired&&days==null)return false;
            var key=expired?"VEHICLE_DOCUMENT_EXPIRED":$"VEHICLE_DOCUMENT_EXPIRY_{days}";
            var eventId=new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"{d.Id:D}:{key}"))[..16]);
            if(expired){
                d.DocumentStatus=DocumentStatus.Expired;
                if(VehiclePolicy.RequiredDocuments(v.InspectionRequired).Contains(d.DocumentType)){
                    db.OutboxMessages.Add(new OutboxMessage{EventType="VEHICLE_ELIGIBILITY_CHANGED",AggregateId=v.Id,SchemaVersion=1,
                        PayloadJson=JsonSerializer.Serialize(new{vehicleId=v.Id,ownerId=v.OwnerId,reasonCode="VEHICLE_DOCUMENT_EXPIRED",isEligible=false,effectiveAt=now}),OccurredAt=now,NextAttemptAt=now});
                    db.Add(new VehicleListingHistory{VehicleId=v.Id,ApprovalStatus=v.ApprovalStatus,ListingStatus=v.ListingStatus,IsDocumentEligible=false,ReasonCode=key,EffectiveAt=now,RecordedAt=now});
                }
            }
            if(!await db.Notifications.AnyAsync(n=>n.RecipientId==v.OwnerId&&n.EventId==eventId&&n.NotificationType==key,token))
                db.Notifications.Add(new Notification{RecipientId=v.OwnerId,EventId=eventId,NotificationType=key,Title=expired?"Giấy tờ xe đã hết hạn":"Giấy tờ xe sắp hết hạn",Message=$"{WireEnum<VehicleDocumentType>.Format(d.DocumentType)}: {d.ExpiresOn:dd/MM/yyyy}",EntityType="VEHICLE",EntityId=v.Id,CreatedAt=now});
            return true;
        },ct);
    }
}
