using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Security;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Account.Application;
public sealed record AccountState(ApplicationUser User, IReadOnlyList<string> Grants, IReadOnlyList<IdentityDocument> Documents, VerificationStatus Verification, string[] EffectiveRoles);
public sealed class AccountEligibilityService(AppDbContext db,IClock clock):IAccountEligibilityService
{
    public async Task<AccountState?> ReadAsync(Guid id,CancellationToken ct)
    {
        var user=await db.Users.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct);
        if(user is null)return null;
        var grants=await (from ur in db.Set<IdentityUserRole<Guid>>().AsNoTracking() join role in db.Roles.AsNoTracking() on ur.RoleId equals role.Id where ur.UserId==id select role.Name!).ToListAsync(ct);
        var documents=await db.Set<IdentityDocument>().AsNoTracking().Where(x=>x.AccountId==id&&x.IsCurrent).ToListAsync(ct);
        var verification=AccountPolicy.Verification(user,documents,clock.UtcNow);
        return new(user,grants,documents,verification,AccountPolicy.EffectiveRoles(user.AccountStatus,verification,grants,user.EmailConfirmed));
    }
    public async Task<AccountState> RequireAsync(Guid id,CancellationToken ct)=>await ReadAsync(id,ct)??throw new BusinessException("ACCOUNT_NOT_FOUND",404);
    public async Task<AccountProfileDto> ProfileAsync(Guid id,CancellationToken ct)
    {
        var state=await RequireAsync(id,ct);var u=state.User;
        var app=await db.Set<OwnerApplication>().AsNoTracking().Where(x=>x.AccountId==id).OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).Select(x=>(OwnerApplicationStatus?)x.ApplicationStatus).FirstOrDefaultAsync(ct);
        return new(u.Id,u.Email!,u.EmailConfirmed,u.DisplayName,u.PhoneNumber,u.AccountStatus,state.Verification,state.Grants,state.EffectiveRoles,app,Convert.ToBase64String(u.Version));
    }
    public async Task<AccountSummaryDto> GetAccountSummaryAsync(Guid id,CancellationToken ct)
    {
        var state=await RequireAsync(id,ct);var u=state.User;
        return new(u.Id,u.DisplayName,u.Email,u.AccountStatus,state.Verification,state.EffectiveRoles,u.CreatedAt,Convert.ToBase64String(u.Version));
    }
    public async Task<AccountContactDto> GetAccountContactAsync(Guid id,CancellationToken ct)
    {
        var u=await db.Users.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new BusinessException("ACCOUNT_NOT_FOUND",404);
        return new(u.Id,u.DisplayName,u.PhoneNumber,u.Email!);
    }
    public async Task<EligibilityResultDto> GetRentalEligibilityAsync(Guid accountId,string vehicleType,DateTimeOffset requiredUntil,CancellationToken ct)
    {
        var now=clock.UtcNow;var state=await ReadAsync(accountId,ct);
        if(state is null||!state.EffectiveRoles.Contains(RoleNames.Renter)) return new(false,"RENTER_NOT_ELIGIBLE",now);
        var until=AccountPolicy.LocalDate(requiredUntil>now?requiredUntil:now);
        var id=state.Documents.SingleOrDefault(x=>x.DocumentType==IdentityDocumentType.NationalId);
        var license=state.Documents.SingleOrDefault(x=>x.DocumentType==IdentityDocumentType.DriverLicense);
        var eligible=AccountPolicy.ValidDocument(id,until,false)&&AccountPolicy.ValidDocument(license,until,true)&&AccountPolicy.LicenseEligible(license?.LicenseCategory,vehicleType);
        return new(eligible,eligible?null:"RENTER_NOT_ELIGIBLE",now);
    }
    public async Task<EligibilityResultDto> GetOwnerEligibilityAsync(Guid ownerId,CancellationToken ct)
    {
        var state=await ReadAsync(ownerId,ct);var ok=state?.EffectiveRoles.Contains(RoleNames.VehicleOwner)==true;
        return new(ok,ok?null:"OWNER_NOT_ELIGIBLE",clock.UtcNow);
    }
}
