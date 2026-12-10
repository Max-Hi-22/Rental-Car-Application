using System.Security.Claims;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Booking.Api;

[ApiController]
[Authorize(Roles = RoleNames.Renter)]
[Route("api/v1/development/bookings/{bookingId:guid}/trip")]
public sealed class BookingTripSimulationController(BookingTripSimulation simulation, BookingReadService reads) : ControllerBase
{
    private Guid ActorId => Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var id) ? id : Guid.Empty;

    [HttpPost("start")]
    public Task<ActionResult<ApiResponse<BookingDetailDto>>> Start(Guid bookingId, CancellationToken ct) => Run(bookingId, true, ct);

    [HttpPost("complete")]
    public Task<ActionResult<ApiResponse<BookingDetailDto>>> Complete(Guid bookingId, CancellationToken ct) => Run(bookingId, false, ct);

    private Task<ActionResult<ApiResponse<BookingDetailDto>>> Run(Guid id, bool start, CancellationToken ct) =>
        BookingHttp.Execute(this, ActorId, async () =>
        {
            await simulation.RunAsync(id, ActorId, start, ct);
            return await reads.DetailAsync(id, ActorId, false, User.IsInRole(RoleNames.VehicleOwner), ct);
        });
}
