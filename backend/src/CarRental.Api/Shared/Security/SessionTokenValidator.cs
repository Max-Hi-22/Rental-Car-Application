using System.Security.Claims;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using CarRental.Api.Shared.Contracts;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Shared.Security;
public sealed class SessionTokenValidator(AppDbContext db, IClock clock, IAccountEligibilityService eligibility)
{
    public async Task ValidateAsync(TokenValidatedContext context)
    {
        var principal = context.Principal;
        if (principal?.Identity is not ClaimsIdentity identity ||
            !Guid.TryParse(principal.FindFirstValue(AuthClaimNames.AccountId), out var accountId) ||
            !Guid.TryParse(principal.FindFirstValue(AuthClaimNames.SessionId), out var sessionId) ||
            !int.TryParse(principal.FindFirstValue(AuthClaimNames.SecurityVersion), out var securityVersion))
        { context.Fail("Invalid session claims."); return; }
        var ct = context.HttpContext.RequestAborted;
        var account = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == accountId, ct);
        var now = clock.UtcNow;
        if (account is null || account.AccountStatus != AccountStatus.Active ||
            !account.EmailConfirmed || account.SecurityVersion != securityVersion ||
            (account.LockoutEnd.HasValue && account.LockoutEnd.Value > now))
        { context.Fail("Account is inactive or session revoked."); return; }
        var session = await db.AuthSessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sessionId && x.AccountId == accountId, ct);
        if (session is null || session.RevokedAt is not null || session.ExpiresAt <= now || session.SecurityVersion != securityVersion)
        { context.Fail("Session is expired or revoked."); return; }
        // Re-evaluate documents, grants and expiry on every protected request.
        var current = await eligibility.GetAccountSummaryAsync(accountId, ct);
        if (current.AccountStatus != AccountStatus.Active || current.EffectiveRoles.Count == 0)
        { context.Fail("Account is inactive or has invalid role configuration."); return; }
        foreach (var claim in identity.FindAll(AuthClaimNames.Role).ToArray()) identity.RemoveClaim(claim);
        foreach (var role in current.EffectiveRoles) identity.AddClaim(new Claim(AuthClaimNames.Role, role));
    }
}
