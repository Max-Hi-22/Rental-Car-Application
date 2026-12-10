using CarRental.Api.Modules.Account.Application;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Account.Api;
public sealed record AdminReasonRequest(string Reason);
public sealed record ReviewOwnerRequest(string Decision,string? Reason,string Version);
[ApiController,Route("api/v1/admin"),Authorize(Roles=RoleNames.Admin)]
public sealed class AdminAccountsController(AppDbContext db,AccountManagementService service,AccountEligibilityService eligibility):AccountApiBase
{
    private static void Page(int page,int pageSize){if(page is <1 or >100000||pageSize is <1 or >50)throw new BusinessException("VALIDATION_ERROR",400);}
    private static PagedDto<T> Paged<T>(IReadOnlyList<T> items,int page,int size,int total)=>new(items,page,size,total,(int)Math.Ceiling((double)total/size));
    private static T? Filter<T>(string? value) where T:struct,Enum{if(string.IsNullOrWhiteSpace(value))return null;try{return WireEnum<T>.Parse(value);}catch(ArgumentException){throw new BusinessException("VALIDATION_ERROR",400);}}
    [HttpGet("accounts")]
    public async Task<IActionResult> Accounts(string? q,string? status,string? role,string? verificationStatus,int page=1,int pageSize=20,CancellationToken ct=default)
    {
        Page(page,pageSize);var query=db.Users.AsNoTracking().AsQueryable();var accountStatus=Filter<AccountStatus>(status);var verification=Filter<VerificationStatus>(verificationStatus);
        if(accountStatus.HasValue)query=query.Where(x=>x.AccountStatus==accountStatus.Value);
        if(!string.IsNullOrWhiteSpace(q)){var text=AccountPolicy.Text(q,100).ToUpperInvariant();query=query.Where(x=>x.NormalizedEmail!.Contains(text)||x.DisplayName.Contains(q.Trim()));}
        if(!string.IsNullOrWhiteSpace(role)&&role is not (RoleNames.Admin or RoleNames.Guest or RoleNames.Renter or RoleNames.VehicleOwner))throw new BusinessException("VALIDATION_ERROR",400);
        // Effective-role/verification filters must reflect current document expiry, not cached status.
        var ids=await query.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Select(x=>x.Id).ToListAsync(ct);var rows=new List<AccountSummaryDto>();
        foreach(var id in ids){var item=await eligibility.GetAccountSummaryAsync(id,ct);if((!verification.HasValue||item.VerificationStatus==verification.Value)&&(string.IsNullOrWhiteSpace(role)||item.EffectiveRoles.Contains(role)))rows.Add(item);}
        return Success(Paged(rows.Skip((page-1)*pageSize).Take(pageSize).ToArray(),page,pageSize,rows.Count));
    }
    [HttpGet("accounts/{accountId:guid}")] public async Task<IActionResult> Detail(Guid accountId,CancellationToken ct)=>Success(new{account=await eligibility.ProfileAsync(accountId,ct),documents=await service.DocumentsAsync(accountId,ct)});
    [HttpPost("accounts/{accountId:guid}/lock")] public async Task<IActionResult> Lock(Guid accountId,AdminReasonRequest request,CancellationToken ct)=>Success(await service.AdminActionAsync(Actor,accountId,"lock",request.Reason,ct));
    [HttpPost("accounts/{accountId:guid}/unlock")] public async Task<IActionResult> Unlock(Guid accountId,AdminReasonRequest request,CancellationToken ct)=>Success(await service.AdminActionAsync(Actor,accountId,"unlock",request.Reason,ct));
    [HttpPost("accounts/{accountId:guid}/revoke-owner")] public async Task<IActionResult> Revoke(Guid accountId,AdminReasonRequest request,CancellationToken ct)=>Success(await service.AdminActionAsync(Actor,accountId,"revoke-owner",request.Reason,ct));
    [HttpGet("identity-documents")]
    public async Task<IActionResult> Documents(string? documentStatus,int page=1,int pageSize=20,CancellationToken ct=default)
    {
        Page(page,pageSize);var filter=Filter<DocumentStatus>(documentStatus);var query=db.Set<IdentityDocument>().AsNoTracking().Where(x=>x.IsCurrent);if(filter.HasValue)query=query.Where(x=>x.DocumentStatus==filter.Value);
        var total=await query.CountAsync(ct);var docs=await query.OrderByDescending(x=>x.UploadedAt).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);var rows=new List<AdminIdentityDto>();
        foreach(var d in docs){var account=await eligibility.GetAccountSummaryAsync(d.AccountId,ct);rows.Add(new(d.AccountId,account.Version,AccountManagementService.DocumentDto(d)));}return Success(Paged(rows,page,pageSize,total));
    }
    [HttpPost("identity-documents/{documentId:guid}/review")] public async Task<IActionResult> Review(Guid documentId,ReviewIdentityRequest request,CancellationToken ct)=>Success(await service.ReviewDocumentAsync(Actor,documentId,request,ct));
    [HttpGet("owner-applications")]
    public async Task<IActionResult> Applications(string? status,int page=1,int pageSize=20,CancellationToken ct=default)
    {
        Page(page,pageSize);var filter=Filter<OwnerApplicationStatus>(status);var query=db.Set<OwnerApplication>().AsNoTracking().AsQueryable();if(filter.HasValue)query=query.Where(x=>x.ApplicationStatus==filter.Value);var total=await query.CountAsync(ct);var rows=await query.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);return Success(Paged(rows.Select(AccountManagementService.ApplicationDto).ToArray(),page,pageSize,total));
    }
    [HttpPost("owner-applications/{applicationId:guid}/review")] public async Task<IActionResult> OwnerReview(Guid applicationId,ReviewOwnerRequest request,CancellationToken ct)=>Success(await service.ReviewOwnerAsync(Actor,applicationId,request.Decision,request.Reason,request.Version,ct));
}
