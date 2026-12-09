using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Controllers;
[ApiController]
[Route("api/v1/health/database")]
public sealed class DatabaseHealthController(AppDbContext db, IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment()) return NotFound();
        var connected = await db.Database.CanConnectAsync(cancellationToken);
        return StatusCode(connected ? 200 : 503, new ApiResponse<object>(connected,
            connected ? "Kết nối SQL Server thành công." : "Không thể kết nối SQL Server.",
            new { database = connected ? "Connected" : "Unavailable" },
            connected ? Array.Empty<ApiError>() : [new ApiError("DATABASE_UNAVAILABLE", null, "Kiểm tra cấu hình SQL Server.")],
            HttpContext.TraceIdentifier));
    }
}
