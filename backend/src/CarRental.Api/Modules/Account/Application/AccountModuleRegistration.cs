using System.Threading.RateLimiting;
using CarRental.Api.Modules.Account.Infrastructure;
using CarRental.Api.Shared.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
namespace CarRental.Api.Modules.Account.Application;
public static class AccountModuleRegistration
{
    public static IServiceCollection AddAccountModule(this IServiceCollection services)
    {
        services.AddScoped<AccountEligibilityService>();
        services.AddScoped<IAccountEligibilityService>(sp=>sp.GetRequiredService<AccountEligibilityService>());
        services.AddScoped<AccountStateWriter>();services.AddScoped<AccountAuthService>();services.AddScoped<AccountManagementService>();services.AddScoped<AccountMailSink>();services.AddScoped<IAccountEmailSender,AccountEmailSender>();services.AddScoped<AccountFileStorage>();
        services.AddScoped<DemoAdminSeeder>();services.AddDataProtection();services.AddHostedService<AccountExpiryWorker>();
        services.Configure<IdentityOptions>(options=>{options.Password.RequireDigit=true;options.Password.RequireLowercase=false;options.Password.RequireUppercase=false;options.Password.RequireNonAlphanumeric=false;options.Password.RequiredLength=8;});
        services.AddAntiforgery(options=>{options.HeaderName="X-CSRF-Token";options.Cookie.Name="__Host-CarRentalCsrf";options.Cookie.Path="/";options.Cookie.HttpOnly=true;options.Cookie.SecurePolicy=CookieSecurePolicy.Always;options.Cookie.SameSite=SameSiteMode.Lax;});
        services.AddRateLimiter(options=>{
            options.RejectionStatusCode=429;
            options.AddPolicy("AccountLogin",context=>RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString()??"local",_=>new FixedWindowRateLimiterOptions{PermitLimit=5,Window=TimeSpan.FromMinutes(15),QueueLimit=0}));
            options.AddPolicy("AccountPublic",context=>RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString()??"local",_=>new FixedWindowRateLimiterOptions{PermitLimit=30,Window=TimeSpan.FromMinutes(15),QueueLimit=0}));
            options.OnRejected=async (context,ct)=>{var http=context.HttpContext;await http.Response.WriteAsJsonAsync(new CarRental.Api.Shared.Errors.ApiResponse<object>(false,"Quá nhiều yêu cầu. Vui lòng thử lại sau.",null,[new("RATE_LIMITED",null,"Quá nhiều yêu cầu.")],http.TraceIdentifier),ct);};
        });
        return services;
    }
}
