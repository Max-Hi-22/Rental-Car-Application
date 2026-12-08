using System.Security.Claims;
using CarRental.Api.Modules.Booking.Api;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Promotion.Application.Redemption;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace CarRental.Api.Modules.Promotion.Api.Redemption;
[ApiController]
public sealed class PromotionRedemptionController(PromotionRedemptionService service):ControllerBase
{
 private Guid Actor=>Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId),out var id)?id:Guid.Empty;
 [AllowAnonymous,HttpGet("api/v1/promotions/eligible")]
 public async Task<ActionResult<ApiResponse<IReadOnlyList<PromotionSummaryDto>>>> Eligible(Guid vehicleId,DateTimeOffset scheduledStartAt,DateTimeOffset scheduledEndAt,CancellationToken ct)
 {
  try{var data=await service.GetEligiblePromotionsAsync(vehicleId,Actor==Guid.Empty?null:Actor,scheduledStartAt,scheduledEndAt,ct);return Ok(new ApiResponse<IReadOnlyList<PromotionSummaryDto>>(true,"Thành công.",data,[],HttpContext.TraceIdentifier));}
  catch(BookingRequestException ex){return StatusCode(ex.Status,new ApiResponse<IReadOnlyList<PromotionSummaryDto>>(false,"Không thể kiểm tra voucher.",null,[new ApiError(ex.Code,null,"Không thể kiểm tra voucher.")],HttpContext.TraceIdentifier));}
 }
 [Authorize(Roles=RoleNames.VehicleOwner),HttpGet("api/v1/owner/promotions/{promotionId:guid}/redemptions")]
 public Task<ActionResult<ApiResponse<PagedDto<PromotionRedemptionDto>>>> Owner(Guid promotionId,CancellationToken ct,int page=1,int pageSize=20)=>BookingHttp.Execute(this,Actor,()=>service.ListRedemptionsAsync(promotionId,Actor,false,page,pageSize,ct));
 [Authorize(Roles=RoleNames.Admin),HttpGet("api/v1/admin/promotions/{promotionId:guid}/redemptions")]
 public Task<ActionResult<ApiResponse<PagedDto<PromotionRedemptionDto>>>> Admin(Guid promotionId,CancellationToken ct,int page=1,int pageSize=20)=>BookingHttp.Execute(this,Actor,()=>service.ListRedemptionsAsync(promotionId,Actor,true,page,pageSize,ct));
}
