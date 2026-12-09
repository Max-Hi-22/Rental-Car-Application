using System.Security.Claims;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace CarRental.Api.Modules.Booking.Api;
[ApiController]
[Authorize]
[Route("api/v1/bookings/{bookingId:guid}")]
public sealed class BookingCancellationController(BookingCancellationService cancellation, BookingReadService reads) : ControllerBase
{
    private Guid ActorId => Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var id) ? id : Guid.Empty;
    [HttpGet("cancellation-estimate")]
    public Task<ActionResult<ApiResponse<CancellationEstimateDto>>> Estimate(Guid bookingId, CancellationToken ct)
        => BookingHttp.Execute(this, ActorId, () => cancellation.EstimateAsync(bookingId, ActorId, ct));
    [HttpPost("cancel")]
    public Task<ActionResult<ApiResponse<BookingDetailDto>>> Cancel(Guid bookingId, CancelBookingRequest request, CancellationToken ct)
        => BookingHttp.Execute(this, ActorId, async () =>
        {
            await cancellation.CancelAsync(bookingId, ActorId, request, ct);
            return await reads.DetailAsync(bookingId, ActorId, User.IsInRole(RoleNames.Admin), User.IsInRole(RoleNames.VehicleOwner), ct);
        });
}
