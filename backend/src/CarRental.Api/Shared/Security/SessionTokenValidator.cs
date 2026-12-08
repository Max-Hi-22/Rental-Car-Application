using System.Security.Claims;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Shared.Security;
public sealed class SessionTokenValidator(AppDbContext db, IClock clock)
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
            account.SecurityVersion != securityVersion ||
            (account.LockoutEnd.HasValue && account.LockoutEnd.Value > now))
        { context.Fail("Account is inactive or session revoked."); return; }
        var session = await db.AuthSessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == sessionId && x.AccountId == accountId, ct);
        if (session is null || session.RevokedAt is not null || session.ExpiresAt <= now || session.SecurityVersion != securityVersion)
        { context.Fail("Session is expired or revoked."); return; }
        var roles = await (from ur in db.Set<IdentityUserRole<Guid>>()
                           join role in db.Roles on ur.RoleId equals role.Id
                           where ur.UserId == accountId select role.Name).ToListAsync(ct);
        // Never trust stale role claims from the token.
        foreach (var claim in identity.FindAll(AuthClaimNames.Role).ToArray()) identity.RemoveClaim(claim);
        if (roles.Contains(RoleNames.Admin))
        {
            if (roles.Count != 1) { context.Fail("Invalid admin role configuration."); return; }
            identity.AddClaim(new Claim(AuthClaimNames.Role, RoleNames.Admin));
        }
        else if (account.VerificationStatus == VerificationStatus.Verified && roles.Contains(RoleNames.Renter))
        {
            identity.AddClaim(new Claim(AuthClaimNames.Role, RoleNames.Renter));
            if (roles.Contains(RoleNames.VehicleOwner)) identity.AddClaim(new Claim(AuthClaimNames.Role, RoleNames.VehicleOwner));
        }
        else identity.AddClaim(new Claim(AuthClaimNames.Role, RoleNames.Guest));
    }
}
