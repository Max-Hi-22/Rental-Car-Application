using System.Text.Json;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Booking.Application;
public sealed record ReviewWriteRequest(int Rating,string? Comment,string? Version);
public sealed record ReplyWriteRequest(string? Comment,string? Version);
public sealed record ReviewModerationRequest(string? Reason,string? Target);
public sealed record PrivateReviewDto(Guid ReviewId,Guid BookingId,int Rating,string? Comment,ReviewModerationStatus ModerationStatus,DateTimeOffset? DeletedAt,string Version,PrivateReplyDto? Reply);
public sealed record PrivateReplyDto(Guid ReplyId,string Comment,ReviewModerationStatus ModerationStatus,DateTimeOffset? DeletedAt,string Version);
public static class ReviewPolicy
{
 public static bool Eligible(BookingStatus status,bool blocked)=>status==BookingStatus.Completed&&!blocked;
 public static string? Text(string? text,bool required=false){var v=text?.Trim();if(v?.Length>1000 || required&&string.IsNullOrWhiteSpace(v))throw new BookingRequestException("INVALID_REVIEW_TEXT",400);return string.IsNullOrEmpty(v)?null:v;}
 public static void Rating(int n){if(n<1||n>5)throw new BookingRequestException("INVALID_RATING",400);}
 public static void Version(byte[] actual,string? supplied){if(string.IsNullOrEmpty(supplied)||Convert.ToBase64String(actual)!=supplied)throw new BookingRequestException("VERSION_CONFLICT",409);}
}
public sealed class BookingReviewService(AppDbContext db,BookingLifecycleStore store,IUnitOfWork uow,IClock clock):IReviewSummaryReader
{
 private IQueryable<VehicleReview> Public(Guid identity)=>db.Set<VehicleReview>().AsNoTracking().Where(r=>r.VehicleIdentityId==identity && r.DeletedAt==null && r.ModerationStatus==ReviewModerationStatus.Visible && db.Set<RentalBooking>().Any(b=>b.Id==r.BookingId&&b.BookingStatus==BookingStatus.Completed)&&!db.Set<BookingException>().Any(e=>e.BookingId==r.BookingId&&e.ExceptionStatus==BookingExceptionStatus.Open&&e.IsBlocking));
 private static void Page(int page,int size){if(page<1||page>1000000||size<1||size>50)throw new BookingRequestException("INVALID_PAGE",400);}
 public async Task<RatingSummaryDto> GetRatingSummaryAsync(Guid vehicleIdentityId,CancellationToken ct){var q=Public(vehicleIdentityId);var n=await q.CountAsync(ct);return new(n==0?null:await q.AverageAsync(x=>(decimal?)x.Rating,ct),n);}
 public async Task<PagedDto<ReviewDto>> GetPublicReviewsAsync(Guid vehicleIdentityId,int page,int pageSize,CancellationToken ct)
 {
  Page(page,pageSize);var q=Public(vehicleIdentityId);var count=await q.CountAsync(ct);var rows=await q.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);
  var ids=rows.Select(x=>x.Id).ToArray();var replies=await db.Set<VehicleReviewReply>().AsNoTracking().Where(x=>ids.Contains(x.ReviewId)&&x.DeletedAt==null&&x.ModerationStatus==ReviewModerationStatus.Visible).ToDictionaryAsync(x=>x.ReviewId,ct);
  // Public aliases deliberately do not disclose account IDs, phone or email.
  var result=rows.Select(r=>new ReviewDto(r.Id,r.VehicleIdentityId,r.Rating,r.Comment,"Khách thuê",r.CreatedAt,r.UpdatedAt,replies.TryGetValue(r.Id,out var reply)?new ReviewReplyDto(reply.Id,"Chủ xe",reply.Comment,reply.UpdatedAt):null)).ToList();
  return new(result,page,pageSize,count,(int)Math.Ceiling(count/(double)pageSize));
 }
 private async Task<PrivateReviewDto> Read(Guid id,CancellationToken ct)
 {
  var r=await db.Set<VehicleReview>().AsNoTracking().SingleOrDefaultAsync(x=>x.BookingId==id,ct)??throw new BookingRequestException("REVIEW_NOT_FOUND",404);
  var reply=await db.Set<VehicleReviewReply>().AsNoTracking().SingleOrDefaultAsync(x=>x.ReviewId==r.Id,ct);
  return new(r.Id,r.BookingId,r.Rating,r.Comment,r.ModerationStatus,r.DeletedAt,Convert.ToBase64String(r.Version),reply is null?null:new(reply.Id,reply.Comment,reply.ModerationStatus,reply.DeletedAt,Convert.ToBase64String(reply.Version)));
 }
 public async Task<PrivateReviewDto> GetAsync(Guid id,Guid actor,bool admin,CancellationToken ct){var b=await store.FindAsync(id,ct);if(!BookingReadPolicy.CanView(b,actor,admin))throw new BookingRequestException("BOOKING_NOT_FOUND",404);return await Read(id,ct);}
 public async Task<PagedDto<PrivateReviewDto>> AdminListAsync(ReviewModerationStatus? status,Guid? vehicleId,int page,int pageSize,CancellationToken ct)
 {
  Page(page,pageSize);var q=db.Set<VehicleReview>().AsNoTracking().AsQueryable();if(status.HasValue)q=q.Where(x=>x.ModerationStatus==status.Value);if(vehicleId.HasValue)q=q.Where(x=>x.VehicleId==vehicleId.Value);var n=await q.CountAsync(ct);
  var ids=await q.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).Select(x=>x.BookingId).ToListAsync(ct);var rows=new List<PrivateReviewDto>();foreach(var id in ids)rows.Add(await Read(id,ct));return new(rows,page,pageSize,n,(int)Math.Ceiling(n/(double)pageSize));
 }
 private void History(Guid review,Guid? reply,Guid actor,string action,object? before,object? after,string? reason=null)=>db.Set<ReviewHistory>().Add(new(){ReviewId=review,ReplyId=reply,ActorId=actor,Action=action,BeforeJson=before is null?null:JsonSerializer.Serialize(before),AfterJson=after is null?null:JsonSerializer.Serialize(after),Reason=reason,RecordedAt=clock.UtcNow});
 private async Task<RentalBooking> Lock(RentalBooking candidate,CancellationToken ct){await store.LockVehicleAsync(candidate,ct);await store.LockIdsAsync("booking",[candidate.Id],ct);return await store.LoadAsync(candidate,ct);}
 public async Task<PrivateReviewDto> WriteAsync(Guid id,Guid actor,string action,ReviewWriteRequest? request,CancellationToken ct)
 {
  var candidate=await store.FindAsync(id,ct);if(actor!=candidate.RenterId||actor==Guid.Empty)throw new BookingRequestException("BOOKING_NOT_FOUND",404);
  await uow.ExecuteAsync(async t=>{var b=await Lock(candidate,t);var r=await db.Set<VehicleReview>().SingleOrDefaultAsync(x=>x.BookingId==id,t);var now=clock.UtcNow;
   if(action=="DELETE"){if(r is null)throw new BookingRequestException("REVIEW_NOT_FOUND",404);if(r.DeletedAt!=null)return true;History(r.Id,null,actor,action,new{r.DeletedAt},new{DeletedAt=now});r.DeletedAt=now;r.UpdatedAt=now;return true;}
   if(!ReviewPolicy.Eligible(b.BookingStatus,await store.BlockedAsync(id,t)))throw new BookingRequestException("REVIEW_NOT_ELIGIBLE",409);
   if(request is null)throw new BookingRequestException("INVALID_REVIEW",400);ReviewPolicy.Rating(request.Rating);var text=ReviewPolicy.Text(request.Comment);
   if(action=="CREATE"){if(r is not null)throw new BookingRequestException("REVIEW_ALREADY_EXISTS",409);r=new VehicleReview{BookingId=id,VehicleIdentityId=b.VehicleIdentityId,VehicleId=b.VehicleId,RenterId=actor,OwnerId=b.OwnerId,Rating=request.Rating,Comment=text,ModerationStatus=ReviewModerationStatus.Visible,CreatedAt=now,UpdatedAt=now};db.Set<VehicleReview>().Add(r);History(r.Id,null,actor,action,null,new{r.Rating,r.Comment});store.Event(b.Id,"REVIEW_CREATED",new{bookingId=b.Id,reviewId=r.Id},now);}
   else{if(r is null||r.DeletedAt!=null)throw new BookingRequestException("REVIEW_NOT_FOUND",404);ReviewPolicy.Version(r.Version,request.Version);History(r.Id,null,actor,action,new{r.Rating,r.Comment},new{request.Rating,Comment=text});r.Rating=request.Rating;r.Comment=text;r.UpdatedAt=now;}
   return true;},ct);return await Read(id,ct);
 }
 public async Task<PrivateReviewDto> ReplyAsync(Guid reviewId,Guid actor,string action,ReplyWriteRequest? request,CancellationToken ct)
 {
  var source=await db.Set<VehicleReview>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==reviewId,ct)??throw new BookingRequestException("REVIEW_NOT_FOUND",404);var candidate=await store.FindAsync(source.BookingId,ct);if(candidate.OwnerId!=actor||actor==Guid.Empty)throw new BookingRequestException("REVIEW_NOT_FOUND",404);
  await uow.ExecuteAsync(async t=>{var b=await Lock(candidate,t);var r=await db.Set<VehicleReview>().SingleAsync(x=>x.Id==reviewId,t);var reply=await db.Set<VehicleReviewReply>().SingleOrDefaultAsync(x=>x.ReviewId==reviewId,t);var now=clock.UtcNow;
   if(action=="DELETE"){if(reply is null)throw new BookingRequestException("REPLY_NOT_FOUND",404);if(reply.DeletedAt!=null)return true;History(r.Id,reply.Id,actor,action,new{reply.DeletedAt},new{DeletedAt=now});reply.DeletedAt=now;reply.UpdatedAt=now;return true;}
   if(r.DeletedAt!=null||r.ModerationStatus!=ReviewModerationStatus.Visible||!ReviewPolicy.Eligible(b.BookingStatus,await store.BlockedAsync(b.Id,t)))throw new BookingRequestException("REVIEW_NOT_ELIGIBLE",409);
   var text=ReviewPolicy.Text(request?.Comment,true)!;
   if(action=="CREATE"){if(reply is not null)throw new BookingRequestException("REPLY_ALREADY_EXISTS",409);reply=new VehicleReviewReply{ReviewId=reviewId,OwnerId=actor,Comment=text,ModerationStatus=ReviewModerationStatus.Visible,CreatedAt=now,UpdatedAt=now};db.Set<VehicleReviewReply>().Add(reply);History(r.Id,reply.Id,actor,action,null,new{reply.Comment});store.Event(b.Id,"REVIEW_REPLY_CREATED",new{bookingId=b.Id,reviewId=r.Id},now);}
   else{if(reply is null||reply.DeletedAt!=null)throw new BookingRequestException("REPLY_NOT_FOUND",404);ReviewPolicy.Version(reply.Version,request?.Version);History(r.Id,reply.Id,actor,action,new{reply.Comment},new{Comment=text});reply.Comment=text;reply.UpdatedAt=now;}return true;},ct);return await Read(candidate.Id,ct);
 }
 public async Task<PrivateReviewDto> ModerateAsync(Guid reviewId,Guid actor,bool hide,ReviewModerationRequest request,CancellationToken ct)
 {
  var reason=ReviewPolicy.Text(request.Reason,true)!;if(request.Target is not ("REVIEW" or "REPLY"))throw new BookingRequestException("INVALID_REVIEW_TARGET",400);
  var source=await db.Set<VehicleReview>().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==reviewId,ct)??throw new BookingRequestException("REVIEW_NOT_FOUND",404);var candidate=await store.FindAsync(source.BookingId,ct);
  await uow.ExecuteAsync(async t=>{var b=await Lock(candidate,t);var r=await db.Set<VehicleReview>().SingleAsync(x=>x.Id==reviewId,t);if(r.DeletedAt!=null||!hide&&!ReviewPolicy.Eligible(b.BookingStatus,await store.BlockedAsync(b.Id,t)))throw new BookingRequestException("REVIEW_NOT_ELIGIBLE",409);
   var next=hide?ReviewModerationStatus.Hidden:ReviewModerationStatus.Visible;var now=clock.UtcNow;
   if(request.Target=="REVIEW"){if(r.ModerationStatus==next)return true;History(r.Id,null,actor,hide?"HIDE":"RESTORE",new{r.ModerationStatus},new{ModerationStatus=next},reason);r.ModerationStatus=next;r.HiddenReason=hide?reason:null;r.UpdatedAt=now;}
   else{var reply=await db.Set<VehicleReviewReply>().SingleOrDefaultAsync(x=>x.ReviewId==r.Id,t)??throw new BookingRequestException("REPLY_NOT_FOUND",404);if(reply.DeletedAt!=null)throw new BookingRequestException("REPLY_NOT_FOUND",404);if(reply.ModerationStatus==next)return true;History(r.Id,reply.Id,actor,hide?"HIDE":"RESTORE",new{reply.ModerationStatus},new{ModerationStatus=next},reason);reply.ModerationStatus=next;reply.HiddenReason=hide?reason:null;reply.UpdatedAt=now;}return true;},ct);return await Read(candidate.Id,ct);
 }
}
