using System.Security.Cryptography;
using System.Text;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Account.Infrastructure;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Security;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Account.Application;
public sealed record UpdateProfileRequest(string DisplayName,string? Phone,string Version);
public sealed record ReviewIdentityRequest(string Decision,string? Reason,string? LegalName,DateOnly? DateOfBirth,string? DocumentNumber,string? LicenseCategory,DateOnly? ExpiresOn,string Version,string AccountVersion);
public sealed record OwnerApplicationDto(Guid ApplicationId,Guid AccountId,OwnerApplicationStatus Status,string? Reason,string? ReviewReason,DateTimeOffset CreatedAt,string Version);
public sealed record AdminIdentityDto(Guid AccountId,string AccountVersion,IdentityDocumentDto Document);
public sealed class AccountManagementService(AppDbContext db,UserManager<ApplicationUser> users,IUnitOfWork uow,ISharedLock locks,IClock clock,
    AccountEligibilityService eligibility,AccountStateWriter writer,AccountFileStorage storage,IDataProtectionProvider protection,IServiceProvider services)
{
    private async Task<ApplicationUser> LockedUser(Guid id,CancellationToken ct)
    {
        await locks.AcquireAsync($"account:{id:D}",ct);
        return await db.Users.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new BusinessException("ACCOUNT_NOT_FOUND",404);
    }
    private static void Active(ApplicationUser u){if(u.AccountStatus!=AccountStatus.Active)throw new BusinessException("ACCOUNT_INACTIVE",403);}
    private static void Check(IdentityResult r){if(!r.Succeeded)throw new BusinessException("ACCOUNT_UPDATE_REJECTED",409);}
    private static bool Approve(string decision)=>decision switch{"APPROVE"=>true,"REJECT"=>false,_=>throw new BusinessException("VALIDATION_ERROR",400)};
    private IDataProtector Protector=>protection.CreateProtector("CarRental.Account.Identity.v1");
    private byte[] Encrypt(string value)=>Protector.Protect(Encoding.UTF8.GetBytes(value));
    private string Decrypt(byte[] value)=>Encoding.UTF8.GetString(Protector.Unprotect(value));
    private static string NormalizeName(string name)=>string.Join(' ',name.Normalize().Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
    public static IdentityDocumentDto DocumentDto(IdentityDocument d)=>new(d.Id,d.DocumentType,d.DocumentVersion,d.DocumentStatus,d.ExpiresOn,d.RejectionReason,d.UploadedAt,Convert.ToBase64String(d.Version));
    public static OwnerApplicationDto ApplicationDto(OwnerApplication a)=>new(a.Id,a.AccountId,a.ApplicationStatus,a.Reason,a.ReviewReason,a.CreatedAt,Convert.ToBase64String(a.Version));
    public async Task<AccountProfileDto> UpdateProfileAsync(Guid id,UpdateProfileRequest request,CancellationToken ct)
    {
        var name=AccountPolicy.Text(request.DisplayName,100,true);var phone=AccountPolicy.Text(request.Phone,32);
        await uow.ExecuteAsync(async token=>{
            var u=await LockedUser(id,token);Active(u);AccountPolicy.RequireVersion(u.Version,request.Version);
            u.DisplayName=name;u.PhoneNumber=phone.Length==0?null:phone;u.PhoneNumberConfirmed=false;u.UpdatedAt=clock.UtcNow;return true;
        },ct);return await eligibility.ProfileAsync(id,ct);
    }
    public async Task<IReadOnlyList<IdentityDocumentDto>> DocumentsAsync(Guid id,CancellationToken ct)=>(await db.Set<IdentityDocument>().AsNoTracking().Where(x=>x.AccountId==id&&x.IsCurrent).OrderBy(x=>x.DocumentType).ToListAsync(ct)).Select(DocumentDto).ToArray();
    public async Task<IdentityDocumentDto> UploadAsync(Guid id,IdentityDocumentType type,IFormFile file,CancellationToken ct)
    {
        if(type is not (IdentityDocumentType.NationalId or IdentityDocumentType.DriverLicense or IdentityDocumentType.Selfie)||file.Length is <=0 or >5*1024*1024)throw new BusinessException("INVALID_FILE",400);
        await using var input=file.OpenReadStream();using var output=new MemoryStream();var buffer=new byte[8192];int read;
        while((read=await input.ReadAsync(buffer,ct))>0){if(output.Length+read>5*1024*1024)throw new BusinessException("INVALID_FILE",400);output.Write(buffer,0,read);}
        var bytes=output.ToArray();var mime=AccountFileStorage.Detect(bytes);var ext=Path.GetExtension(file.FileName).ToLowerInvariant();
        if(mime==null||!string.Equals(file.ContentType,mime,StringComparison.OrdinalIgnoreCase)||!(mime switch{"image/jpeg"=>ext is ".jpg" or ".jpeg","image/png"=>ext==".png","application/pdf"=>ext==".pdf",_=>false})||(type==IdentityDocumentType.Selfie&&mime=="application/pdf"))throw new BusinessException("INVALID_FILE",400);
        var key=Guid.NewGuid().ToString("N");
        try {
            await storage.WriteAsync(key,bytes,ct);
            var doc=await uow.ExecuteAsync(async token=>{
                var u=await LockedUser(id,token);Active(u);if(!u.EmailConfirmed)throw new BusinessException("EMAIL_NOT_VERIFIED",403);
                if(await users.IsInRoleAsync(u,RoleNames.Admin))throw new BusinessException("ADMIN_DOCUMENT_NOT_REQUIRED",403);
                var prior=await db.Set<IdentityDocument>().Where(x=>x.AccountId==id&&x.DocumentType==type).ToListAsync(token);
                foreach(var old in prior.Where(x=>x.IsCurrent)){old.IsCurrent=false;old.DocumentStatus=DocumentStatus.Superseded;}
                await db.SaveChangesAsync(token); // remove old current row before inserting unique current key
                var stored=new StoredFile{OwnerAccountId=id,StorageKey=key,AccessLevel="PRIVATE",Category="IDENTITY_DOCUMENT",ContentType=mime,SizeBytes=bytes.LongLength,Sha256=SHA256.HashData(bytes),OriginalName=$"document{ext}",CreatedAt=clock.UtcNow};db.Files.Add(stored);
                var d=new IdentityDocument{AccountId=id,DocumentType=type,DocumentVersion=prior.Count==0?1:checked(prior.Max(x=>x.DocumentVersion)+1),FileId=stored.Id,UploadedAt=clock.UtcNow};db.Add(d);
                await writer.RecordAsync(u,id,"IDENTITY_DOCUMENT_SUBMITTED",token);return d;
            },ct);return DocumentDto(doc);
        } catch {
            // A failed SQL commit can have ambiguous outcome; leave private orphan for retention cleanup, never delete a referenced file.
            throw;
        }
    }
    public async Task DeleteDocumentAsync(Guid id,Guid documentId,CancellationToken ct)
    {
        await uow.ExecuteAsync(async token=>{
            var u=await LockedUser(id,token);Active(u);var doc=await db.Set<IdentityDocument>().SingleOrDefaultAsync(x=>x.Id==documentId&&x.AccountId==id&&x.IsCurrent,token)??throw new BusinessException("DOCUMENT_NOT_FOUND",404);
            doc.IsCurrent=false;doc.DocumentStatus=DocumentStatus.Deleted;
            await writer.RecordAsync(u,id,"IDENTITY_DOCUMENT_DELETED",token);return true;
        },ct);
    }
    public async Task<(Stream Content,string Mime)> OpenDocumentAsync(Guid actor,bool admin,Guid id,CancellationToken ct)
    {
        var doc=await db.Set<IdentityDocument>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.IsCurrent&&(admin||x.AccountId==actor),ct)??throw new BusinessException("DOCUMENT_NOT_FOUND",404);
        if(doc.DocumentStatus==DocumentStatus.Expired||doc.ExpiresOn<AccountPolicy.LocalDate(clock.UtcNow))throw new BusinessException("DOCUMENT_NOT_FOUND",404);
        var file=await db.Files.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==doc.FileId&&x.OwnerAccountId==doc.AccountId&&x.AccessLevel=="PRIVATE"&&x.Category=="IDENTITY_DOCUMENT"&&x.DeletedAt==null,ct)??throw new BusinessException("FILE_NOT_FOUND",404);
        db.AuditLogs.Add(new AuditLog{ActorId=actor,Module="ACCOUNT",Action="IDENTITY_FILE_READ",EntityType="IDENTITY_DOCUMENT",EntityId=id,OccurredAt=clock.UtcNow,RecordedAt=clock.UtcNow});await db.SaveChangesAsync(ct);
        return (storage.Read(file.StorageKey),file.ContentType);
    }
    public async Task<IdentityDocumentDto> ReviewDocumentAsync(Guid admin,Guid documentId,ReviewIdentityRequest request,CancellationToken ct)
    {
        var approved=Approve(request.Decision);var reason=AccountPolicy.Text(request.Reason,1000,!approved);
        var candidate=await db.Set<IdentityDocument>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==documentId,ct)??throw new BusinessException("DOCUMENT_NOT_FOUND",404);
        var doc=await uow.ExecuteAsync(async token=>{
            var u=await LockedUser(candidate.AccountId,token);Active(u);AccountPolicy.RequireVersion(u.Version,request.AccountVersion);
            var d=await db.Set<IdentityDocument>().SingleAsync(x=>x.Id==documentId,token);AccountPolicy.RequireVersion(d.Version,request.Version);
            if(!d.IsCurrent||d.DocumentStatus!=DocumentStatus.Pending||!u.EmailConfirmed||admin==u.Id)throw new BusinessException("DOCUMENT_REVIEW_NOT_ALLOWED",409);
            if(approved&&d.DocumentType!=IdentityDocumentType.Selfie){
                var name=AccountPolicy.Text(request.LegalName,150,true);var number=AccountPolicy.Text(request.DocumentNumber,80,true);var day=AccountPolicy.LocalDate(clock.UtcNow);
                if(!AccountPolicy.Adult(request.DateOfBirth,day)||request.ExpiresOn<day)throw new BusinessException("DOCUMENT_INVALID",400);
                var category=request.LicenseCategory?.Trim().ToUpperInvariant();
                if(d.DocumentType==IdentityDocumentType.DriverLicense&&(request.ExpiresOn==null||!AccountPolicy.LicenseEligible(category,"SEDAN")))throw new BusinessException("LICENSE_NOT_ELIGIBLE",400);
                var other=await db.Set<IdentityDocument>().AsNoTracking().SingleOrDefaultAsync(x=>x.AccountId==u.Id&&x.IsCurrent&&x.DocumentType!=d.DocumentType&&x.DocumentType!=IdentityDocumentType.Selfie&&x.DocumentStatus==DocumentStatus.Approved,token);
                if(other!=null&&(other.BirthDate!=request.DateOfBirth||other.LegalNameEncrypted==null||NormalizeName(Decrypt(other.LegalNameEncrypted))!=NormalizeName(name)))throw new BusinessException("IDENTITY_MISMATCH",409);
                d.DocumentNumberEncrypted=Encrypt(number);d.LegalNameEncrypted=Encrypt(name);d.BirthDate=request.DateOfBirth;d.ExpiresOn=request.ExpiresOn;d.LicenseCategory=d.DocumentType==IdentityDocumentType.DriverLicense?category:null;
                u.DateOfBirth=request.DateOfBirth;u.LegalNameEncrypted=Encrypt(name);
            }
            d.DocumentStatus=approved?DocumentStatus.Approved:DocumentStatus.Rejected;d.RejectionReason=approved?null:reason;d.ReviewedById=admin;d.ReviewedAt=clock.UtcNow;
            await db.SaveChangesAsync(token);var state=await eligibility.RequireAsync(u.Id,token);
            if(state.Verification==VerificationStatus.Verified&&!state.Grants.Contains(RoleNames.Renter)){Check(await users.AddToRoleAsync(u,RoleNames.Renter));if(state.Grants.Contains(RoleNames.Guest))Check(await users.RemoveFromRoleAsync(u,RoleNames.Guest));}
            await writer.RecordAsync(u,admin,approved?"IDENTITY_DOCUMENT_APPROVED":"IDENTITY_DOCUMENT_REJECTED",token);return d;
        },ct);return DocumentDto(doc);
    }
    public async Task<OwnerApplicationDto?> CurrentApplicationAsync(Guid id,CancellationToken ct)
    {
        var app=await db.Set<OwnerApplication>().AsNoTracking().Where(x=>x.AccountId==id).OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).FirstOrDefaultAsync(ct);return app is null?null:ApplicationDto(app);
    }
    public async Task<OwnerApplicationDto> ApplyOwnerAsync(Guid id,string? reason,CancellationToken ct)
    {
        var text=AccountPolicy.Text(reason,1000);var app=await uow.ExecuteAsync(async token=>{
            var u=await LockedUser(id,token);Active(u);var state=await eligibility.RequireAsync(id,token);
            if(!state.EffectiveRoles.Contains(RoleNames.Renter)||state.Grants.Contains(RoleNames.VehicleOwner))throw new BusinessException("OWNER_APPLICATION_NOT_ALLOWED",409);
            if(await db.Set<OwnerApplication>().AnyAsync(x=>x.AccountId==id&&x.ApplicationStatus==OwnerApplicationStatus.Pending,token))throw new BusinessException("OWNER_APPLICATION_PENDING",409);
            var a=new OwnerApplication{AccountId=id,Reason=text,CreatedAt=clock.UtcNow};db.Add(a);await writer.RecordAsync(u,id,"OWNER_APPLICATION_SUBMITTED",token);return a;
        },ct);return ApplicationDto(app);
    }
    public async Task<OwnerApplicationDto> ReviewOwnerAsync(Guid admin,Guid id,string decision,string? reason,string version,CancellationToken ct)
    {
        var approved=Approve(decision);var text=AccountPolicy.Text(reason,1000,!approved);var candidate=await db.Set<OwnerApplication>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new BusinessException("OWNER_APPLICATION_NOT_FOUND",404);
        var result=await uow.ExecuteAsync(async token=>{
            var u=await LockedUser(candidate.AccountId,token);Active(u);var a=await db.Set<OwnerApplication>().SingleAsync(x=>x.Id==id,token);AccountPolicy.RequireVersion(a.Version,version);
            if(a.ApplicationStatus!=OwnerApplicationStatus.Pending||u.Id==admin)throw new BusinessException("OWNER_REVIEW_NOT_ALLOWED",409);
            var state=await eligibility.RequireAsync(u.Id,token);
            if(approved){if(!state.EffectiveRoles.Contains(RoleNames.Renter)||state.Grants.Contains(RoleNames.VehicleOwner))throw new BusinessException("OWNER_APPLICATION_NOT_ALLOWED",409);Check(await users.AddToRoleAsync(u,RoleNames.VehicleOwner));}
            a.ApplicationStatus=approved?OwnerApplicationStatus.Approved:OwnerApplicationStatus.Rejected;a.ReviewReason=text;a.ReviewedAt=clock.UtcNow;a.ReviewedById=admin;
            await writer.RecordAsync(u,admin,approved?"OWNER_APPROVED":"OWNER_REJECTED",token);return a;
        },ct);return ApplicationDto(result);
    }
    public async Task<AccountProfileDto> AdminActionAsync(Guid admin,Guid id,string action,string reason,CancellationToken ct)
    {
        _=AccountPolicy.Text(reason,1000,true);
        await uow.ExecuteAsync(async token=>{
            var u=await LockedUser(id,token);
            // Admin lifecycle is deployment-managed, not exposed to public/admin mutation API.
            if(id==admin||await users.IsInRoleAsync(u,RoleNames.Admin)||u.AccountStatus==AccountStatus.Deactivated)throw new BusinessException("ACCOUNT_ACTION_NOT_ALLOWED",403);
            switch(action){
                case "lock": if(u.AccountStatus!=AccountStatus.Active)throw new BusinessException("ACCOUNT_ACTION_NOT_ALLOWED",409);u.AccountStatus=AccountStatus.Locked;break;
                case "unlock": if(u.AccountStatus!=AccountStatus.Locked)throw new BusinessException("ACCOUNT_ACTION_NOT_ALLOWED",409);u.AccountStatus=AccountStatus.Active;u.LockoutEnd=null;u.AccessFailedCount=0;break;
                case "revoke-owner":
                    if(!await users.IsInRoleAsync(u,RoleNames.VehicleOwner))throw new BusinessException("ACCOUNT_ACTION_NOT_ALLOWED",409);
                    Check(await users.RemoveFromRoleAsync(u,RoleNames.VehicleOwner));
                    var apps=await db.Set<OwnerApplication>().Where(x=>x.AccountId==id&&x.ApplicationStatus==OwnerApplicationStatus.Approved).ToListAsync(token);
                    foreach(var a in apps){a.ApplicationStatus=OwnerApplicationStatus.Revoked;a.ReviewReason=reason;a.ReviewedById=admin;a.ReviewedAt=clock.UtcNow;}break;
                default:throw new BusinessException("VALIDATION_ERROR",400);
            }
            await writer.RevokeAsync(u,token);await writer.RecordAsync(u,admin,"ACCOUNT_"+action.ToUpperInvariant().Replace('-','_'),token);
            db.AuditLogs.Add(new AuditLog{ActorId=admin,Module="ACCOUNT",Action="ADMIN_ACCOUNT_REASON_RECORDED",EntityType="ACCOUNT",EntityId=id,MetadataJson=System.Text.Json.JsonSerializer.Serialize(new{reasonEncrypted=Convert.ToBase64String(Encrypt(reason))}),OccurredAt=clock.UtcNow,RecordedAt=clock.UtcNow});return true;
        },ct);return await eligibility.ProfileAsync(id,ct);
    }
    public async Task DeactivateAsync(Guid id,string reason,string password,CancellationToken ct)
    {
        _=AccountPolicy.Text(reason,1000,true);
        await uow.ExecuteAsync(async token=>{
            var u=await LockedUser(id,token);Active(u);
            if(await users.IsInRoleAsync(u,RoleNames.Admin)||password.Length>128||!await users.CheckPasswordAsync(u,password))throw new BusinessException("REAUTH_REQUIRED",403);
            // No deactivation until all owner/payment obligations are provably closed; fail closed.
            if(await users.IsInRoleAsync(u,RoleNames.VehicleOwner)||await db.Set<OwnerApplication>().AnyAsync(x=>x.AccountId==id&&x.ApplicationStatus==OwnerApplicationStatus.Pending,token))throw new BusinessException("ACCOUNT_HAS_OPEN_OBLIGATIONS",409);
            var reader=services.GetService<IBookingOccupancyReader>()??throw new BusinessException("DEPENDENCY_UNAVAILABLE",503);
            if(await reader.HasAccountOpenObligationsAsync(id,token))throw new BusinessException("ACCOUNT_HAS_OPEN_OBLIGATIONS",409);
            u.AccountStatus=AccountStatus.Deactivated;u.DeactivatedAt=clock.UtcNow;await writer.RevokeAsync(u,token);await writer.RecordAsync(u,id,"ACCOUNT_DEACTIVATED",token);return true;
        },ct);
    }
    public async Task RefreshExpiredAsync(Guid id,CancellationToken ct)
    {
        await uow.ExecuteAsync(async token=>{
            var u=await LockedUser(id,token);var day=AccountPolicy.LocalDate(clock.UtcNow);
            var docs=await db.Set<IdentityDocument>().Where(x=>x.AccountId==id&&x.IsCurrent&&x.DocumentStatus==DocumentStatus.Approved&&x.ExpiresOn!=null&&x.ExpiresOn<day).ToListAsync(token);
            if(docs.Count==0)return false;
            foreach(var d in docs)d.DocumentStatus=DocumentStatus.Expired;
            await writer.RecordAsync(u,null,"IDENTITY_DOCUMENT_EXPIRED",token);return true;
        },ct);
    }
}
