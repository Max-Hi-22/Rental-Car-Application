using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Promotion.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Time;
using Microsoft.EntityFrameworkCore;
namespace CarRental.Api.Modules.Promotion.Application.Redemption;
public static class RedemptionPolicy
{
 public static string? Normalize(string? code)
 {
  var v = code?.Trim();
  return v is { Length: >= 4 and <= 32 } &&
   v.All(c => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-')
    ? v.ToUpperInvariant() : null;
 }
 public static string? QuotaReason(int used, int personal, int max, int limit) =>
  used >= max ? "PROMOTION_QUOTA_EXHAUSTED" : personal >= limit ? "PROMOTION_ACCOUNT_LIMIT" : null;

 // Payment supplies pricing mode, units and base rental fee; it alone verifies all final payable amounts.
 public static string? ValidationReason(PromotionDefinitionSnapshot? p, PromotionValidationInputDto i, DateTimeOffset now)
 {
  if (p is null) return "PROMOTION_NOT_FOUND";
  if (p.Status == PromotionStatus.Active && now >= p.EndsAt) return "PROMOTION_EXPIRED";
  if (!Active(p, now) || i.AccountId == Guid.Empty || i.OwnerId == Guid.Empty ||
      i.VehicleId == Guid.Empty || i.AccountId == i.OwnerId || i.ScheduledEndAt <= i.ScheduledStartAt ||
      !ScopeMatches(p, i.VehicleId, i.OwnerId)) return "PROMOTION_NOT_ELIGIBLE";
  if (p.MinBillableDays is int days && (i.PricingMode != PricingMode.Daily || i.BillableUnits < days))
   return "PROMOTION_NOT_ELIGIBLE";
  if (p.DiscountAmount <= 0 || p.DiscountAmount >= i.BaseRentalFee) return "PROMOTION_INVALID_DISCOUNT";
  return null;
 }

 // Reserve is internal and must match the persisted, authoritative Payment quote snapshot.
 public static bool MatchesBooking(RentalBooking b, PromotionReservationCommandDto c, PromotionDefinitionSnapshot p) =>
  b.Id == c.BookingId && b.BookingStatus == BookingStatus.Pending && b.QuoteId == c.QuoteId &&
  b.RenterId == c.AccountId && b.OwnerId == c.OwnerId && b.VehicleId == c.VehicleId &&
  b.ScheduledStartAt == c.ScheduledStartAt && b.ScheduledEndAt == c.ScheduledEndAt &&
  b.PricingMode == c.PricingMode && b.BillableUnits == c.BillableUnits && b.BaseRentalFee == c.BaseRentalFee &&
  b.PromotionId == p.PromotionId && b.PromotionId == c.PromotionId &&
  b.PromotionVersion == p.PromotionVersion && b.PromotionVersion == c.PromotionVersion &&
  b.PromotionCode == p.Code && b.PromotionCode == c.Code &&
  b.DiscountAmount == p.DiscountAmount && b.DiscountAmount == c.DiscountAmount && b.FundingSource == p.FundingSource;
 public static bool Active(PromotionDefinitionSnapshot p, DateTimeOffset now) => p.Status == PromotionStatus.Active && p.StartsAt <= now && now < p.EndsAt;
 public static bool ScopeMatches(PromotionDefinitionSnapshot p, Guid vehicle, Guid owner) =>
  (p.FundingSource == FundingSource.Admin && p.OwnerId is null || p.FundingSource == FundingSource.Owner && p.OwnerId == owner) &&
  (p.Scope == PromotionScope.AllPlatform && p.FundingSource == FundingSource.Admin ||
   p.Scope == PromotionScope.AllOwnerVehicles && p.FundingSource == FundingSource.Owner ||
   p.Scope == PromotionScope.SelectedVehicles && p.VehicleIds.Contains(vehicle));
 public static bool CanRelease(RedemptionStatus status, PromotionReleaseReason reason) => status == RedemptionStatus.Reserved ||
  status == RedemptionStatus.Consumed && reason is PromotionReleaseReason.OwnerFault or PromotionReleaseReason.NoFault;
 public static bool WithinQuota(int used, int personal, int max, int limit) => QuotaReason(used, personal, max, limit) is null;
}
public sealed class PromotionRedemptionService(AppDbContext db, IServiceProvider services, ISharedLock locks, IClock clock)
 : IPromotionRedemptionService, IPromotionValidationService
{
 private IPromotionDefinitionReader Definitions => services.GetService<IPromotionDefinitionReader>() ?? throw new BookingRequestException("PROMOTION_DEFINITION_UNAVAILABLE",503);
 private async Task<string?> QuotaReasonAsync(PromotionDefinitionSnapshot p, Guid? account, CancellationToken ct)
 {
  var q = db.Set<PromotionRedemption>().Where(x => x.PromotionId == p.PromotionId && x.RedemptionStatus != RedemptionStatus.Released);
  var used = await q.CountAsync(ct);
  var personal = account.HasValue ? await q.CountAsync(x=>x.RenterId==account.Value,ct) : 0;
  return RedemptionPolicy.QuotaReason(used, personal, p.MaxRedemptions, p.PerAccountLimit);
 }
 private async Task<PromotionBenefitDto> Benefit(PromotionDefinitionSnapshot? p, PromotionValidationInputDto i, CancellationToken ct)
 {
  PromotionBenefitDto No(string reason) => new(false,reason,null,null,null,0,null,null);
  var reason = RedemptionPolicy.ValidationReason(p, i, clock.UtcNow);
  if (reason is not null) return No(reason);
  if (p is null) return No("PROMOTION_NOT_FOUND");
  var quotaReason = await QuotaReasonAsync(p, i.AccountId, ct);
  if (quotaReason is not null) return No(quotaReason);
  return new(true, null, p.PromotionId, p.PromotionVersion, p.Code, p.DiscountAmount, p.FundingSource, p.OwnerId);
 }
 public async Task<PromotionBenefitDto> ValidateAsync(PromotionValidationInputDto i,CancellationToken ct)
 {
  var code=RedemptionPolicy.Normalize(i.PromotionCode);
  return await Benefit(code is null ? null : await Definitions.FindByCodeAsync(code,ct),i,ct);
 }
 public async Task<IReadOnlyList<PromotionSummaryDto>> GetEligiblePromotionsAsync(Guid vehicleId,Guid? accountId,DateTimeOffset startAt,DateTimeOffset endAt,CancellationToken ct)
 {
  BookingRequestPolicy.ValidatePeriod(vehicleId,startAt,endAt,clock.UtcNow);
  var vehicle=await (services.GetService<IVehicleBookingReader>() ?? throw new BookingRequestException("VEHICLE_SERVICE_UNAVAILABLE",503)).GetVehicleBookingInfoAsync(vehicleId,ct);
  if (vehicle.VehicleId != vehicleId || vehicle.ApprovalStatus != ApprovalStatus.Approved ||
      vehicle.ListingStatus != ListingStatus.Active || accountId == vehicle.OwnerId) return [];
  var result=new List<PromotionSummaryDto>();
  foreach(var p in await Definitions.ListForVehicleAsync(vehicleId,ct))
   if(RedemptionPolicy.Active(p,clock.UtcNow) && RedemptionPolicy.ScopeMatches(p,vehicleId,vehicle.OwnerId) && await QuotaReasonAsync(p, accountId, ct) is null)
    result.Add(new(p.PromotionId,p.Code,p.Name,p.Description,p.DiscountAmount,p.StartsAt,p.EndsAt,p.MinBillableDays,p.FundingSource,null,"FINAL_QUOTE_REQUIRED"));
  return result;
 }
 public async Task<PagedDto<PromotionRedemptionDto>> ListRedemptionsAsync(Guid promotionId,Guid actor,bool admin,int page,int pageSize,CancellationToken ct)
 {
  if(page<1||page>1000000||pageSize<1||pageSize>50)throw new BookingRequestException("INVALID_PAGE",400);
  var p=await Definitions.FindByIdAsync(promotionId,ct);
  if(p is null||!admin&&(p.FundingSource!=FundingSource.Owner||p.OwnerId!=actor))throw new BookingRequestException("PROMOTION_NOT_FOUND",404);
  var q=db.Set<PromotionRedemption>().AsNoTracking().Where(x=>x.PromotionId==promotionId);var n=await q.CountAsync(ct);
  var rows=await q.OrderByDescending(x=>x.ReservedAt).ThenBy(x=>x.Id).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);
  return new(rows.Select(Dto).ToList(),page,pageSize,n,(int)Math.Ceiling(n/(double)pageSize));
 }
 private static PromotionRedemptionDto Dto(PromotionRedemption r)=>new(r.Id,r.PromotionId,r.BookingId,r.RedemptionStatus,r.DiscountAmount,r.ReservedAt,r.ConsumedAt,r.ReleasedAt,r.ReleaseReason);
 private void History(PromotionRedemption r,RedemptionStatus? old,string reason)=>db.Set<PromotionRedemptionHistory>().Add(new(){RedemptionId=r.Id,PreviousStatus=old,NewStatus=r.RedemptionStatus,ReasonCode=reason,RecordedAt=clock.UtcNow});
 private void TransactionRequired(){if(db.Database.CurrentTransaction is null) throw new InvalidOperationException("Redemption requires the caller transaction.");}
 public async Task<PromotionRedemptionDto> ReserveAsync(PromotionReservationCommandDto c,CancellationToken ct)
 {
  TransactionRequired(); await locks.AcquireAsync($"promotion:{c.PromotionId:D}",ct);
  var existing=await db.Set<PromotionRedemption>().SingleOrDefaultAsync(x=>x.BookingId==c.BookingId,ct);
  if(existing is not null){if(existing.PromotionId==c.PromotionId && existing.RenterId==c.AccountId && existing.VehicleId==c.VehicleId && existing.PromotionVersion==c.PromotionVersion && existing.CodeSnapshot==c.Code && existing.DiscountAmount==c.DiscountAmount && existing.RedemptionStatus==RedemptionStatus.Reserved) return Dto(existing); throw new BookingRequestException("PROMOTION_REDEMPTION_CONFLICT",409);}
  var p=await Definitions.FindByIdAsync(c.PromotionId,ct);
  var benefit=await Benefit(p,new(c.AccountId,c.VehicleId,c.OwnerId,c.ScheduledStartAt,c.ScheduledEndAt,c.PricingMode,c.BillableUnits,c.BaseRentalFee,c.Code),ct);
  if(p is null || !benefit.IsEligible || p.PromotionVersion!=c.PromotionVersion || p.Code!=c.Code || p.DiscountAmount!=c.DiscountAmount) throw new BookingRequestException("PROMOTION_QUOTE_CHANGED",409);
  var booking = await db.Set<RentalBooking>().AsNoTracking().SingleOrDefaultAsync(x => x.Id == c.BookingId, ct);
  if (booking is null || !RedemptionPolicy.MatchesBooking(booking, c, p))
   throw new BookingRequestException("PROMOTION_QUOTE_CHANGED", 409);
  var r=new PromotionRedemption{PromotionId=p.PromotionId,BookingId=c.BookingId,RenterId=c.AccountId,VehicleId=c.VehicleId,PromotionVersion=p.PromotionVersion,CodeSnapshot=p.Code,DiscountAmount=p.DiscountAmount,FundingSource=p.FundingSource,FundingOwnerId=p.OwnerId,RedemptionStatus=RedemptionStatus.Reserved,ReservedAt=clock.UtcNow};
  db.Set<PromotionRedemption>().Add(r); History(r,null,"BOOKING_RESERVED"); return Dto(r);
 }
 private async Task<PromotionRedemption> Load(Guid bookingId,CancellationToken ct)
 {
  TransactionRequired();
  var p=await db.Set<PromotionRedemption>().AsNoTracking().SingleOrDefaultAsync(x=>x.BookingId==bookingId,ct) ?? throw new BookingRequestException("PROMOTION_REDEMPTION_NOT_FOUND",409);
  await locks.AcquireAsync($"promotion:{p.PromotionId:D}",ct);
  return await db.Set<PromotionRedemption>().SingleAsync(x=>x.BookingId==bookingId,ct);
 }
 public async Task ConsumeAsync(Guid bookingId,CancellationToken ct)
 {
  var r=await Load(bookingId,ct); if(r.RedemptionStatus==RedemptionStatus.Consumed)return;
  if(r.RedemptionStatus!=RedemptionStatus.Reserved)throw new BookingRequestException("PROMOTION_REDEMPTION_CONFLICT",409);
  r.RedemptionStatus=RedemptionStatus.Consumed;r.ConsumedAt=clock.UtcNow;History(r,RedemptionStatus.Reserved,"BOOKING_CONFIRMED");
 }
 public async Task ReleaseAsync(Guid bookingId,PromotionReleaseReason reason,CancellationToken ct)
 {
  var r=await Load(bookingId,ct); if(r.RedemptionStatus==RedemptionStatus.Released)return;
  if(!RedemptionPolicy.CanRelease(r.RedemptionStatus,reason))throw new BookingRequestException("PROMOTION_RELEASE_NOT_ALLOWED",409);
  var old=r.RedemptionStatus;r.RedemptionStatus=RedemptionStatus.Released;r.ReleasedAt=clock.UtcNow;r.ReleaseReason=reason;History(r,old,WireEnum<PromotionReleaseReason>.Format(reason));
 }
}
