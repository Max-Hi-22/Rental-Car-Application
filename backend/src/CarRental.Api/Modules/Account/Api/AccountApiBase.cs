using System.Security.Claims;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
namespace CarRental.Api.Modules.Account.Api;
public abstract class AccountApiBase:ControllerBase
{
    protected Guid Actor=>Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId),out var id)&&id!=Guid.Empty?id:throw new BusinessException("UNAUTHORIZED",401);
    protected IActionResult Success<T>(T data,string message="Thành công.")=>Ok(new ApiResponse<T>(true,message,data,[],HttpContext.TraceIdentifier));
    protected IActionResult Done(string message="Thành công.")=>Success<object?>(null,message);
    protected void RequireHttps(){if(!Request.IsHttps)throw new BusinessException("HTTPS_REQUIRED",403);}
    protected async Task CheckCsrf(IAntiforgery antiforgery){RequireHttps();if(!Request.Headers.ContainsKey("X-CSRF-Token"))throw new BusinessException("CSRF_INVALID",403);try{await antiforgery.ValidateRequestAsync(HttpContext);}catch(AntiforgeryValidationException){throw new BusinessException("CSRF_INVALID",403);}}
    protected const string RefreshCookie="__Secure-CarRentalRefresh";
    protected static CookieOptions Cookie(DateTimeOffset? expires=null)=>new(){HttpOnly=true,Secure=true,SameSite=SameSiteMode.Lax,Path="/api/v1/auth",Expires=expires,IsEssential=true};
    protected void ClearRefresh()=>Response.Cookies.Delete(RefreshCookie,Cookie());
}
