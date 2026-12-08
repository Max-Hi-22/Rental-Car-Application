using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Booking.Infrastructure;
public sealed class BookingNotificationWorker(IServiceScopeFactory scopes,IConfiguration config,ILogger<BookingNotificationWorker> logger):BackgroundService
{
 private const string Consumer="booking-notification-v1";
 private static readonly string[] Types=["BOOKING_STATUS_CHANGED","BOOKING_EXCEPTION_CHANGED","BOOKING_CANCELLED","TRIP_COMPLETED"];
 protected override async Task ExecuteAsync(CancellationToken ct)
 {
  if(!config.GetValue<bool>("Booking:EnableNotificationWorker"))return;
  while(!ct.IsCancellationRequested){try{using var scope=scopes.CreateScope();var db=scope.ServiceProvider.GetRequiredService<AppDbContext>();var ids=await db.OutboxMessages.AsNoTracking().Where(x=>Types.Contains(x.EventType)&&!db.Set<ProcessedEvent>().Any(p=>p.Consumer==Consumer&&p.EventId==x.Id)).OrderBy(x=>x.OccurredAt).ThenBy(x=>x.Id).Select(x=>x.Id).Take(50).ToListAsync(ct);foreach(var id in ids){try{await Process(id,ct);}catch(Exception ex)when(!ct.IsCancellationRequested){logger.LogWarning(ex,"Notification delivery failed for {EventId}",id);}}}catch(Exception ex)when(!ct.IsCancellationRequested){logger.LogWarning(ex,"Notification polling failed");}await Task.Delay(TimeSpan.FromSeconds(10),ct);}
 }
 private async Task Process(Guid id,CancellationToken ct)
 {
  using var scope=scopes.CreateScope();var sp=scope.ServiceProvider;var db=sp.GetRequiredService<AppDbContext>();var now=sp.GetRequiredService<IClock>().UtcNow;
  await sp.GetRequiredService<IUnitOfWork>().ExecuteAsync(async t=>{await sp.GetRequiredService<ISharedLock>().AcquireAsync($"notification:{id:D}",t);if(await db.Set<ProcessedEvent>().AnyAsync(x=>x.Consumer==Consumer&&x.EventId==id,t))return true;var e=await db.OutboxMessages.AsNoTracking().SingleAsync(x=>x.Id==id,t);var b=await db.Set<RentalBooking>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==e.AggregateId,t);if(b is null)throw new InvalidOperationException("Booking event missing aggregate");
   var message=e.EventType switch{"BOOKING_EXCEPTION_CHANGED"=>"Có cập nhật sự cố. Vui lòng kiểm tra chi tiết chuyến thuê.","BOOKING_CANCELLED"=>"Chuyến thuê đã bị hủy. Kiểm tra thông tin thanh toán.","TRIP_COMPLETED"=>"Chuyến thuê đã hoàn thành. Kiểm tra chi tiết chuyến đi.",_=>"Trạng thái yêu cầu thuê đã thay đổi. Vui lòng kiểm tra."};
   foreach(var account in new[]{b.RenterId,b.OwnerId}.Distinct())db.Notifications.Add(new(){RecipientId=account,EventId=id,NotificationType=e.EventType,Title="Cập nhật chuyến thuê",Message=message,EntityType="Booking",EntityId=b.Id,CreatedAt=now});
   db.Set<ProcessedEvent>().Add(new(){Consumer=Consumer,EventId=id,ProcessedAt=now});return true;},ct);
 }
}
