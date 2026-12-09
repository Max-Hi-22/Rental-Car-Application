
using System.Security.Claims;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Statistics.Api.Overview;

[ApiController]
[Route("api/v1/owner/statistics/dashboard")]
[Authorize(Roles = RoleNames.VehicleOwner)]
public sealed class StatisticsDashboardController(
    IStatisticsReadModel statisticsReadModel) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<StatisticsDashboardDto>>> Get(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        [FromQuery] StatisticsGroupBy groupBy = StatisticsGroupBy.Day,
        [FromQuery] Guid? vehicleId = null,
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
            null
        );

        var scope = new StatisticsScopeDto(
            actorId,
            false,
            actorId
        );

        var dashboard = await statisticsReadModel.GetDashboardAsync(
            filter,
            scope,
            cancellationToken
        );

        return Ok(new ApiResponse<StatisticsDashboardDto>(
            true,
            "Statistics dashboard retrieved successfully.",
            dashboard,
            Array.Empty<ApiError>(),
            HttpContext.TraceIdentifier
        ));
    }
}
