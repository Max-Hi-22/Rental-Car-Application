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
[Route("api/v1/bookings/quotes")]
public sealed class BookingQuotesController(BookingRequestService service) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<ApiResponse<RentalQuoteDto>>> Create(QuoteRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var renterId)) return Unauthorized();
        try
        {
            var quote = await service.QuoteAsync(renterId, request, ct);
            return Ok(new ApiResponse<RentalQuoteDto>(true, "Báo giá thành công.", quote, [], HttpContext.TraceIdentifier));
        }
        catch (BookingRequestException ex)
        {
            var message = ex.Status == 503 ? "Dịch vụ phụ thuộc chưa sẵn sàng." : "Không thể tạo báo giá.";
            return StatusCode(ex.Status, new ApiResponse<RentalQuoteDto>(false, message, null,
                [new ApiError(ex.Code, null, message)], HttpContext.TraceIdentifier));
        }
    }
}
