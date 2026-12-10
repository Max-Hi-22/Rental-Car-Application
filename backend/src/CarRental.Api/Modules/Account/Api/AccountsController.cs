using CarRental.Api.Modules.Account.Application;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace CarRental.Api.Modules.Account.Api;
public sealed record ChangePasswordRequest(string CurrentPassword,string NewPassword);
public sealed record ConfirmEmailChangeRequest(string Code);
public sealed record EmailChangeRequest(string NewEmail,string? CurrentPassword);
public sealed record DeactivateRequest(string Reason,string ReauthProof);
public sealed record OwnerRequest(string? Reason);
[ApiController,Route("api/v1/account"),Authorize]
public sealed class AccountsController(AccountAuthService auth,AccountManagementService service,AccountEligibilityService eligibility):AccountApiBase
{
    [HttpGet("me")] public async Task<IActionResult> Me(CancellationToken ct)=>Success(await eligibility.ProfileAsync(Actor,ct));
    [HttpPatch("me")] public async Task<IActionResult> Update(UpdateProfileRequest request,CancellationToken ct)=>Success(await service.UpdateProfileAsync(Actor,request,ct));
    [HttpPost("change-password"),EnableRateLimiting("AccountPublic")]
    public async Task<IActionResult> Change(ChangePasswordRequest request,CancellationToken ct){await auth.ChangePasswordAsync(Actor,request.CurrentPassword,request.NewPassword,ct);ClearRefresh();return Done("Vui lòng đăng nhập lại.");}
    [HttpPost("email-change"),EnableRateLimiting("AccountPublic")]
    public async Task<IActionResult> EmailChange(EmailChangeRequest request,CancellationToken ct){await auth.RequestEmailChangeAsync(Actor,request.NewEmail,request.CurrentPassword,ct);return Done("Kiểm tra email mới.");}
    [HttpPost("email-change/confirm"),EnableRateLimiting("AccountPublic")]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailChangeRequest request,CancellationToken ct){RequireHttps();await auth.ConfirmEmailChangeAsync(Actor,request.Code,ct);ClearRefresh();return Done("Vui lòng đăng nhập bằng email mới.");}
    [HttpPost("deactivate")] public async Task<IActionResult> Deactivate(DeactivateRequest request,CancellationToken ct){await service.DeactivateAsync(Actor,request.Reason,request.ReauthProof,ct);ClearRefresh();return Done();}
    [HttpGet("identity-documents")] public async Task<IActionResult> Documents(CancellationToken ct)=>Success(await service.DocumentsAsync(Actor,ct));
    [HttpPost("identity-documents"),Consumes("multipart/form-data"),RequestSizeLimit(6*1024*1024),EnableRateLimiting("AccountPublic")]
    public async Task<IActionResult> Upload([FromForm] IFormFile file,[FromForm] string documentType,CancellationToken ct){IdentityDocumentType type;try{type=WireEnum<IdentityDocumentType>.Parse(documentType);}catch(ArgumentException){throw new BusinessException("VALIDATION_ERROR",400);}return Success(await service.UploadAsync(Actor,type,file,ct));}
    [HttpDelete("identity-documents/{documentId:guid}")] public async Task<IActionResult> Delete(Guid documentId,CancellationToken ct){await service.DeleteDocumentAsync(Actor,documentId,ct);return Done();}
    [HttpGet("identity-documents/{documentId:guid}/file")]
    public async Task<IActionResult> FileContent(Guid documentId,CancellationToken ct){var f=await service.OpenDocumentAsync(Actor,User.IsInRole(RoleNames.Admin),documentId,ct);Response.Headers.CacheControl="private, no-store";Response.Headers["X-Content-Type-Options"]="nosniff";return File(f.Content,f.Mime,"identity-document"+(f.Mime=="application/pdf"?".pdf":f.Mime=="image/png"?".png":".jpg"));}
    [HttpPost("owner-applications"),Authorize(Roles=RoleNames.Renter)] public async Task<IActionResult> Apply(OwnerRequest request,CancellationToken ct)=>Success(await service.ApplyOwnerAsync(Actor,request.Reason,ct));
    [HttpGet("owner-applications/current")] public async Task<IActionResult> Current(CancellationToken ct)=>Success(await service.CurrentApplicationAsync(Actor,ct));
}
