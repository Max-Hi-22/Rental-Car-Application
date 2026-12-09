using System.Security.Cryptography;
using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Vehicle.Application;

public sealed record VehicleImageUpdate(bool IsPrimary,int SortOrder,string Version);
public sealed record VehicleFileDownload(Stream Content,string ContentType,string? DownloadName);

// Module-local storage adapter. No public static directory; all reads pass resource authorization.
public sealed class VehicleFileService(AppDbContext db,IUnitOfWork uow,VehicleManagementService management,
    VehicleBookingReader reader,VehiclePublicService publicService,IClock clock,IHostEnvironment environment,
    IServiceScopeFactory scopes,ILogger<VehicleFileService> logger)
{
    private string DirectoryPath => Path.GetFullPath(Path.Combine(environment.ContentRootPath,"..","..","data","vehicle-files"));

    private string PathFor(string key) => Guid.TryParseExact(key,"N",out var id)
        ? Path.Combine(DirectoryPath,id.ToString("N"))
        : throw new VehicleException("FILE_NOT_FOUND",404);

    public static string? DetectContentType(byte[] bytes,bool imageOnly)
    {
        var s=bytes.AsSpan();

        if(s.Length>=8&&s[..8].SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}))
            return "image/png";

        if(s.Length>=3&&s[0]==255&&s[1]==216&&s[2]==255)
            return "image/jpeg";

        if(s.Length>=12&&s[..4].SequenceEqual("RIFF"u8)&&s.Slice(8,4).SequenceEqual("WEBP"u8))
            return "image/webp";

        if(!imageOnly&&s.Length>=5&&s[..5].SequenceEqual("%PDF-"u8))
            return "application/pdf";

        return null;
    }

    private void TryDeleteFile(string storageKey)
    {
        try
        {
            File.Delete(PathFor(storageKey));
        }
        catch(Exception ex)
        {
            logger.LogWarning(ex,
                "Unable to clean up vehicle file {StorageKey}",
                storageKey);
        }
    }

    private async Task CleanupUncommittedFile(StoredFile stored)
    {
        try
        {
            // Use a fresh DbContext after the original transaction has ended.
            await using var scope=scopes.CreateAsyncScope();

            var cleanupDb=scope.ServiceProvider
                .GetRequiredService<AppDbContext>();

            using var timeout=new CancellationTokenSource(
                TimeSpan.FromSeconds(5));

            var exists=await cleanupDb.Files
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(x=>x.StorageKey==stored.StorageKey,timeout.Token);

            // Never delete a file referenced by a committed database record.
            if(!exists)
                TryDeleteFile(stored.StorageKey);
        }
        catch(Exception ex)
        {
            // Preserve the file if the database state cannot be verified.
            logger.LogWarning(ex,
                "Unable to verify vehicle file {StorageKey}. File retained for later cleanup.",
                stored.StorageKey);
        }
    }

    private async Task<T> CommitStagedFile<T>(
        StoredFile stored,
        Func<CancellationToken,Task<T>> action,
        CancellationToken ct)
    {
        try
        {
            return await uow.ExecuteAsync(action,ct);
        }
        catch
        {
            await CleanupUncommittedFile(stored);
            throw;
        }
    }

    private async Task<StoredFile> Stage(Guid actor,IFormFile file,bool image,CancellationToken ct)
    {
        long max=image?5*1024*1024:10*1024*1024;

        if(file.Length<=0||file.Length>max)
            throw new VehicleException("INVALID_FILE_SIZE",400);

        using var data=new MemoryStream();

        await file.CopyToAsync(data,ct);

        if(data.Length>max)
            throw new VehicleException("INVALID_FILE_SIZE",400);

        var bytes=data.ToArray();

        var type=DetectContentType(bytes,image)
            ??throw new VehicleException("INVALID_FILE_TYPE",400);

        var name=Path.GetFileName(file.FileName.Replace('\\','/'));

        name=new string(name.Where(c=>!char.IsControl(c)).Take(200).ToArray());

        if(string.IsNullOrWhiteSpace(name))
            name="upload";

        var record=new StoredFile
        {
            OwnerAccountId=actor,
            StorageKey=Guid.NewGuid().ToString("N"),
            AccessLevel=image?"PUBLIC":"PRIVATE",
            Category=image?"VEHICLE_IMAGE":"VEHICLE_DOCUMENT",
            ContentType=type,
            SizeBytes=bytes.LongLength,
            Sha256=SHA256.HashData(bytes),
            OriginalName=name,
            CreatedAt=clock.UtcNow
        };

        Directory.CreateDirectory(DirectoryPath);

        var created=false;

        try
        {
            await using var stream=new FileStream(
                PathFor(record.StorageKey),
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                81920,
                useAsync:true);

            created=true;

            await stream.WriteAsync(bytes.AsMemory(),ct);
            await stream.FlushAsync(ct);
        }
        catch
        {
            if(created)
                TryDeleteFile(record.StorageKey);

            throw;
        }

        return record;
    }

    private static void Editable(VehicleListing v)
    {
        if(v.ListingStatus==ListingStatus.Suspended||
            v.ApprovalStatus==ApprovalStatus.Pending)
            throw new VehicleException("VEHICLE_EDIT_BLOCKED");
    }

    public async Task<VehicleImageDto> UploadImage(
        Guid id,Guid actor,IFormFile file,bool primary,CancellationToken ct)
    {
        var candidate=await reader.Find(id,ct);

        if(candidate.OwnerId!=actor||candidate.DeletedAt!=null)
            throw new VehicleException("VEHICLE_NOT_FOUND",404);

        Editable(candidate);

        var stored=await Stage(actor,file,true,ct);

        var imageId=await CommitStagedFile(stored,async token=>
        {
            var v=await management.LockForFiles(id,actor,token);

            Editable(v);

            var images=await db.Set<VehicleImage>()
                .Where(x=>x.VehicleId==id&&x.DeletedAt==null)
                .ToListAsync(token);

            if(images.Count>=10)
                throw new VehicleException("IMAGE_LIMIT_REACHED");

            if(primary)
            {
                foreach(var old in images.Where(x=>x.IsPrimary))
                    old.IsPrimary=false;

                await db.SaveChangesAsync(token);
            }

            var img=new VehicleImage
            {
                VehicleId=id,
                FileId=stored.Id,
                IsPrimary=primary||images.Count==0,
                SortOrder=images.Count==0?0:images.Max(x=>x.SortOrder)+1
            };

            db.Add(stored);
            db.Add(img);

            management.RecordFileChange(v,actor,"IMAGE_UPLOADED",false);

            return img.Id;
        },ct);

        return (await management.Images(id,false,ct))
            .Single(x=>x.ImageId==imageId);
    }

    public async Task<VehicleImageDto> UpdateImage(
        Guid id,Guid actor,Guid imageId,VehicleImageUpdate request,CancellationToken ct)
    {
        if(request.SortOrder is <0 or >1000)
            throw new VehicleException("VALIDATION_ERROR",400);

        await uow.ExecuteAsync(async token=>
        {
            var v=await management.LockForFiles(id,actor,token);

            Editable(v);

            var images=await db.Set<VehicleImage>()
                .Where(x=>x.VehicleId==id&&x.DeletedAt==null)
                .ToListAsync(token);

            var img=images.SingleOrDefault(x=>x.Id==imageId)
                ??throw new VehicleException("IMAGE_NOT_FOUND",404);

            VehiclePolicy.RequireVersion(img.Version,request.Version);

            if(!request.IsPrimary&&img.IsPrimary)
                throw new VehicleException("PRIMARY_IMAGE_REQUIRED");

            if(request.IsPrimary&&!img.IsPrimary)
            {
                foreach(var old in images.Where(x=>x.IsPrimary))
                    old.IsPrimary=false;

                await db.SaveChangesAsync(token);

                img.IsPrimary=true;
            }

            img.SortOrder=request.SortOrder;

            management.RecordFileChange(v,actor,"IMAGE_UPDATED",false);

            return true;
        },ct);

        return (await management.Images(id,false,ct))
            .Single(x=>x.ImageId==imageId);
    }

    public Task<bool> DeleteImage(
        Guid id,Guid actor,Guid imageId,CancellationToken ct)
        =>uow.ExecuteAsync(async token=>
    {
        var v=await management.LockForFiles(id,actor,token);

        Editable(v);

        var images=await db.Set<VehicleImage>()
            .Where(x=>x.VehicleId==id&&x.DeletedAt==null)
            .OrderBy(x=>x.SortOrder)
            .ToListAsync(token);

        var img=images.SingleOrDefault(x=>x.Id==imageId)
            ??throw new VehicleException("IMAGE_NOT_FOUND",404);

        if(v.ApprovalStatus==ApprovalStatus.Approved&&images.Count<=3)
            throw new VehicleException("MINIMUM_IMAGES_REQUIRED");

        img.DeletedAt=clock.UtcNow;

        await db.SaveChangesAsync(token);

        if(img.IsPrimary&&images.Count>1)
            images.First(x=>x.Id!=imageId).IsPrimary=true;

        var file=await db.Files
            .SingleAsync(x=>x.Id==img.FileId,token);

        file.DeletedAt=clock.UtcNow;

        management.RecordFileChange(v,actor,"IMAGE_DELETED",false);

        return true;
    },ct);

    public async Task<VehicleDocumentDto> UploadDocument(
        Guid id,Guid actor,IFormFile file,VehicleDocumentType type,
        DateOnly? expiry,CancellationToken ct)
    {
        if(!Enum.IsDefined(type)||
            type!=VehicleDocumentType.Registration&&expiry==null||
            expiry.HasValue&&expiry<VehiclePolicy.LocalDate(clock.UtcNow))
            throw new VehicleException("INVALID_DOCUMENT_EXPIRY",400);

        var candidate=await reader.Find(id,ct);

        if(candidate.OwnerId!=actor||candidate.DeletedAt!=null)
            throw new VehicleException("VEHICLE_NOT_FOUND",404);

        Editable(candidate);

        var stored=await Stage(actor,file,false,ct);

        var docId=await CommitStagedFile(stored,async token=>
        {
            var v=await management.LockForFiles(id,actor,token);

            Editable(v);

            await management.RequireNoObligations(v,token);

            var rows=await db.Set<VehicleDocument>()
                .Where(x=>x.VehicleId==id&&x.DocumentType==type)
                .ToListAsync(token);

            foreach(var old in rows.Where(x=>x.IsCurrent))
            {
                old.IsCurrent=false;
                old.DocumentStatus=DocumentStatus.Superseded;
            }

            await db.SaveChangesAsync(token);

            var doc=new VehicleDocument
            {
                VehicleId=id,
                FileId=stored.Id,
                DocumentType=type,
                DocumentVersion=rows.Count==0?1:rows.Max(x=>x.DocumentVersion)+1,
                ExpiresOn=expiry,
                UploadedAt=clock.UtcNow
            };

            db.Add(stored);
            db.Add(doc);

            v.ApprovalStatus=ApprovalStatus.Draft;
            v.ListingStatus=ListingStatus.Hidden;
            v.ApprovalReason=null;

            management.RecordFileChange(v,actor,"DOCUMENT_REPLACED",true);

            return doc.Id;
        },ct);

        return VehicleManagementService.DocumentDto(
            await db.Set<VehicleDocument>()
                .AsNoTracking()
                .SingleAsync(x=>x.Id==docId,ct));
    }

    private async Task<VehicleFileDownload> Open(
        Guid fileId,bool image,CancellationToken ct)
    {
        var f=await db.Files.AsNoTracking()
            .SingleOrDefaultAsync(x=>x.Id==fileId&&x.DeletedAt==null,ct)
            ??throw new VehicleException("FILE_NOT_FOUND",404);

        if(f.Category!=(image?"VEHICLE_IMAGE":"VEHICLE_DOCUMENT")||
            f.AccessLevel!=(image?"PUBLIC":"PRIVATE"))
            throw new VehicleException("FILE_NOT_FOUND",404);

        var path=PathFor(f.StorageKey);

        if(!File.Exists(path))
            throw new VehicleException("FILE_NOT_FOUND",404);

        return new(File.OpenRead(path),f.ContentType,image?null:f.OriginalName);
    }

    public async Task<VehicleFileDownload> PrivateFile(
        Guid id,Guid resourceId,Guid actor,bool admin,bool image,CancellationToken ct)
    {
        var v=await reader.Find(id,ct);

        if(!admin&&v.OwnerId!=actor)
            throw new VehicleException("FILE_NOT_FOUND",404);

        var file=image
            ?await db.Set<VehicleImage>().AsNoTracking()
                .Where(x=>x.Id==resourceId&&x.VehicleId==id&&x.DeletedAt==null)
                .Select(x=>(Guid?)x.FileId)
                .SingleOrDefaultAsync(ct)
            :await db.Set<VehicleDocument>().AsNoTracking()
                .Where(x=>x.Id==resourceId&&x.VehicleId==id)
                .Select(x=>(Guid?)x.FileId)
                .SingleOrDefaultAsync(ct);

        return await Open(
            file??throw new VehicleException("FILE_NOT_FOUND",404),
            image,ct);
    }

    public async Task<VehicleFileDownload> PublicFile(
        Guid fileId,CancellationToken ct)
    {
        var img=await db.Set<VehicleImage>().AsNoTracking()
            .SingleOrDefaultAsync(x=>x.FileId==fileId&&x.DeletedAt==null,ct)
            ??throw new VehicleException("FILE_NOT_FOUND",404);

        await publicService.PublicListing(img.VehicleId,ct);

        return await Open(fileId,true,ct);
    }
}