using System.Security.Claims;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Booking.Api;

[ApiController]
[Authorize]
[Route("api/v1/bookings")]
public sealed class BookingsController(BookingRequestService requests, BookingReadService reads) : ControllerBase
{
    private Guid ActorId => Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var id) ? id : Guid.Empty;
    private Task<BookingDetailDto> Detail(Guid id, CancellationToken ct) => reads.DetailAsync(id, ActorId,
        User.IsInRole(RoleNames.Admin), User.IsInRole(RoleNames.VehicleOwner), ct);

    [HttpPost]
    [Authorize(Roles = RoleNames.Renter)]
    public Task<ActionResult<ApiResponse<BookingDetailDto>>> Submit(CreateBookingRequest request, [FromHeader(Name = "Idempotency-Key")] string? key, CancellationToken ct)
        => BookingHttp.Execute(this, ActorId, async () =>
        {
            var result = await requests.SubmitAsync(ActorId, request, key, ct);
            // The command has already committed. A detail read failure must not be interpreted
            // as a rejected submission; the client must retry with the same idempotency key.
            try { return await Detail(result.BookingId, ct); }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                throw new BookingRequestException("BOOKING_COMMITTED_DETAIL_UNAVAILABLE", 503);
            }
        }, 201);

    [HttpGet("my")]
    public Task<ActionResult<ApiResponse<PagedDto<BookingSummaryDto>>>> My([FromQuery] string? bookingStatus,
        [FromQuery] DateTimeOffset? fromDate, [FromQuery] DateTimeOffset? toDate, [FromQuery] string? q,
        CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => BookingHttp.Execute(this, ActorId, () => reads.ListAsync(ActorId, false, null, BookingReadPolicy.ParseStatus(bookingStatus), fromDate, toDate, q, page, pageSize, ct));

    [HttpGet("{bookingId:guid}")]
    public Task<ActionResult<ApiResponse<BookingDetailDto>>> Get(Guid bookingId, CancellationToken ct)
        => BookingHttp.Execute(this, ActorId, () => Detail(bookingId, ct));
}

public sealed record RejectBookingRequest(string? Reason);

[ApiController]
[Authorize]
[Route("api/v1/owner/bookings")]
public sealed class OwnerBookingsController(BookingOwnerService owner, BookingReadService reads) : ControllerBase
{
    private Guid ActorId => Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var id) ? id : Guid.Empty;

    [HttpGet]
    public Task<ActionResult<ApiResponse<PagedDto<BookingSummaryDto>>>> List([FromQuery] Guid? vehicleId,
        [FromQuery] string? bookingStatus, [FromQuery] DateTimeOffset? fromDate, [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? q, CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        => BookingHttp.Execute(this, ActorId, () => reads.ListAsync(ActorId, true, vehicleId, BookingReadPolicy.ParseStatus(bookingStatus), fromDate, toDate, q, page, pageSize, ct));

    [HttpPost("{bookingId:guid}/accept")]
    [Authorize(Roles = RoleNames.VehicleOwner)]
    public Task<ActionResult<ApiResponse<BookingDetailDto>>> Accept(Guid bookingId, [FromHeader(Name = "Idempotency-Key")] string? key, CancellationToken ct)
        => Respond(bookingId, true, null, key, ct);

    [HttpPost("{bookingId:guid}/reject")]
    [Authorize(Roles = RoleNames.VehicleOwner)]
    public Task<ActionResult<ApiResponse<BookingDetailDto>>> Reject(Guid bookingId, RejectBookingRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? key, CancellationToken ct) => Respond(bookingId, false, request.Reason, key, ct);

    private Task<ActionResult<ApiResponse<BookingDetailDto>>> Respond(Guid id, bool accept, string? reason, string? key, CancellationToken ct)
        => BookingHttp.Execute(this, ActorId, async () =>
        {
            await owner.RespondAsync(ActorId, id, accept, reason, key, ct);
            return await reads.DetailAsync(id, ActorId, false, true, ct);
        });
}

internal static class BookingHttp
{
    internal static async Task<ActionResult<ApiResponse<T>>> Execute<T>(ControllerBase controller, Guid actorId, Func<Task<T>> action, int successStatus = 200) where T : class
    {
        ActionResult<ApiResponse<T>> Error(int status, string code, string message) => controller.StatusCode(status,
            new ApiResponse<T>(false, message, null, [new ApiError(code, null, message)], controller.HttpContext.TraceIdentifier));
        if (actorId == Guid.Empty) return Error(401, "UNAUTHENTICATED", "Vui lòng đăng nhập.");
        try
        {
            var data = await action();
            return controller.StatusCode(successStatus, new ApiResponse<T>(true, "Thành công.", data, [], controller.HttpContext.TraceIdentifier));
        }
        catch (BookingRequestException ex) { return Error(ex.Status, ex.Code, ex.Status == 503 ? "Dịch vụ phụ thuộc chưa sẵn sàng." : "Không thể thực hiện yêu cầu đặt xe."); }
        catch (DbUpdateConcurrencyException) { return Error(409, "VERSION_CONFLICT", "Dữ liệu đã thay đổi. Vui lòng thử lại."); }
        catch (TimeoutException) { return Error(409, "REQUEST_IN_PROGRESS", "Yêu cầu đang được xử lý. Vui lòng thử lại."); }
    }
}
