using System.Security.Claims;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace CarRental.Api.Modules.Booking.Api;
[ApiController,Authorize]
public sealed class BookingExceptionsController(BookingExceptionService service):ControllerBase
{
 private Guid Actor=>Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId),out var id)?id:Guid.Empty;
 [HttpGet("api/v1/bookings/{bookingId:guid}/exceptions")] public Task<ActionResult<ApiResponse<IReadOnlyList<BookingExceptionDto>>>> List(Guid bookingId,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.ListAsync(bookingId,Actor,User.IsInRole(RoleNames.Admin),ct));
 [HttpPost("api/v1/bookings/{bookingId:guid}/exceptions")] public Task<ActionResult<ApiResponse<BookingExceptionDto>>> Report(Guid bookingId,ExceptionReportRequest request,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.ReportAsync(bookingId,null,Actor,request,ct),201);
 [HttpPost("api/v1/bookings/{bookingId:guid}/exceptions/{exceptionId:guid}/reports")] public Task<ActionResult<ApiResponse<BookingExceptionDto>>> Append(Guid bookingId,Guid exceptionId,ExceptionReportRequest request,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.ReportAsync(bookingId,exceptionId,Actor,request,ct),201);
 [HttpGet("api/v1/admin/booking-exceptions"),Authorize(Roles=RoleNames.Admin)] public Task<ActionResult<ApiResponse<PagedDto<BookingExceptionDto>>>> AdminList([FromQuery] BookingExceptionStatus? status,[FromQuery] ExceptionType? type,[FromQuery] bool? overdue,CancellationToken ct,int page=1,int pageSize=20)=>BookingHttp.Execute(this,Actor,()=>service.AdminListAsync(status,type,overdue,page,pageSize,ct));
 [HttpPost("api/v1/admin/booking-exceptions/{id:guid}/resolve"),Authorize(Roles=RoleNames.Admin)] public Task<ActionResult<ApiResponse<BookingExceptionDto>>> Resolve(Guid id,ExceptionResolveRequest request,CancellationToken ct)=>BookingHttp.Execute(this,Actor,()=>service.ResolveAsync(id,Actor,request,ct));
 [HttpPost("api/v1/admin/booking-exceptions/{id:guid}/release-safety-block"),Authorize(Roles=RoleNames.Admin)]
 public Task<ActionResult<ApiResponse<BookingExceptionDto>>> ReleaseSafetyBlock(Guid id,SafetyBlockReleaseRequest request,CancellationToken ct)
     =>BookingHttp.Execute(this,Actor,()=>service.ReleaseSafetyBlockAsync(id,Actor,request,ct));
}
