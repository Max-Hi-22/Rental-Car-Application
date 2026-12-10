using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Account.Api;
public sealed record AccountNotificationDto(Guid NotificationId,string NotificationType,string Title,string Message,string? EntityType,Guid? EntityId,DateTimeOffset? ReadAt,DateTimeOffset CreatedAt);
[ApiController,Route("api/v1/notifications"),Authorize]
public sealed class NotificationsController(AppDbContext db,IClock clock):AccountApiBase
{
    [HttpGet] public async Task<IActionResult> List(bool unreadOnly=false,int page=1,int pageSize=20,CancellationToken ct=default)
    {
        if(page is <1 or >100000||pageSize is <1 or >50)throw new BusinessException("VALIDATION_ERROR",400);
        var actor=Actor;var query=db.Notifications.AsNoTracking().Where(x=>x.RecipientId==actor);if(unreadOnly)query=query.Where(x=>x.ReadAt==null);var total=await query.CountAsync(ct);
        var rows=await query.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).Select(x=>new AccountNotificationDto(x.Id,x.NotificationType,x.Title,x.Message,x.EntityType,x.EntityId,x.ReadAt,x.CreatedAt)).ToListAsync(ct);return Success(new PagedDto<AccountNotificationDto>(rows,page,pageSize,total,(int)Math.Ceiling((double)total/pageSize)));
    }
    [HttpPost("{notificationId:guid}/read")] public async Task<IActionResult> Read(Guid notificationId,CancellationToken ct){var actor=Actor;var count=await db.Notifications.Where(x=>x.Id==notificationId&&x.RecipientId==actor&&x.ReadAt==null).ExecuteUpdateAsync(x=>x.SetProperty(n=>n.ReadAt,clock.UtcNow),ct);if(count==0&&!await db.Notifications.AnyAsync(x=>x.Id==notificationId&&x.RecipientId==actor,ct))throw new BusinessException("NOTIFICATION_NOT_FOUND",404);return Done();}
    [HttpPost("read-all")] public async Task<IActionResult> ReadAll(CancellationToken ct){var actor=Actor;await db.Notifications.Where(x=>x.RecipientId==actor&&x.ReadAt==null).ExecuteUpdateAsync(x=>x.SetProperty(n=>n.ReadAt,clock.UtcNow),ct);return Done();}
}
