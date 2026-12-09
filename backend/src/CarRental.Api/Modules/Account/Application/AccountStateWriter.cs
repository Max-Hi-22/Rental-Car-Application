using System.Text.Json;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Account.Application;
public sealed class AccountStateWriter(AppDbContext db,AccountEligibilityService eligibility,IClock clock)
{
    // Caller owns the account lock + transaction. Persist new state before deriving history.
    public async Task RecordAsync(ApplicationUser user,Guid? actor,string reason,CancellationToken ct,bool notify=true)
    {
        user.UpdatedAt=clock.UtcNow;
        await db.SaveChangesAsync(ct);
        var state=await eligibility.RequireAsync(user.Id,ct);
        user.VerificationStatus=state.Verification;
        var now=clock.UtcNow;var eventId=Guid.NewGuid();
        db.Add(new AccountStatusHistory{AccountId=user.Id,AccountStatus=user.AccountStatus,VerificationStatus=state.Verification,EffectiveRolesJson=JsonSerializer.Serialize(state.EffectiveRoles),ReasonCode=reason,ActorId=actor,EffectiveAt=now,RecordedAt=now});
        db.AuditLogs.Add(new AuditLog{ActorId=actor,Module="ACCOUNT",Action=reason,EntityType="ACCOUNT",EntityId=user.Id,ReasonCode=reason,OccurredAt=now,RecordedAt=now});
        db.OutboxMessages.Add(new OutboxMessage{Id=eventId,AggregateId=user.Id,EventType="ACCOUNT_ELIGIBILITY_CHANGED",SchemaVersion=1,PayloadJson=JsonSerializer.Serialize(new{accountId=user.Id,effectiveRoles=state.EffectiveRoles,verificationStatus=WireEnum<VerificationStatus>.Format(state.Verification),accountStatus=WireEnum<AccountStatus>.Format(user.AccountStatus),reasonCode=reason}),OccurredAt=now,NextAttemptAt=now});
        if(notify)db.Notifications.Add(new Notification{RecipientId=user.Id,EventId=eventId,NotificationType=reason,Title="Cập nhật tài khoản",Message="Trạng thái tài khoản hoặc hồ sơ đã được cập nhật. Kiểm tra hồ sơ của bạn.",EntityType="ACCOUNT",EntityId=user.Id,CreatedAt=now});
    }
    public async Task RevokeAsync(ApplicationUser user,CancellationToken ct)
    {
        user.SecurityVersion=checked(user.SecurityVersion+1);
        var sessions=await db.AuthSessions.Where(x=>x.AccountId==user.Id&&x.RevokedAt==null).ToListAsync(ct);
        foreach(var session in sessions)session.RevokedAt=clock.UtcNow;
    }
}
