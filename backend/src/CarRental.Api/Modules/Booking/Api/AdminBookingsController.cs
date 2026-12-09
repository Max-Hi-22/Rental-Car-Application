using System.Security.Claims;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Booking.Api;

[ApiController]
[Authorize(Roles = RoleNames.Admin)]
[Route("api/v1/admin/bookings")]
public sealed class AdminBookingsController(BookingReadService reads) : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<ApiResponse<PagedDto<BookingSummaryDto>>>> List(
        [FromQuery] string? bookingStatus, [FromQuery] Guid? ownerId, [FromQuery] Guid? renterId,
        [FromQuery] Guid? vehicleId, [FromQuery] string? q, [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate, CancellationToken ct, int page = 1, int pageSize = 20)
    {
        var actor = Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var id) ? id : Guid.Empty;
        return BookingHttp.Execute(this, actor, () => reads.ListAsync(actor, false, vehicleId,
            BookingReadPolicy.ParseStatus(bookingStatus), fromDate, toDate, q, page, pageSize, ct,
            adminView: true, ownerId: ownerId, renterId: renterId));
    }
}
