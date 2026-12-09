using System.Security.Claims;
using CarRental.Api.Modules.Account.Application;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace CarRental.Api.Modules.Account.Api;
public sealed record EmailRequest(string Email);
public sealed record TokenRequest(string Token);
public sealed record VerifyEmailRequest(string Email,string Code);
public sealed record ResetPasswordRequest(string Token,string NewPassword);
public sealed record LogoutRequest(bool AllSessions);
[ApiController,Route("api/v1/auth")]
public sealed class AuthController(AccountAuthService auth,IAntiforgery csrf):AccountApiBase
{
    [HttpGet("csrf")]
    public IActionResult Csrf(){RequireHttps();Response.Headers.CacheControl="no-store";return Success(new{requestToken=csrf.GetAndStoreTokens(HttpContext).RequestToken});}
    [HttpPost("register"),EnableRateLimiting("AccountPublic")]
    public async Task<IActionResult> Register(RegisterAccountRequest request,CancellationToken ct){RequireHttps();return Success(await auth.RegisterAsync(request,ct),"Kiểm tra email xác minh.");}
    [HttpPost("login"),EnableRateLimiting("AccountLogin")]
    public async Task<IActionResult> Login(LoginAccountRequest request,CancellationToken ct){await CheckCsrf(csrf);return Session(await auth.LoginAsync(request,ct));}
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(CancellationToken ct){await CheckCsrf(csrf);try{return Session(await auth.RefreshAsync(Request.Cookies[RefreshCookie],ct));}catch(BusinessException e) when(e.Status==401){ClearRefresh();throw;}}
    [HttpPost("logout"),Authorize]
    public async Task<IActionResult> Logout(LogoutRequest request,CancellationToken ct){await CheckCsrf(csrf);if(!Guid.TryParse(User.FindFirstValue(AuthClaimNames.SessionId),out var sid))throw new BusinessException("UNAUTHORIZED",401);await auth.LogoutAsync(Actor,sid,request.AllSessions,ct);ClearRefresh();return Done();}
    [HttpPost("verify-email"),EnableRateLimiting("AccountPublic")]
    public async Task<IActionResult> Verify(VerifyEmailRequest request,CancellationToken ct){RequireHttps();await auth.VerifyEmailAsync(request.Email,request.Code,ct);return Done();}
    [HttpPost("resend-verification"),EnableRateLimiting("AccountPublic")]
    public async Task<IActionResult> Resend(EmailRequest request,CancellationToken ct){RequireHttps();await auth.RequestActionAsync(request.Email,"EMAIL_VERIFY",ct);return Done("Nếu tài khoản phù hợp, hãy kiểm tra hộp thư và thư rác; có thể yêu cầu lại sau 60 giây.");}
    [HttpPost("forgot-password"),EnableRateLimiting("AccountPublic")]
    public async Task<IActionResult> Forgot(EmailRequest request,CancellationToken ct){RequireHttps();await auth.RequestActionAsync(request.Email,"PASSWORD_RESET",ct);return Done("Nếu tài khoản phù hợp, hãy kiểm tra hộp thư và thư rác; có thể yêu cầu lại sau 60 giây.");}
    [HttpPost("reset-password"),EnableRateLimiting("AccountPublic")]
    public async Task<IActionResult> Reset(ResetPasswordRequest request,CancellationToken ct){RequireHttps();await auth.ConsumeAsync(request.Token,"PASSWORD_RESET",request.NewPassword,ct);return Done("Đổi mật khẩu thành công. Vui lòng đăng nhập lại.");}
    private IActionResult Session(SessionIssue issue){Response.Headers.CacheControl="no-store";Response.Cookies.Append(RefreshCookie,issue.RefreshToken,Cookie(issue.RefreshExpiresAt));return Success(issue.Session);}
}
