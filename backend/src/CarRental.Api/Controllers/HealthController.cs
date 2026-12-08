using CarRental.Api.Shared.Errors;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Controllers;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    public ActionResult<ApiResponse<HealthDto>> Get()
    {
        var data = new HealthDto(
            "CarRental.Api",
            "Healthy",
            DateTimeOffset.UtcNow
        );

        return Ok(new ApiResponse<HealthDto>(
            true,
            "Backend đang hoạt động.",
            data,
            Array.Empty<ApiError>(),
            HttpContext.TraceIdentifier
        ));
    }
}

public sealed record HealthDto(
    string Service,
    string Status,
    DateTimeOffset Timestamp
);