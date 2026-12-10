using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Booking.Application;
public sealed record ExceptionReportRequest(ExceptionType ExceptionType,string? Reason);
public sealed record SafetyBlockReleaseRequest(string? Reason, DateTimeOffset KnownSafeAt);
public sealed record ExceptionResolveRequest(ExceptionResolution Resolution,string? ResolutionReason,bool? SafeVehicleAvailable,DateTimeOffset? KnownTripEndAt,string? Version);
public sealed record ExceptionReportDto(Guid ReportId,Guid? ReporterId,ExceptionType ExceptionType,string Reason,DateTimeOffset CreatedAt);
public sealed record BookingExceptionDto(Guid ExceptionId,Guid BookingId,ExceptionType ExceptionType,BookingExceptionStatus ExceptionStatus,bool IsBlocking,DateTimeOffset OpenedAt,DateTimeOffset? ResolvedAt,ExceptionResolution? Resolution,string? ResolutionReason,string Version,IReadOnlyList<ExceptionReportDto> Reports, bool HasActiveSafetyBlock);
public static class ExceptionPolicy
{
 public static bool CanReport(BookingStatus status,DateTimeOffset? completed,DateTimeOffset now)=>status is BookingStatus.Accepted or BookingStatus.Confirmed or BookingStatus.InProgress || status==BookingStatus.Completed&&completed.HasValue&&now>=completed.Value&&now<=completed.Value.AddHours(24);
 public static bool ActorCanReport(ExceptionType type,bool owner,DateTimeOffset now,DateTimeOffset start)=>type switch{ExceptionType.RenterNoShow=>owner&&now>=start,ExceptionType.OwnerNoShow=>!owner&&now>=start,ExceptionType.CollateralUnavailable=>false,ExceptionType.CollateralNotReturned=>!owner,ExceptionType.VehicleMismatch=>true,_=>Enum.IsDefined(type)};
 public static string Reason(string? text){var s=text?.Trim();if(s is null||s.Length<10||s.Length>1000)throw new BookingRequestException("INVALID_EXCEPTION_REASON",400);return s;}
}
public sealed class BookingExceptionService(AppDbContext db,BookingLifecycleStore store,IUnitOfWork uow,IClock clock, IServiceProvider? services = null)
{
 private async Task<BookingExceptionDto> Read(Guid id,CancellationToken ct){var e=await db.Set<BookingException>().AsNoTracking().SingleAsync(x=>x.Id==id,ct);var reports=await db.Set<BookingExceptionReport>().AsNoTracking().Where(x=>x.ExceptionId==id).OrderBy(x=>x.CreatedAt).ThenBy(x=>x.Id).Select(x=>new ExceptionReportDto(x.Id,x.ReporterId,x.ExceptionType,x.Reason,x.CreatedAt)).ToListAsync(ct);return new(e.Id,e.BookingId,e.ExceptionType,e.ExceptionStatus,e.IsBlocking,e.OpenedAt,e.ResolvedAt,e.Resolution,e.ResolutionReason,Convert.ToBase64String(e.Version),reports,await db.Set<VehicleSafetyBlock>().AnyAsync(x=>x.ExceptionId==e.Id&&x.ReleasedAt==null,ct));}
 public async Task<IReadOnlyList<BookingExceptionDto>> ListAsync(Guid bookingId,Guid actor,bool admin,CancellationToken ct){var b=await store.FindAsync(bookingId,ct);if(!BookingReadPolicy.CanView(b,actor,admin))throw new BookingRequestException("BOOKING_NOT_FOUND",404);var ids=await db.Set<BookingException>().AsNoTracking().Where(x=>x.BookingId==bookingId).OrderByDescending(x=>x.OpenedAt).Select(x=>x.Id).ToListAsync(ct);var result=new List<BookingExceptionDto>();foreach(var id in ids)result.Add(await Read(id,ct));return result;}
 public async Task<PagedDto<BookingExceptionDto>> AdminListAsync(BookingExceptionStatus? status,ExceptionType? type,bool? overdue,int page,int pageSize,CancellationToken ct){if(page<1||page>1000000||pageSize<1||pageSize>50)throw new BookingRequestException("INVALID_PAGE",400);var q=db.Set<BookingException>().AsNoTracking().AsQueryable();if(status.HasValue)q=q.Where(x=>x.ExceptionStatus==status.Value);if(type.HasValue)q=q.Where(x=>x.ExceptionType==type.Value);if(overdue==true){var cutoff=clock.UtcNow.AddHours(-24);q=q.Where(x=>x.ExceptionStatus==BookingExceptionStatus.Open&&x.OpenedAt<=cutoff);}var n=await q.CountAsync(ct);var ids=await q.OrderByDescending(x=>x.OpenedAt).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).Select(x=>x.Id).ToListAsync(ct);var result=new List<BookingExceptionDto>();foreach(var id in ids)result.Add(await Read(id,ct));return new(result,page,pageSize,n,(int)Math.Ceiling(n/(double)pageSize));}
 public async Task<BookingExceptionDto> ReportAsync(Guid bookingId,Guid? exceptionId,Guid actor,ExceptionReportRequest request,CancellationToken ct)
 {
  var reason=ExceptionPolicy.Reason(request.Reason);var candidate=await store.FindAsync(bookingId,ct);if(!BookingReadPolicy.CanView(candidate,actor,false))throw new BookingRequestException("BOOKING_NOT_FOUND",404);
  var id=await uow.ExecuteAsync(async t=>{await store.LockVehicleAsync(candidate,t);await store.LockIdsAsync("booking",[bookingId],t);var b=await store.LoadAsync(candidate,t);var now=clock.UtcNow;
   if(!ExceptionPolicy.CanReport(b.BookingStatus,b.CompletedAt,now)||!ExceptionPolicy.ActorCanReport(request.ExceptionType,actor==b.OwnerId,now,b.ScheduledStartAt)|| request.ExceptionType==ExceptionType.VehicleMismatch && (b.ConfirmedAt is null || now>b.ScheduledStartAt) || request.ExceptionType==ExceptionType.TripEarlyEnd && b.BookingStatus!=BookingStatus.InProgress || request.ExceptionType==ExceptionType.TripOverdue && now<b.ScheduledEndAt)throw new BookingRequestException("EXCEPTION_REPORT_NOT_ALLOWED",409);
   var e=await db.Set<BookingException>().SingleOrDefaultAsync(x=>x.BookingId==bookingId&&x.ExceptionStatus==BookingExceptionStatus.Open,t);
   if(request.ExceptionType==ExceptionType.VehicleDamage && b.BookingStatus is not (BookingStatus.InProgress or BookingStatus.Completed)) throw new BookingRequestException("EXCEPTION_REPORT_NOT_ALLOWED",409);
   if(request.ExceptionType==ExceptionType.CollateralNotReturned && b.BookingStatus!=BookingStatus.Completed &&
       !(b.BookingStatus==BookingStatus.InProgress && (b.ReturnReadyAt.HasValue || now>=b.ScheduledEndAt))) throw new BookingRequestException("EXCEPTION_REPORT_NOT_ALLOWED",409);
   if(exceptionId.HasValue&&(e is null||e.Id!=exceptionId.Value))throw new BookingRequestException("EXCEPTION_NOT_OPEN",409);
   if(e is null){e=new BookingException{Id=Guid.NewGuid(),BookingId=b.Id,ExceptionType=request.ExceptionType,ExceptionStatus=BookingExceptionStatus.Open,IsBlocking=true,OpenedAt=now};db.Set<BookingException>().Add(e);}else e.IsBlocking=true;
   // A collateral-only complaint is financial, not evidence of an unsafe vehicle.
   if(request.ExceptionType!=ExceptionType.CollateralNotReturned) await store.EnsureSafetyBlockAsync(b,e.Id,now,t);
   db.Set<BookingExceptionReport>().Add(new(){Id=Guid.NewGuid(),ExceptionId=e.Id,ReporterId=actor,ExceptionType=request.ExceptionType,Reason=reason,CreatedAt=now});
   store.Event(b.Id,"BOOKING_EXCEPTION_CHANGED",new{bookingId=b.Id,exceptionId=e.Id,isBlocking=true,resolution=(string?)null,version=b.StateVersion},now);return e.Id;},ct);return await Read(id,ct);
 }
 public async Task<BookingExceptionDto> ReleaseSafetyBlockAsync(Guid id,Guid actor,SafetyBlockReleaseRequest request,CancellationToken ct)
 {
  var reason=ExceptionPolicy.Reason(request.Reason);
  var source=await db.Set<BookingException>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new BookingRequestException("EXCEPTION_NOT_FOUND",404);
  var candidate=await store.FindAsync(source.BookingId,ct);
  await uow.ExecuteAsync(async t=>{
   await store.LockVehicleAsync(candidate,t);
   await store.LockIdsAsync("booking",[candidate.Id],t);
   var b=await store.LoadAsync(candidate,t);
   await store.ReleaseSafetyBlockAsync(b,id,actor,reason,request.KnownSafeAt,clock.UtcNow,t);
   return true;
  },ct);
  return await Read(id,ct);
 }
 public async Task<BookingExceptionDto> ResolveAsync(Guid id,Guid actor,ExceptionResolveRequest request,CancellationToken ct)
 {
  var reason=ExceptionPolicy.Reason(request.ResolutionReason);var source=await db.Set<BookingException>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct)??throw new BookingRequestException("EXCEPTION_NOT_FOUND",404);var candidate=await store.FindAsync(source.BookingId,ct);
  await uow.ExecuteAsync(async t=>{await store.LockVehicleAsync(candidate,t);await store.LockIdsAsync("booking",[candidate.Id],t);var b=await store.LoadAsync(candidate,t);var e=await db.Set<BookingException>().SingleAsync(x=>x.Id==id,t);var now=clock.UtcNow;
   if(e.ExceptionStatus!=BookingExceptionStatus.Open)throw new BookingRequestException("EXCEPTION_NOT_OPEN",409);ReviewPolicy.Version(e.Version,request.Version);
   // Legacy collateral-only resolution is not a supported new decision in v0.2.2.
   if(request.Resolution==ExceptionResolution.CancelRenterFault)throw new BookingRequestException("EXCEPTION_RESOLUTION_NOT_ALLOWED",409);
   // No-trip corrections require Payment's explicit exception estimate contract. Do not guess a fee.
   if(request.Resolution is not (ExceptionResolution.Dismiss or ExceptionResolution.CompleteTrip or ExceptionResolution.ContinueTrip))throw new BookingRequestException("EXCEPTION_FINANCIAL_RESOLUTION_NOT_READY",503);
   var collateralOnly=e.ExceptionType==ExceptionType.CollateralNotReturned &&
       !await db.Set<VehicleSafetyBlock>().AnyAsync(x=>x.ExceptionId==id&&x.ReleasedAt==null,t);
   if(!collateralOnly && request.SafeVehicleAvailable!=true)throw new BookingRequestException("SAFE_AVAILABILITY_NOT_CONFIRMED",409);
   if(request.Resolution==ExceptionResolution.ContinueTrip && (b.BookingStatus!=BookingStatus.InProgress||now>=b.ScheduledEndAt))throw new BookingRequestException("EXCEPTION_CONTINUE_NOT_ALLOWED",409);
   if(request.Resolution==ExceptionResolution.Dismiss && b.BookingStatus==BookingStatus.InProgress && now>=b.ScheduledEndAt)throw new BookingRequestException("EXCEPTION_END_CONFIRMATION_REQUIRED",409);
   if(request.Resolution==ExceptionResolution.CompleteTrip && b.TripFlowVersion>=2)
   {
    if(b.BookingStatus!=BookingStatus.InProgress) throw new BookingRequestException("EXCEPTION_END_INVALID",409);
    await store.LockIdsAsync("payment",[b.Id],t);
    var payment=services?.GetService<IPaymentBookingService>()??throw new BookingRequestException("DEPENDENCY_UNAVAILABLE",503);
    if(!TripReturnPolicy.FullyPaid(b,await payment.GetPaymentSummaryAsync(b.Id,t))) throw new BookingRequestException("BOOKING_PAYMENT_NOT_ELIGIBLE",409);
   }
   if(request.Resolution==ExceptionResolution.CompleteTrip){if(b.BookingStatus is not (BookingStatus.Confirmed or BookingStatus.InProgress)||request.KnownTripEndAt is not DateTimeOffset end||end<=b.ScheduledStartAt||end>now||b.StartedAt.HasValue&&end<b.StartedAt.Value)throw new BookingRequestException("EXCEPTION_END_INVALID",409);
    if(b.BookingStatus==BookingStatus.Confirmed){b.StartedAt=b.ScheduledStartAt;store.Transition(b,BookingStatus.InProgress,TransitionSource.AdminException,"ADMIN_CONFIRMED_TRIP",b.ScheduledStartAt,now,actor,reason);}
    b.CompletedAt=end;store.Transition(b,BookingStatus.Completed,TransitionSource.AdminException,"ADMIN_COMPLETED_TRIP",end,now,actor,reason);
    var r=await store.ReservationAsync(b.Id,t);if(r is null||r.ReservationStatus==ReservationStatus.Released)throw new BookingRequestException("RESERVATION_NOT_FOUND",409);var until=BookingRules.BlockedUntil(end);if(until>r.BlockedUntilAt)r.BlockedUntilAt=until;
    store.Event(b.Id,"TRIP_COMPLETED",new{bookingId=b.Id,completedAt=b.CompletedAt,transitionSource=TransitionSource.AdminException,version=b.StateVersion},now);
   }
   await store.ReleaseSafetyBlockAsync(b,id,actor,reason,request.Resolution==ExceptionResolution.CompleteTrip?request.KnownTripEndAt!.Value:now,now,t,required:false);
   e.ExceptionStatus=request.Resolution==ExceptionResolution.Dismiss?BookingExceptionStatus.Dismissed:BookingExceptionStatus.Resolved;e.IsBlocking=false;e.ResolvedAt=now;e.ResolvedById=actor;e.Resolution=request.Resolution;e.ResolutionReason=reason;
   db.AuditLogs.Add(new(){ActorId=actor,Module="Booking",Action="RESOLVE_EXCEPTION",EntityType="BookingException",EntityId=id,ReasonCode=WireEnum<ExceptionResolution>.Format(request.Resolution),OccurredAt=now,RecordedAt=now});
   store.Event(b.Id,"BOOKING_EXCEPTION_CHANGED",new{bookingId=b.Id,exceptionId=id,isBlocking=false,resolution=request.Resolution,version=b.StateVersion},now);return true;},ct);return await Read(id,ct);
 }
}
