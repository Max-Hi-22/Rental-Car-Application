using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Vehicle.Application;

// Raw reader: never calls IBookingOccupancyReader (Booking itself consumes this reader).
public sealed class VehicleBookingReader(AppDbContext db, IServiceProvider services, IClock clock) : IVehicleBookingReader
{
    internal async Task<VehicleListing> Find(Guid id, CancellationToken ct) => await db.Set<VehicleListing>().AsNoTracking()
        .SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new BookingRequestException("VEHICLE_NOT_FOUND",404);
    internal Task<List<VehicleDocument>> Documents(Guid id, CancellationToken ct) => db.Set<VehicleDocument>().AsNoTracking()
        .Where(x => x.VehicleId == id && x.IsCurrent).ToListAsync(ct);
    public async Task<VehicleBookingInfoDto> GetVehicleBookingInfoAsync(Guid vehicleId, CancellationToken cancellationToken)
    {
        var v = await Find(vehicleId, cancellationToken);
        var docs = await Documents(vehicleId, cancellationToken);
        var dates = docs.Where(d => VehiclePolicy.RequiredDocuments(v.InspectionRequired).Contains(d.DocumentType) && d.ExpiresOn.HasValue)
            .Select(d => d.ExpiresOn!.Value).ToArray();
        DateTimeOffset? until = dates.Length == 0 ? null : new DateTimeOffset(dates.Min().ToDateTime(TimeOnly.MaxValue), TimeSpan.FromHours(7)).ToUniversalTime();
        return new(v.Id,v.VehicleIdentityId,v.OwnerId,v.Brand,v.Model,v.LicensePlate,v.PickupAddress,v.ProvinceCode,v.DistrictName,v.VehicleType,
            v.HourlyRate,v.DailyRate,v.PriceVersion,v.ApprovalStatus,v.ListingStatus,until);
    }
    public async Task<EligibilityResultDto> CheckVehicleEligibilityAsync(Guid vehicleId, DateTimeOffset startAt, DateTimeOffset endAt, bool existingConfirmed, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var v = await db.Set<VehicleListing>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == vehicleId,cancellationToken);
        if (v is null || endAt <= startAt || !VehiclePolicy.ListingEligible(v,existingConfirmed)) return new(false,"VEHICLE_NOT_ELIGIBLE",now);
        if (!VehiclePolicy.DocumentsValid(v.InspectionRequired,await Documents(v.Id,cancellationToken),endAt > now ? endAt : now)) return new(false,"VEHICLE_DOCUMENT_INVALID",now);
        var account = services.GetService<IAccountEligibilityService>();
        if (account is null) return new(false,"ACCOUNT_SERVICE_UNAVAILABLE",now);
        var eligibility = await account.GetOwnerEligibilityAsync(v.OwnerId,cancellationToken);
        return new(eligibility.IsEligible,eligibility.IsEligible ? null : eligibility.ReasonCode ?? "OWNER_NOT_ELIGIBLE",now);
    }
    public async Task<IReadOnlyList<TimeIntervalDto>> GetUnavailablePeriodsAsync(Guid vehicleId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken)
    {
        var v = await Find(vehicleId,cancellationToken);
        return await (from p in db.Set<VehicleUnavailablePeriod>().AsNoTracking()
                      join listing in db.Set<VehicleListing>().AsNoTracking() on p.VehicleId equals listing.Id
                      where listing.VehicleIdentityId == v.VehicleIdentityId && p.DeletedAt == null && p.StartAt < endAt && startAt < p.EndAt
                      orderby p.StartAt select new TimeIntervalDto(p.StartAt,p.EndAt)).ToListAsync(cancellationToken);
    }
}
