using System.Security.Claims;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Security;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Statistics.Api.Overview;

public sealed record RevenueTotals(long OwnerEarnings, long CustomerRental, long AdminSubsidy, long CancellationFees);
public sealed record RevenuePeriod(string Period, RevenueTotals Totals);
public sealed record RevenueVehicle(Guid VehicleId, RevenueTotals Totals);
public sealed record RevenueReportDto(DateTimeOffset AsOfAt, RevenueTotals Totals,
    long Refunds, long AwaitingSettlement, IReadOnlyList<RevenuePeriod> Series, IReadOnlyList<RevenueVehicle> Vehicles);
public sealed record RevenueLine(Guid VehicleId, DateTimeOffset At, string Kind, long Amount);

public static class RevenueAggregation
{
    public static RevenueTotals Total(IEnumerable<RevenueLine> source)
    {
        var lines = source.ToArray();
        return new(lines.Sum(x => x.Amount),
            lines.Where(x => x.Kind == OwnerSettlementEntryKinds.CustomerRental).Sum(x => x.Amount),
            lines.Where(x => x.Kind == OwnerSettlementEntryKinds.AdminSubsidy).Sum(x => x.Amount),
            lines.Where(x => x.Kind == OwnerSettlementEntryKinds.CancellationFee).Sum(x => x.Amount));
    }
    public static string Period(DateTimeOffset at, StatisticsGroupBy group)
    {
        var local = at.ToOffset(TimeSpan.FromHours(7));
        return local.ToString(group switch { StatisticsGroupBy.Year => "yyyy", StatisticsGroupBy.Month => "yyyy-MM", _ => "yyyy-MM-dd" }, System.Globalization.CultureInfo.InvariantCulture);
    }
}

[ApiController]
[Authorize]
public sealed class RevenueStatisticsController(AppDbContext db, IClock clock) : ControllerBase
{
    [HttpGet("api/v1/owner/statistics/revenue"), Authorize(Roles = RoleNames.VehicleOwner)]
    public Task<ActionResult<ApiResponse<RevenueReportDto>>> Owner([FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate,
        [FromQuery] string groupBy = "DAY", [FromQuery] Guid? vehicleId = null, [FromQuery] Guid? ownerId = null,
        CancellationToken ct = default) => Read(false, fromDate, toDate, groupBy, vehicleId, ownerId, ct);

    [HttpGet("api/v1/admin/statistics/revenue"), Authorize(Roles = RoleNames.Admin)]
    public Task<ActionResult<ApiResponse<RevenueReportDto>>> Admin([FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate,
        [FromQuery] string groupBy = "DAY", [FromQuery] Guid? vehicleId = null, [FromQuery] Guid? ownerId = null,
        CancellationToken ct = default) => Read(true, fromDate, toDate, groupBy, vehicleId, ownerId, ct);

    private async Task<ActionResult<ApiResponse<RevenueReportDto>>> Read(bool admin, DateOnly fromDate, DateOnly toDate,
        string groupBy, Guid? vehicleId, Guid? ownerId, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirstValue(AuthClaimNames.AccountId), out var actor) || actor == Guid.Empty || (!admin && ownerId.HasValue))
            throw new BusinessException("FORBIDDEN", 403);
        if (fromDate.Year < 1900 || toDate.Year > 9998 || fromDate > toDate || toDate.DayNumber - fromDate.DayNumber >= 366)
            throw new BusinessException("VALIDATION_ERROR", 400);
        StatisticsGroupBy group;
        try { group = WireEnum<StatisticsGroupBy>.Parse(groupBy); }
        catch (ArgumentException) { throw new BusinessException("VALIDATION_ERROR", 400); }
        var now = clock.UtcNow;
        var offset = TimeSpan.FromHours(7);
        var periodStart = new DateTimeOffset(fromDate.ToDateTime(TimeOnly.MinValue), offset);
        var end = new DateTimeOffset(toDate.AddDays(1).ToDateTime(TimeOnly.MinValue), offset);
        var bookings = db.Set<RentalBooking>().AsNoTracking();
        if (!admin) bookings = bookings.Where(b => b.OwnerId == actor);
        else if (ownerId is Guid owner) bookings = bookings.Where(b => b.OwnerId == owner);
        if (vehicleId is Guid vehicle) bookings = bookings.Where(b => b.VehicleId == vehicle);
        var entries = db.Set<OwnerSettlementEntry>().AsNoTracking();
        // Signed entries and reversals use their own ledger timestamps. Never recalculate earnings from booking quotes.
        var lines = await (from e in entries
                           join b in bookings on e.BookingId equals b.Id
                           join original in entries on e.ReversedEntryId equals (Guid?)original.Id into originals
                           from original in originals.DefaultIfEmpty()
                           where e.RecordedAt >= periodStart && e.RecordedAt < end && e.RecordedAt <= now && e.OwnerId == b.OwnerId
                           select new RevenueLine(b.VehicleId, e.RecordedAt,
                               e.EntryKind == OwnerSettlementEntryKinds.Reversal && original != null ? original.EntryKind : e.EntryKind,
                               e.Amount)).ToListAsync(ct);
        var refunds = await db.Set<Refund>().AsNoTracking().Where(r => r.RefundStatus == RefundStatus.Succeeded &&
            r.RefundedAt >= periodStart && r.RefundedAt < end && r.RefundedAt <= now && bookings.Any(b => b.Id == r.BookingId))
            .SumAsync(r => r.Amount, ct);
        // Current outstanding settlement snapshot for completed, fully paid bookings in the chosen period.
        var payments = db.Set<PaymentRecord>().AsNoTracking();
        var settlements = db.Set<OwnerSettlement>().AsNoTracking();
        var pending = await bookings.Where(b => b.BookingStatus == BookingStatus.Completed && b.CompletedAt >= periodStart &&
            b.CompletedAt < end && b.CompletedAt <= now &&
            payments.Any(p => p.BookingId == b.Id && p.PaymentKind == PaymentKind.Advance && p.AppliedAmount == b.AdvancePaymentAmount) &&
            (b.RemainingRentalFee == 0 || payments.Any(p => p.BookingId == b.Id && p.PaymentKind == PaymentKind.Remaining && p.AppliedAmount == b.RemainingRentalFee)) &&
            !settlements.Any(s => s.BookingId == b.Id && s.SettlementStatus == SettlementStatus.SettledSimulated))
            .SumAsync(b => b.OwnerRentalEntitlement, ct);
        var series = lines.GroupBy(x => RevenueAggregation.Period(x.At, group)).OrderBy(x => x.Key)
            .Select(x => new RevenuePeriod(x.Key, RevenueAggregation.Total(x))).ToArray();
        var vehicles = lines.GroupBy(x => x.VehicleId).Select(x => new RevenueVehicle(x.Key, RevenueAggregation.Total(x)))
            .OrderByDescending(x => x.Totals.OwnerEarnings).ToArray();
        Response.Headers["Cache-Control"] = "no-store";
        return Ok(new ApiResponse<RevenueReportDto>(true, "Báo cáo quyết toán", new(now, RevenueAggregation.Total(lines), refunds, pending, series, vehicles), [], HttpContext.TraceIdentifier));
    }
}
