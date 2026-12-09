using System.Security.Claims;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace CarRental.Api.Modules.Booking.Api;
[ApiController,Authorize]
public sealed class BookingReviewsController(BookingReviewService service):ControllerBase
{
 private Guid Actor=>Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId),out var id)?id:Guid.Empty;
 [HttpGet("api/v1/bookings/{id:guid}/review")] public Task<ActionResult<ApiResponse<PrivateReviewDto>>> Get(Guid id,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.GetAsync(id,Actor,User.IsInRole(RoleNames.Admin),ct));
 [HttpPost("api/v1/bookings/{id:guid}/review"),Authorize(Roles=RoleNames.Renter)] public Task<ActionResult<ApiResponse<PrivateReviewDto>>> Create(Guid id,ReviewWriteRequest request,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.WriteAsync(id,Actor,"CREATE",request,ct),201);
 [HttpPatch("api/v1/bookings/{id:guid}/review")] public Task<ActionResult<ApiResponse<PrivateReviewDto>>> Edit(Guid id,ReviewWriteRequest request,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.WriteAsync(id,Actor,"UPDATE",request,ct));
 [HttpDelete("api/v1/bookings/{id:guid}/review")] public Task<ActionResult<ApiResponse<PrivateReviewDto>>> Delete(Guid id,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.WriteAsync(id,Actor,"DELETE",null,ct));
 [HttpPost("api/v1/owner/reviews/{id:guid}/reply"),Authorize(Roles=RoleNames.VehicleOwner)] public Task<ActionResult<ApiResponse<PrivateReviewDto>>> Reply(Guid id,ReplyWriteRequest request,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.ReplyAsync(id,Actor,"CREATE",request,ct),201);
 [HttpPatch("api/v1/owner/reviews/{id:guid}/reply"),Authorize(Roles=RoleNames.VehicleOwner)] public Task<ActionResult<ApiResponse<PrivateReviewDto>>> EditReply(Guid id,ReplyWriteRequest request,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.ReplyAsync(id,Actor,"UPDATE",request,ct));
 [HttpDelete("api/v1/owner/reviews/{id:guid}/reply"),Authorize(Roles=RoleNames.VehicleOwner)] public Task<ActionResult<ApiResponse<PrivateReviewDto>>> DeleteReply(Guid id,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.ReplyAsync(id,Actor,"DELETE",null,ct));
 [HttpGet("api/v1/admin/reviews"),Authorize(Roles=RoleNames.Admin)] public Task<ActionResult<ApiResponse<PagedDto<PrivateReviewDto>>>> AdminList([FromQuery] ReviewModerationStatus? moderationStatus,[FromQuery] Guid? vehicleId,CancellationToken ct,int page=1,int pageSize=20)=>BookingHttp.Execute(this,Actor,()=>service.AdminListAsync(moderationStatus,vehicleId,page,pageSize,ct));
 [HttpPost("api/v1/admin/reviews/{id:guid}/hide"),Authorize(Roles=RoleNames.Admin)] public Task<ActionResult<ApiResponse<PrivateReviewDto>>> Hide(Guid id,ReviewModerationRequest request,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.ModerateAsync(id,Actor,true,request,ct));
 [HttpPost("api/v1/admin/reviews/{id:guid}/restore"),Authorize(Roles=RoleNames.Admin)] public Task<ActionResult<ApiResponse<PrivateReviewDto>>> Restore(Guid id,ReviewModerationRequest request,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.ModerateAsync(id,Actor,false,request,ct));
}
