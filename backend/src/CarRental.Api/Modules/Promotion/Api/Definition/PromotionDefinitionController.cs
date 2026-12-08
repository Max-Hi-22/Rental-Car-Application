using System.Security.Claims;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Promotion.Application.Definition;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Promotion.Api.Definition;

public sealed record PromotionModerationRequest(string? Reason);

[ApiController]
public sealed class PromotionDefinitionController(PromotionDefinitionService service) : ControllerBase
{
    private Guid Actor => Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var id) ? id : Guid.Empty;

    private async Task<ActionResult<ApiResponse<T>>> Execute<T>(Func<Task<T>> action, int status = 200) where T : class
    {
        ActionResult<ApiResponse<T>> Error(int code, string key, string message) => StatusCode(code,
            new ApiResponse<T>(false, message, null, [new ApiError(key, null, message)], HttpContext.TraceIdentifier));
        if (Actor == Guid.Empty) return Error(401, "UNAUTHENTICATED", "Vui lòng đăng nhập.");
        try { return StatusCode(status, new ApiResponse<T>(true, "Thành công.", await action(), [], HttpContext.TraceIdentifier)); }
        catch (BookingRequestException e) { return Error(e.Status, e.Code, e.Status == 503 ? "Dịch vụ phụ thuộc chưa sẵn sàng." : "Không thể thực hiện yêu cầu khuyến mãi."); }
        catch (DbUpdateConcurrencyException) { return Error(409, "VERSION_CONFLICT", "Dữ liệu đã thay đổi. Vui lòng tải lại."); }
        catch (TimeoutException) { Response.Headers["Retry-After"] = "2"; return Error(409, "REQUEST_IN_PROGRESS", "Yêu cầu đang được xử lý."); }
    }

    [Authorize(Roles = RoleNames.VehicleOwner), HttpGet("api/v1/owner/promotions")]
    public Task<ActionResult<ApiResponse<PagedDto<PromotionDefinitionDto>>>> OwnerList(string? q, string? status, string? scope, CancellationToken ct, int page = 1, int pageSize = 20) =>
        Execute(() => service.List(Actor, false, q, status, scope, null, null, page, pageSize, ct));

    [Authorize(Roles = RoleNames.Admin), HttpGet("api/v1/admin/promotions")]
    public Task<ActionResult<ApiResponse<PagedDto<PromotionDefinitionDto>>>> AdminList(string? q, string? status, string? scope, string? fundingSource, Guid? ownerId, CancellationToken ct, int page = 1, int pageSize = 20) =>
        Execute(() => service.List(Actor, true, q, status, scope, fundingSource, ownerId, page, pageSize, ct));

    [Authorize(Roles = RoleNames.VehicleOwner), HttpGet("api/v1/owner/promotions/{promotionId:guid}")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> OwnerDetail(Guid promotionId, CancellationToken ct) => Execute(() => service.Detail(promotionId, Actor, false, ct));

    [Authorize(Roles = RoleNames.Admin), HttpGet("api/v1/admin/promotions/{promotionId:guid}")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> AdminDetail(Guid promotionId, CancellationToken ct) => Execute(() => service.Detail(promotionId, Actor, true, ct));

    [Authorize(Roles = RoleNames.VehicleOwner), HttpPost("api/v1/owner/promotions")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> OwnerCreate(PromotionUpsertRequest request, [FromHeader(Name = "Idempotency-Key")] string? key, CancellationToken ct) =>
        Execute(() => service.Create(Actor, false, request, key, ct), 201);

    [Authorize(Roles = RoleNames.Admin), HttpPost("api/v1/admin/promotions")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> AdminCreate(PromotionUpsertRequest request, [FromHeader(Name = "Idempotency-Key")] string? key, CancellationToken ct) =>
        Execute(() => service.Create(Actor, true, request, key, ct), 201);

    [Authorize(Roles = RoleNames.VehicleOwner), HttpPatch("api/v1/owner/promotions/{promotionId:guid}")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> OwnerUpdate(Guid promotionId, PromotionUpsertRequest request, CancellationToken ct) => Execute(() => service.Update(promotionId, Actor, false, request, ct));

    [Authorize(Roles = RoleNames.Admin), HttpPatch("api/v1/admin/promotions/{promotionId:guid}")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> AdminUpdate(Guid promotionId, PromotionUpsertRequest request, CancellationToken ct) => Execute(() => service.Update(promotionId, Actor, true, request, ct));

    private Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> Change(Guid id, bool admin, PromotionAction action, CancellationToken ct, string? reason = null) =>
        Execute(() => service.ChangeStatus(id, Actor, admin, action, reason, ct));

    [Authorize(Roles = RoleNames.VehicleOwner), HttpPost("api/v1/owner/promotions/{promotionId:guid}/activate")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> OwnerActivate(Guid promotionId, CancellationToken ct) => Change(promotionId, false, PromotionAction.Activate, ct);
    [Authorize(Roles = RoleNames.VehicleOwner), HttpPost("api/v1/owner/promotions/{promotionId:guid}/deactivate")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> OwnerDeactivate(Guid promotionId, CancellationToken ct) => Change(promotionId, false, PromotionAction.Deactivate, ct);
    [Authorize(Roles = RoleNames.VehicleOwner), HttpDelete("api/v1/owner/promotions/{promotionId:guid}")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> OwnerDelete(Guid promotionId, CancellationToken ct) => Change(promotionId, false, PromotionAction.Delete, ct);

    [Authorize(Roles = RoleNames.Admin), HttpPost("api/v1/admin/promotions/{promotionId:guid}/activate")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> AdminActivate(Guid promotionId, CancellationToken ct) => Change(promotionId, true, PromotionAction.Activate, ct);
    [Authorize(Roles = RoleNames.Admin), HttpPost("api/v1/admin/promotions/{promotionId:guid}/deactivate")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> AdminDeactivate(Guid promotionId, CancellationToken ct) => Change(promotionId, true, PromotionAction.Deactivate, ct);
    [Authorize(Roles = RoleNames.Admin), HttpDelete("api/v1/admin/promotions/{promotionId:guid}")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> AdminDelete(Guid promotionId, CancellationToken ct) => Change(promotionId, true, PromotionAction.Delete, ct);
    [Authorize(Roles = RoleNames.Admin), HttpPost("api/v1/admin/promotions/{promotionId:guid}/suspend")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> Suspend(Guid promotionId, PromotionModerationRequest request, CancellationToken ct) => Change(promotionId, true, PromotionAction.Suspend, ct, request.Reason);
    [Authorize(Roles = RoleNames.Admin), HttpPost("api/v1/admin/promotions/{promotionId:guid}/reinstate")]
    public Task<ActionResult<ApiResponse<PromotionDefinitionDto>>> Reinstate(Guid promotionId, PromotionModerationRequest request, CancellationToken ct) => Change(promotionId, true, PromotionAction.Reinstate, ct, request.Reason);
}
