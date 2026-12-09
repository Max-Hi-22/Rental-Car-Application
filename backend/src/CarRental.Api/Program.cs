
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Account.Application;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Modules.Promotion.Application.Definition;
using CarRental.Api.Modules.Vehicle.Application;
using CarRental.Api.Modules.Statistics.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Security;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("CarRentalDb")
    ?? throw new InvalidOperationException(
        "Configure ConnectionStrings:CarRentalDb using user-secrets or environment variables.");

builder.Services.AddDbContext<AppDbContext>(
    options => options.UseSqlServer(connectionString));

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<SqlSharedLock>();

builder.Services.AddScoped<ISharedLock>(
    sp => sp.GetRequiredService<SqlSharedLock>());

builder.Services.AddScoped<IVehicleScheduleLock>(
    sp => sp.GetRequiredService<SqlSharedLock>());

builder.Services.AddScoped<SessionTokenValidator>();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = AccountLoginPolicy.Window(builder.Environment.IsDevelopment());

    // Authenticated Guests can sign in before email verification.
    options.SignIn.RequireConfirmedEmail = false;
})
.AddRoles<ApplicationRole>()
.AddEntityFrameworkStores<AppDbContext>()
.AddSignInManager()
.AddDefaultTokenProviders();

var issuer = builder.Configuration["Jwt:Issuer"] ?? "CarRental.Api";
var audience = builder.Configuration["Jwt:Audience"] ?? "CarRental.Frontend";
var secret = builder.Configuration["Jwt:SigningKeyBase64"];

var key = string.IsNullOrWhiteSpace(secret)
    ? null
    : Convert.FromBase64String(secret);

if (key is not null && key.Length < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must contain at least 32 random bytes.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,

            ValidateAudience = true,
            ValidAudience = audience,

            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = key is null
                ? null
                : new SymmetricSecurityKey(key),

            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = AuthClaimNames.AccountId,
            RoleClaimType = AuthClaimNames.Role,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (key is null || !context.Request.IsHttps)
                    context.NoResult();

                return Task.CompletedTask;
            },

            OnTokenValidated = context =>
                context.HttpContext.RequestServices
                    .GetRequiredService<SessionTokenValidator>()
                    .ValidateAsync(context)
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(x => x.Value?.Errors.Count > 0)
            .Select(x => new ApiError(
                "VALIDATION_ERROR",
                x.Key,
                "Dữ liệu không hợp lệ."))
            .ToArray();

        return new BadRequestObjectResult(
            new ApiResponse<object>(
                false,
                "Dữ liệu không hợp lệ.",
                null,
                errors,
                context.HttpContext.TraceIdentifier));
    };
});

builder.Services.AddOpenApi();

// Module registration
builder.Services.AddAccountModule();
builder.Services.AddBookingModule();
builder.Services.AddPromotionDefinitionModule();
builder.Services.AddVehicleModule();
builder.Services.AddPaymentModule();
builder.Services.AddStatisticsModule();

var app = builder.Build();

// Explicit one-shot development command; no web listener or background workers start.
if (app.Configuration.GetValue<bool>("Demo:Seed"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var seeder = ActivatorUtilities.CreateInstance<CarRental.Api.Shared.Development.DemoDataSeeder>(scope.ServiceProvider);
    await seeder.SeedAsync(app.Configuration["Demo:Password"] ?? "", CancellationToken.None);
    return;
}

// Development demo administrator
if (app.Configuration.GetValue<bool>("Account:SeedDemoAdmin"))
{
    await using var scope = app.Services.CreateAsyncScope();

    await scope.ServiceProvider
        .GetRequiredService<DemoAdminSeeder>()
        .SeedAsync(CancellationToken.None);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler(GlobalExceptionHandler.CreateOptions());

// HTTP is retained only for the existing local public-shell test.
// JWT is HTTPS-only.
app.UseRouting();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
