using System.Security.Claims;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Booking.Api;

[ApiController]
[Authorize(Roles = RoleNames.VehicleOwner)]
[Route("api/v1/owner/bookings/{bookingId:guid}/complete")]
public sealed class BookingReturnController(BookingReturnService returns, BookingReadService reads) : ControllerBase
{
    private Guid Actor => Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var id) ? id : Guid.Empty;

    [HttpPost]
    public Task<ActionResult<ApiResponse<BookingDetailDto>>> Complete(Guid bookingId, ConfirmReturnRequest request, CancellationToken ct)
        => BookingHttp.Execute(this, Actor, async () =>
        {
            await returns.ConfirmAsync(bookingId, Actor, request, ct);
            return await reads.DetailAsync(bookingId, Actor, false, true, ct);
        });
}
