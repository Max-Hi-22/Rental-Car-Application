using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Security;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
namespace CarRental.Api.Modules.Account.Application;
public sealed record RegisterAccountRequest(string Email,string Password,string DisplayName,string? Phone);
public sealed record LoginAccountRequest(string Email,string Password);
public sealed record SessionIssue(AuthSessionDto Session,string RefreshToken,DateTimeOffset RefreshExpiresAt);
public sealed class AccountAuthService(AppDbContext db,UserManager<ApplicationUser> users,IUnitOfWork uow,ISharedLock locks,IClock clock,
    IConfiguration config,AccountEligibilityService eligibility,AccountStateWriter stateWriter,IAccountEmailSender mail)
{
    private const string Verify="EMAIL_VERIFY", Reset="PASSWORD_RESET", ChangeEmail="EMAIL_CHANGE";
    private async Task LockAccount(Guid id,CancellationToken ct)=>await locks.AcquireAsync($"account:{id:D}",ct);
    private async Task LockEmail(string email,CancellationToken ct)=>await locks.AcquireAsync($"account-email:{Convert.ToHexString(AccountPolicy.Hash(email)).ToLowerInvariant()}",ct);
    private async Task<ApplicationUser> User(Guid id,CancellationToken ct)=>await db.Users.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new BusinessException("ACCOUNT_NOT_FOUND",404);
    private static void Check(IdentityResult result){if(!result.Succeeded)throw new BusinessException(result.Errors.Any(x=>x.Code.Contains("Duplicate",StringComparison.Ordinal))?"EMAIL_ALREADY_EXISTS":"ACCOUNT_UPDATE_REJECTED",409);}
    private static void RequireActive(ApplicationUser u){if(u.AccountStatus!=AccountStatus.Active)throw new BusinessException("ACCOUNT_INACTIVE",403);}
    private byte[] SigningKey()
    {
        var encoded=config["Jwt:SigningKeyBase64"];
        if(string.IsNullOrWhiteSpace(encoded))throw new BusinessException("AUTH_NOT_CONFIGURED",503);
        byte[] bytes;
        try { bytes=Convert.FromBase64String(encoded); }
        catch(FormatException) { throw new BusinessException("AUTH_NOT_CONFIGURED",503); }
        if(bytes.Length<32)throw new BusinessException("AUTH_NOT_CONFIGURED",503);
        return bytes;
    }
    private async Task<string?> CreateActionAsync(ApplicationUser u,string purpose,string? pending,CancellationToken ct)
    {
        var now=clock.UtcNow;
        if(await db.Set<AccountActionToken>().AnyAsync(x=>x.AccountId==u.Id&&x.Purpose==purpose&&x.CreatedAt>now.AddSeconds(-60),ct))return null;
        // Bound issuance per account as well as per-IP middleware limits.
        if(await db.Set<AccountActionToken>().CountAsync(x=>x.AccountId==u.Id&&x.Purpose==purpose&&x.CreatedAt>now.AddMinutes(-15),ct)>=5)return null;
        var old=await db.Set<AccountActionToken>().Where(x=>x.AccountId==u.Id&&x.Purpose==purpose&&x.UsedAt==null).ToListAsync(ct);
        foreach(var token in old)token.UsedAt=now;
        var item=new AccountActionToken{AccountId=u.Id,Purpose=purpose,PendingEmail=pending,CreatedAt=now,ExpiresAt=now.AddMinutes(30)};
        var raw=purpose==Verify?EmailOtpPolicy.Generate():AccountPolicy.NewToken();
        if(purpose==Verify){item.ExpiresAt=now+EmailOtpPolicy.Lifetime;item.TokenHash=EmailOtpPolicy.Hash(SigningKey(),item.Id,u.Id,raw);}
        else item.TokenHash=AccountPolicy.Hash(raw);
        db.Add(item);return raw;
    }
    public async Task<AccountProfileDto> RegisterAsync(RegisterAccountRequest request,CancellationToken ct)
    {
        mail.RequireEnabled();var email=AccountPolicy.Email(request.Email);AccountPolicy.Password(request.Password);
        var name=AccountPolicy.Text(request.DisplayName,100,true);var phone=AccountPolicy.Text(request.Phone,32);
        var result=await uow.ExecuteAsync(async token=>{
            await LockEmail(email,token);
            if(await users.FindByEmailAsync(email)!=null)throw new BusinessException("EMAIL_ALREADY_EXISTS",409);
            var u=new ApplicationUser{Id=Guid.NewGuid(),Email=email,UserName=email,DisplayName=name,PhoneNumber=phone.Length==0?null:phone,LockoutEnabled=true,CreatedAt=clock.UtcNow,UpdatedAt=clock.UtcNow};
            Check(await users.CreateAsync(u,request.Password));Check(await users.AddToRoleAsync(u,RoleNames.Guest));
            var raw=await CreateActionAsync(u,Verify,null,token);await stateWriter.RecordAsync(u,null,"ACCOUNT_REGISTERED",token,false);
            return (u.Id,Raw:raw!);
        },ct);
        try { await mail.DeliverAsync(email,Verify,result.Raw,ct); }
        catch(BusinessException e) when(e.Code=="EMAIL_DELIVERY_UNAVAILABLE") { throw new BusinessException("ACCOUNT_CREATED_EMAIL_DELIVERY_FAILED",503); }
        return await eligibility.ProfileAsync(result.Id,ct);
    }
    public async Task RequestActionAsync(string email,string purpose,CancellationToken ct)
    {
        mail.RequireEnabled();email=AccountPolicy.Email(email);
        var u=await users.FindByEmailAsync(email);if(u is null)return;
        var id=u.Id;db.ChangeTracker.Clear();
        var result=await uow.ExecuteAsync(async token=>{
            await LockAccount(id,token);var current=await User(id,token);
            if(current.AccountStatus!=AccountStatus.Active||!string.Equals(current.Email,email,StringComparison.OrdinalIgnoreCase)||
                (purpose==Verify&&current.EmailConfirmed)||(purpose==Reset&&!current.EmailConfirmed))return (Raw:(string?)null,Email:email);
            return (Raw:await CreateActionAsync(current,purpose,null,token),Email:current.Email!);
        },ct);
        // Same public response for unknown accounts, throttled requests and delivery failure.
        // Sender logs a sanitized operational warning; never expose account existence here.
        if(result.Raw!=null)
            try { await mail.DeliverAsync(result.Email,purpose,result.Raw,ct); }
            catch(BusinessException e) when(e.Code=="EMAIL_DELIVERY_UNAVAILABLE") { }
    }
    public async Task RequestEmailChangeAsync(Guid id,string newEmail,string? password,CancellationToken ct)
    {
        mail.RequireEnabled();newEmail=AccountPolicy.Email(newEmail);
        var raw=await uow.ExecuteAsync(async token=>{
            await LockEmail(newEmail,token);await LockAccount(id,token);var u=await User(id,token);RequireActive(u);
            if(!u.EmailConfirmed||password is null||password.Length>128||!await users.CheckPasswordAsync(u,password))throw new BusinessException("REAUTH_REQUIRED",403);
            if(await users.FindByEmailAsync(newEmail)!=null)throw new BusinessException("EMAIL_ALREADY_EXISTS",409);
            return await CreateActionAsync(u,ChangeEmail,newEmail,token);
        },ct);
        if(raw!=null)await mail.DeliverAsync(newEmail,ChangeEmail,raw,ct);
    }
    public async Task VerifyEmailAsync(string email,string code,CancellationToken ct)
    {
        email=AccountPolicy.Email(email);
        if(!EmailOtpPolicy.IsCode(code))throw new BusinessException("TOKEN_INVALID_OR_EXPIRED",400);
        var key=SigningKey();
        var candidate=await users.FindByEmailAsync(email);
        if(candidate is null)throw new BusinessException("TOKEN_INVALID_OR_EXPIRED",400);
        var id=candidate.Id;db.ChangeTracker.Clear();
        var verified=await uow.ExecuteAsync(async token=>{
            await LockAccount(id,token);var u=await User(id,token);
            if(u.AccountStatus!=AccountStatus.Active||u.EmailConfirmed||!string.Equals(u.Email,email,StringComparison.OrdinalIgnoreCase))return false;
            var action=await db.Set<AccountActionToken>().Where(x=>x.AccountId==id&&x.Purpose==Verify).OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).FirstOrDefaultAsync(token);
            if(action is null||!EmailOtpPolicy.TryConsume(action,code,key,clock.UtcNow))return false;
            u.EmailConfirmed=true;Check(await users.UpdateAsync(u));
            await stateWriter.RecordAsync(u,u.Id,"EMAIL_VERIFY_COMPLETED",token);return true;
        },ct);
        // Throw only after commit so a wrong code consumes one attempt permanently.
        if(!verified)throw new BusinessException("TOKEN_INVALID_OR_EXPIRED",400);
    }
    public async Task ConsumeAsync(string raw,string purpose,string? newPassword,CancellationToken ct)
    {
        if((purpose!=Reset&&purpose!=ChangeEmail)||raw.Length!=64)throw new BusinessException("TOKEN_INVALID_OR_EXPIRED",400);
        if(purpose==Reset)AccountPolicy.Password(newPassword??"");
        var hash=AccountPolicy.Hash(raw);
        var candidate=await db.Set<AccountActionToken>().AsNoTracking().SingleOrDefaultAsync(x=>x.TokenHash==hash&&x.Purpose==purpose,ct)??throw new BusinessException("TOKEN_INVALID_OR_EXPIRED",400);
        await uow.ExecuteAsync(async token=>{
            if(purpose==ChangeEmail)await LockEmail(candidate.PendingEmail!,token);
            await LockAccount(candidate.AccountId,token);
            var t=await db.Set<AccountActionToken>().SingleAsync(x=>x.Id==candidate.Id,token);var u=await User(t.AccountId,token);
            if(t.UsedAt!=null||t.ExpiresAt<=clock.UtcNow||u.AccountStatus!=AccountStatus.Active)throw new BusinessException("TOKEN_INVALID_OR_EXPIRED",400);
            if(purpose==Reset){Check(await users.ResetPasswordAsync(u,await users.GeneratePasswordResetTokenAsync(u),newPassword!));await stateWriter.RevokeAsync(u,token);
                var stale=await db.Set<AccountActionToken>().Where(x=>x.AccountId==u.Id&&x.Id!=t.Id&&x.UsedAt==null).ToListAsync(token);foreach(var item in stale)item.UsedAt=clock.UtcNow;
            }
            else if(purpose==ChangeEmail){
                if(t.PendingEmail is null||await users.FindByEmailAsync(t.PendingEmail)!=null)throw new BusinessException("EMAIL_ALREADY_EXISTS",409);
                u.Email=t.PendingEmail;u.UserName=t.PendingEmail;u.EmailConfirmed=true;Check(await users.UpdateAsync(u));await stateWriter.RevokeAsync(u,token);
                var stale=await db.Set<AccountActionToken>().Where(x=>x.AccountId==u.Id&&x.Id!=t.Id&&x.UsedAt==null).ToListAsync(token);foreach(var item in stale)item.UsedAt=clock.UtcNow;
            }else throw new BusinessException("TOKEN_INVALID_OR_EXPIRED",400);
            t.UsedAt=clock.UtcNow;await stateWriter.RecordAsync(u,u.Id,purpose+"_COMPLETED",token);return true;
        },ct);
    }
    public async Task ChangePasswordAsync(Guid id,string current,string next,CancellationToken ct)
    {
        AccountPolicy.Password(next);if(current.Length>128)throw new BusinessException("VALIDATION_ERROR",400);
        await uow.ExecuteAsync(async token=>{
            await LockAccount(id,token);var u=await User(id,token);RequireActive(u);
            if(!await users.CheckPasswordAsync(u,current))throw new BusinessException("INVALID_CREDENTIALS",403);
            Check(await users.ChangePasswordAsync(u,current,next));await stateWriter.RevokeAsync(u,token);
            var pending=await db.Set<AccountActionToken>().Where(x=>x.AccountId==id&&x.UsedAt==null).ToListAsync(token);foreach(var t in pending)t.UsedAt=clock.UtcNow;
            await stateWriter.RecordAsync(u,id,"PASSWORD_CHANGED",token);return true;
        },ct);
    }
    private AuthSession NewSession(ApplicationUser u,Guid family,DateTimeOffset expiry,string raw)=>new(){AccountId=u.Id,FamilyId=family,ExpiresAt=expiry,RefreshTokenHash=AccountPolicy.Hash(raw),SecurityVersion=u.SecurityVersion,CreatedAt=clock.UtcNow,LastUsedAt=clock.UtcNow};
    private async Task<SessionIssue> IssueAsync(ApplicationUser u,AuthSession session,string raw,CancellationToken ct)
    {
        var now=clock.UtcNow;var expires=now.AddMinutes(15);if(expires>session.ExpiresAt)expires=session.ExpiresAt;
        var profile=await eligibility.ProfileAsync(u.Id,ct);
        var claims=new List<Claim>{new(AuthClaimNames.AccountId,u.Id.ToString()),new(AuthClaimNames.SessionId,session.Id.ToString()),new(AuthClaimNames.SecurityVersion,u.SecurityVersion.ToString()),new(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString())};
        var jwt=new JwtSecurityToken(config["Jwt:Issuer"]??"CarRental.Api",config["Jwt:Audience"]??"CarRental.Frontend",claims,now.UtcDateTime,expires.UtcDateTime,new SigningCredentials(new SymmetricSecurityKey(SigningKey()),SecurityAlgorithms.HmacSha256));
        return new(new(new JwtSecurityTokenHandler().WriteToken(jwt),expires,profile),raw,session.ExpiresAt);
    }
    public async Task<SessionIssue> LoginAsync(LoginAccountRequest request,CancellationToken ct)
    {
        _=SigningKey();if(request.Password.Length>128)throw new BusinessException("INVALID_CREDENTIALS",401);
        var email=AccountPolicy.Email(request.Email);var found=await users.FindByEmailAsync(email);
        if(found is null)throw new BusinessException("INVALID_CREDENTIALS",401);
        var id=found.Id;db.ChangeTracker.Clear();
        var issued=await uow.ExecuteAsync<SessionIssue?>(async token=>{
            await LockAccount(id,token);var u=await User(id,token);
            if(u.AccountStatus!=AccountStatus.Active||u.LockoutEnd>clock.UtcNow||!string.Equals(u.Email,email,StringComparison.OrdinalIgnoreCase))return null;
            if(!await users.CheckPasswordAsync(u,request.Password)){Check(await users.AccessFailedAsync(u));return null;}
            Check(await users.ResetAccessFailedCountAsync(u));var raw=AccountPolicy.NewToken();var session=NewSession(u,Guid.NewGuid(),clock.UtcNow.AddDays(7),raw);db.AuthSessions.Add(session);await db.SaveChangesAsync(token);
            return await IssueAsync(u,session,raw,token);
        },ct);
        return issued??throw new BusinessException("INVALID_CREDENTIALS",401);
    }
    public async Task<SessionIssue> RefreshAsync(string? raw,CancellationToken ct)
    {
        _=SigningKey();if(raw is null||raw.Length!=64)throw new BusinessException("SESSION_INVALID",401);
        var hash=AccountPolicy.Hash(raw);var candidate=await db.AuthSessions.AsNoTracking().SingleOrDefaultAsync(x=>x.RefreshTokenHash==hash,ct)??throw new BusinessException("SESSION_INVALID",401);
        var issued=await uow.ExecuteAsync<SessionIssue?>(async token=>{
            await LockAccount(candidate.AccountId,token);var old=await db.AuthSessions.SingleAsync(x=>x.Id==candidate.Id,token);var u=await User(old.AccountId,token);var now=clock.UtcNow;
            if(old.RevokedAt!=null){
                if(old.ReplacedBySessionId!=null){var family=await db.AuthSessions.Where(x=>x.FamilyId==old.FamilyId&&x.AccountId==u.Id&&x.RevokedAt==null).ToListAsync(token);foreach(var s in family)s.RevokedAt=now;}
                return null;
            }
            if(old.ExpiresAt<=now||old.SecurityVersion!=u.SecurityVersion||u.AccountStatus!=AccountStatus.Active||u.LockoutEnd>now)return null;
            var next=AccountPolicy.NewToken();var session=NewSession(u,old.FamilyId,old.ExpiresAt,next);db.AuthSessions.Add(session);await db.SaveChangesAsync(token);
            old.RevokedAt=now;old.LastUsedAt=now;old.ReplacedBySessionId=session.Id;return await IssueAsync(u,session,next,token);
        },ct);
        return issued??throw new BusinessException("SESSION_INVALID",401);
    }
    public async Task LogoutAsync(Guid id,Guid sid,bool all,CancellationToken ct)
    {
        await uow.ExecuteAsync(async token=>{
            await LockAccount(id,token);var u=await User(id,token);
            if(all)await stateWriter.RevokeAsync(u,token);
            else {var session=await db.AuthSessions.SingleOrDefaultAsync(x=>x.Id==sid&&x.AccountId==id,token);if(session!=null)session.RevokedAt=clock.UtcNow;}
            return true;
        },ct);
    }
}
