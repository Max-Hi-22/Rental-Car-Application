using System.Security.Claims;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Modules.Statistics.Infrastructure.Overview;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Statistics.Api.Overview;

[ApiController]
[Route("api/v1/{area:regex(^(owner|admin)$)}/statistics")]
[Authorize(Roles = RoleNames.VehicleOwner + "," + RoleNames.Admin)]
public sealed class StatisticsDashboardController(IStatisticsReadModel statisticsReadModel, AppDbContext db) : ControllerBase
{
    private StatisticsScopeDto Scope(string area)
    {
        if (!Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var actorId) || actorId == Guid.Empty)
            throw new BusinessException("UNAUTHENTICATED", 401);
        var admin = string.Equals(area, "admin", StringComparison.OrdinalIgnoreCase);
        if (!User.IsInRole(admin ? RoleNames.Admin : RoleNames.VehicleOwner)) throw new BusinessException("FORBIDDEN", 403);
        return new(actorId, admin, admin ? null : actorId);
    }
    private static StatisticsFilterDto Filter(DateOnly? fromDate, DateOnly? toDate, string groupBy, Guid? vehicleId, Guid? ownerId, StatisticsScopeDto scope)
    {
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
        var first = new DateOnly(today.Year, today.Month, 1);
        StatisticsGroupBy group = groupBy.ToUpperInvariant() switch
        {
            "DAY" => StatisticsGroupBy.Day, "MONTH" => StatisticsGroupBy.Month, "YEAR" => StatisticsGroupBy.Year,
            _ => throw new BusinessException("VALIDATION_ERROR", 400)
        };
        var filter = new StatisticsFilterDto(fromDate ?? first, toDate ?? first.AddMonths(1).AddDays(-1), group, vehicleId, ownerId);
        BookingStatisticsAggregation.Validate(filter, scope);
        return filter;
    }
    private ActionResult<ApiResponse<T>> Success<T>(T value) => Ok(new ApiResponse<T>(true, "OK", value, Array.Empty<ApiError>(), HttpContext.TraceIdentifier));

    [HttpGet("dashboard"), HttpGet("overview")]
    public async Task<ActionResult<ApiResponse<StatisticsDashboardDto>>> Get(string area, [FromQuery] DateOnly? fromDate = null, [FromQuery] DateOnly? toDate = null, [FromQuery] string groupBy = "DAY", [FromQuery] Guid? vehicleId = null, [FromQuery] Guid? ownerId = null, CancellationToken ct = default)
    {
        var scope = Scope(area);
        return Success(await statisticsReadModel.GetDashboardAsync(Filter(fromDate, toDate, groupBy, vehicleId, ownerId, scope), scope, ct));
    }
    [HttpGet("bookings")]
    public async Task<ActionResult<ApiResponse<StatisticsReportDto>>> Bookings(string area, [FromQuery] DateOnly? fromDate = null, [FromQuery] DateOnly? toDate = null, [FromQuery] string groupBy = "DAY", [FromQuery] Guid? vehicleId = null, [FromQuery] Guid? ownerId = null, CancellationToken ct = default)
    {
        var scope = Scope(area);
        return Success(await statisticsReadModel.GetReportAsync(ReportType.Bookings, Filter(fromDate, toDate, groupBy, vehicleId, ownerId, scope), scope, ct));
    }
    [HttpGet("bookings/export")]
    public async Task<IActionResult> Export(string area, [FromQuery] DateOnly? fromDate = null, [FromQuery] DateOnly? toDate = null, [FromQuery] string groupBy = "DAY", [FromQuery] Guid? vehicleId = null, [FromQuery] Guid? ownerId = null, [FromQuery] string format = "csv", CancellationToken ct = default)
    {
        var scope = Scope(area);
        if (format is not ("csv" or "xlsx")) throw new BusinessException("VALIDATION_ERROR", 400);
        var report = await statisticsReadModel.GetReportAsync(ReportType.Bookings, Filter(fromDate, toDate, groupBy, vehicleId, ownerId, scope), scope, ct);
        var bytes = format == "csv" ? BookingStatisticsExport.Csv(report) : BookingStatisticsExport.Xlsx(report);
        Response.Headers["Cache-Control"] = "no-store";
        return File(bytes, format == "csv" ? "text/csv; charset=utf-8" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"MRcar-bookings-{report.Filter.FromDate:yyyyMMdd}-{report.Filter.ToDate:yyyyMMdd}.{format}");
    }
    public sealed record VehicleOption(Guid VehicleId, Guid OwnerId, string Label);
    public sealed record OwnerOption(Guid OwnerId, string Label);
    public sealed record FilterOptions(IReadOnlyList<VehicleOption> Vehicles, IReadOnlyList<OwnerOption> Owners);
    [HttpGet("options")]
    public async Task<ActionResult<ApiResponse<FilterOptions>>> Options(string area, CancellationToken ct)
    {
        var scope = Scope(area);
        var listings = db.Set<VehicleListing>().AsNoTracking();
        var bookings = db.Set<RentalBooking>().AsNoTracking();
        if (!scope.IsAdmin) { listings = listings.Where(v => v.OwnerId == scope.ActorId); bookings = bookings.Where(b => b.OwnerId == scope.ActorId); }
        var vehicles = await listings.Select(v => new VehicleOption(v.Id, v.OwnerId, v.Brand + " " + v.Model + " · " + v.LicensePlate)).ToListAsync(ct);
        var historical = await bookings.Select(b => new { b.VehicleId, b.OwnerId }).Distinct().ToListAsync(ct);
        var keys = vehicles.Select(v => (v.VehicleId, v.OwnerId)).ToHashSet();
        foreach (var h in historical) if (keys.Add((h.VehicleId, h.OwnerId))) vehicles.Add(new(h.VehicleId, h.OwnerId, "Xe lịch sử · " + h.VehicleId.ToString("D")));
        var owners = new List<OwnerOption>();
        if (scope.IsAdmin)
        {
            var ids = vehicles.Select(v => v.OwnerId).Distinct().ToArray();
            owners = await db.Set<ApplicationUser>().AsNoTracking().Where(u => ids.Contains(u.Id)).Select(u => new OwnerOption(u.Id, u.DisplayName)).ToListAsync(ct);
            var found = owners.Select(o => o.OwnerId).ToHashSet();
            foreach (var id in ids) if (found.Add(id)) owners.Add(new(id, id.ToString("D")));
        }
        return Success(new FilterOptions(vehicles.OrderBy(v => v.Label).ToArray(), owners.OrderBy(o => o.Label).ToArray()));
    }
}
