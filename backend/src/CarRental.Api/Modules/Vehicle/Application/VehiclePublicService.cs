using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Vehicle.Application;

public sealed record VehicleSearchOptions(string[] Brands, long MaxDailyRate, long MaxHourlyRate, string[] ProvinceCodes);

public sealed class VehiclePublicService(AppDbContext db, VehicleBookingReader reader, VehicleManagementService management,
    IClock clock,IServiceProvider services)
{
    private T Require<T>() where T:class=>services.GetService<T>()??throw new VehicleException("DEPENDENCY_UNAVAILABLE",503);
    internal async Task<VehicleListing> PublicListing(Guid id,CancellationToken ct)
    {
        var v=await reader.Find(id,ct);var now=clock.UtcNow;
        if(!(await reader.CheckVehicleEligibilityAsync(id,now,now.AddSeconds(1),false,ct)).IsEligible)throw new VehicleException("VEHICLE_NOT_FOUND",404);
        return v;
    }
    private static void ValidateInterval(DateTimeOffset start,DateTimeOffset end,DateTimeOffset now)
    { if(BookingRules.ValidateRentalPeriod(start,end,now)!=null)throw new VehicleException("INVALID_RENTAL_PERIOD",400); }
    public async Task<VehicleAvailabilityDto> Availability(Guid id,DateTimeOffset start,DateTimeOffset end,CancellationToken ct)
    {
        ValidateInterval(start,end,clock.UtcNow);await PublicListing(id,ct);
        var eligible=await reader.CheckVehicleEligibilityAsync(id,start,end,false,ct);
        if(!eligible.IsEligible)return new(false,eligible.ReasonCode,null,[]);
        var occupancy=Require<IBookingOccupancyReader>();var result=await occupancy.CheckConflictAsync(id,start,end,null,ct);
        var intervals=await occupancy.GetBlockingIntervalsAsync(id,start,BookingRules.BlockedUntil(end),ct);
        return new(result.IsAvailable,result.ReasonCode,result.BlockedUntilAt,intervals.Select(x=>new OccupancyIntervalDto(x.StartAt,x.EndAt,"UNAVAILABLE")).ToArray());
    }
    private async Task<VehicleSummaryDto> Summary(VehicleListing v,AvailabilityStatus? available,DateTimeOffset? start,DateTimeOffset? end,CancellationToken ct)
    {
        var images=await management.Images(v.Id,true,ct);
        var rating=await Require<IReviewSummaryReader>().GetRatingSummaryAsync(v.VehicleIdentityId,ct);
        var promotionCount=0;
        if(start.HasValue&&end.HasValue)promotionCount=(await Require<IPromotionValidationService>().GetEligiblePromotionsAsync(v.Id,null,start.Value,end.Value,ct)).Count;
        return new(v.Id,v.Brand,v.Model,v.ManufactureYear,v.VehicleType,v.TransmissionType,v.SeatingCapacity,v.HourlyRate,v.DailyRate,v.ProvinceCode,v.DistrictName,
            images.FirstOrDefault(x=>x.IsPrimary)?.Url,rating.AverageRating,rating.ReviewCount,available,promotionCount);
    }
    public async Task<VehicleDetailDto> Detail(Guid id,CancellationToken ct)
    {
        var v = await PublicListing(id, ct);
        var owner = await Require<IAccountEligibilityService>().GetAccountSummaryAsync(v.OwnerId, ct);
        return new(await Summary(v, null, null, null, ct), v.FuelType, v.Description,
            await management.Images(id, true, ct), owner.DisplayName);
    }
    public async Task<PagedDto<ReviewDto>> Reviews(Guid id,int page,int pageSize,CancellationToken ct)
    {VehicleManagementService.Page(page,pageSize);var v=await PublicListing(id,ct);return await Require<IReviewSummaryReader>().GetPublicReviewsAsync(v.VehicleIdentityId,page,pageSize,ct);}
    public async Task<VehicleSearchOptions> SearchOptions(CancellationToken ct)
    {
        var candidates = await db.Set<VehicleListing>().AsNoTracking()
            .Where(x => x.ApprovalStatus == ApprovalStatus.Approved && x.ListingStatus == ListingStatus.Active && x.DeletedAt == null)
            .OrderBy(x => x.Id).Take(501).ToListAsync(ct);
        if (candidates.Count > 500) throw new VehicleException("SEARCH_TOO_BROAD", 400);
        var now = clock.UtcNow;
        var eligible = new List<VehicleListing>();
        foreach (var vehicle in candidates)
            if ((await reader.CheckVehicleEligibilityAsync(vehicle.Id, now, now.AddSeconds(1), false, ct)).IsEligible)
                eligible.Add(vehicle);
        return new(eligible.Select(x => x.Brand).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x).ToArray(),
            eligible.Select(x => x.DailyRate).DefaultIfEmpty(0).Max(),
            eligible.Select(x => x.HourlyRate).DefaultIfEmpty(0).Max(),
            eligible.Select(x => x.ProvinceCode).Distinct().OrderBy(x => x).ToArray());
    }
    public async Task<PagedDto<VehicleSummaryDto>> Search(VehicleSearch r,CancellationToken ct)
    {
        var (page,size)=VehicleManagementService.Page(r.Page,r.PageSize);
        if(r.ScheduledStartAt.HasValue!=r.ScheduledEndAt.HasValue||r.MinRating is <0 or >5||r.MinHourlyRate<0||r.MinDailyRate<0||r.MaxHourlyRate<r.MinHourlyRate||r.MaxDailyRate<r.MinDailyRate)throw new VehicleException("VALIDATION_ERROR",400);
        if(r.ScheduledStartAt is {} start && r.ScheduledEndAt is {} end)ValidateInterval(start,end,clock.UtcNow);
        var query=db.Set<VehicleListing>().AsNoTracking().Where(x=>x.ApprovalStatus==ApprovalStatus.Approved&&x.ListingStatus==ListingStatus.Active&&x.DeletedAt==null);
        if (!string.IsNullOrWhiteSpace(r.Q))
        {
            var q = r.Q.Trim();

            query = query.Where(x =>
                x.Brand.Contains(q) ||
                x.Model.Contains(q) ||
                (x.Brand + " " + x.Model).Contains(q));
        }
        if(!string.IsNullOrWhiteSpace(r.ProvinceCode))query=query.Where(x=>x.ProvinceCode==r.ProvinceCode);
        if(!string.IsNullOrWhiteSpace(r.DistrictName))query=query.Where(x=>x.DistrictName==r.DistrictName);
        if(!string.IsNullOrWhiteSpace(r.Brand))query=query.Where(x=>x.Brand==r.Brand);
        if(r.VehicleType.HasValue)query=query.Where(x=>x.VehicleType==r.VehicleType);
        if(r.TransmissionType.HasValue)query=query.Where(x=>x.TransmissionType==r.TransmissionType);
        if(r.Seats.HasValue)query=query.Where(x=>x.SeatingCapacity==r.Seats);
        if(r.MinHourlyRate.HasValue)query=query.Where(x=>x.HourlyRate>=r.MinHourlyRate);
        if(r.MaxHourlyRate.HasValue)query=query.Where(x=>x.HourlyRate<=r.MaxHourlyRate);
        if(r.MinDailyRate.HasValue)query=query.Where(x=>x.DailyRate>=r.MinDailyRate);
        if(r.MaxDailyRate.HasValue)query=query.Where(x=>x.DailyRate<=r.MaxDailyRate);
        VehicleSearchSort.Validate(r.SortBy);
        // Correct filtering before pagination. Bounded candidate set for local coursework, not a production search engine.
        var candidates=await query.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Take(501).ToListAsync(ct);
        if(candidates.Count>500)throw new VehicleException("SEARCH_TOO_BROAD",400);
        var rows=new List<VehicleSummaryDto>();var now=clock.UtcNow;
        foreach(var v in candidates){
            if(!(await reader.CheckVehicleEligibilityAsync(v.Id,now,now.AddSeconds(1),false,ct)).IsEligible)continue;
            AvailabilityStatus? available=null;
            if(r.ScheduledStartAt is {} s&&r.ScheduledEndAt is {} e){
                if(!(await reader.CheckVehicleEligibilityAsync(v.Id,s,e,false,ct)).IsEligible)continue;
                if(!(await Require<IBookingOccupancyReader>().CheckConflictAsync(v.Id,s,e,null,ct)).IsAvailable)continue;
                available=AvailabilityStatus.Available;
            }
            var summary=await Summary(v,available,r.ScheduledStartAt,r.ScheduledEndAt,ct);
            if(r.MinRating.HasValue&&(!summary.AverageRating.HasValue||summary.AverageRating<r.MinRating))continue;rows.Add(summary);
        }
        var sorted = VehicleSearchSort.Apply(rows, r.SortBy);
        return new(sorted.Skip((page-1)*size).Take(size).ToArray(),page,size,rows.Count,(int)Math.Ceiling(rows.Count/(double)size));
    }
}
