using System.Security.Claims;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Statistics.Api.Overview;

[ApiController]
[Route("api/v1/admin/statistics/dashboard")]
[Authorize(Roles = RoleNames.Admin)]
public sealed class AdminStatisticsDashboardController(
    IStatisticsReadModel statisticsReadModel) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<StatisticsDashboardDto>>> Get(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        [FromQuery] StatisticsGroupBy groupBy = StatisticsGroupBy.Day,
        [FromQuery] Guid? vehicleId = null,
        [FromQuery] Guid? ownerId = null,
        CancellationToken cancellationToken = default)
    {
        if (fromDate > toDate)
        {
            return BadRequest(new ApiResponse<StatisticsDashboardDto>(
                false,
                "fromDate must be earlier than or equal to toDate.",
                null,
                new[]
                {
                    new ApiError(
                        "INVALID_DATE_RANGE",
                        "fromDate",
                        "fromDate must not be later than toDate.")
                },
                HttpContext.TraceIdentifier
            ));
        }

        var accountIdValue = User.FindFirstValue(AuthClaimNames.AccountId);

        if (!Guid.TryParse(accountIdValue, out var actorId))
        {
            return Unauthorized(new ApiResponse<StatisticsDashboardDto>(
                false,
                "Invalid authenticated account.",
                null,
                new[]
                {
                    new ApiError(
                        "INVALID_ACCOUNT_ID",
                        null,
                        "The authenticated account ID is missing or invalid.")
                },
                HttpContext.TraceIdentifier
            ));
        }

        var filter = new StatisticsFilterDto(
            fromDate,
            toDate,
            groupBy,
            vehicleId,
            ownerId
        );

        var scope = new StatisticsScopeDto(
            actorId,
            true,
            null
        );

        var dashboard = await statisticsReadModel.GetDashboardAsync(
            filter,
            scope,
            cancellationToken
        );

        return Ok(new ApiResponse<StatisticsDashboardDto>(
            true,
            "Admin statistics dashboard retrieved successfully.",
            dashboard,
            Array.Empty<ApiError>(),
            HttpContext.TraceIdentifier
        ));
    }
}
