using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Promotion.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace CarRental.Api.Modules.Promotion.Infrastructure.Redemption;
public sealed class PromotionRedemptionConfiguration : IEntityTypeConfiguration<PromotionRedemption>
{
 public void Configure(EntityTypeBuilder<PromotionRedemption> e)
 {
  e.ToTable("promotion_redemptions"); e.HasKey(x=>x.Id);
  e.Property(x=>x.Id).HasColumnName("id");
  e.Property(x=>x.PromotionId).HasColumnName("promotion_id");
  e.Property(x=>x.BookingId).HasColumnName("booking_id");
  e.Property(x=>x.RenterId).HasColumnName("renter_id");
  e.Property(x=>x.VehicleId).HasColumnName("vehicle_id");
  e.Property(x=>x.PromotionVersion).HasColumnName("promotion_version");
  e.Property(x=>x.DiscountAmount).HasColumnName("discount_amount");
  e.Property(x=>x.FundingOwnerId).HasColumnName("funding_owner_id");
  e.Property(x=>x.ReservedAt).HasColumnName("reserved_at");
  e.Property(x=>x.ConsumedAt).HasColumnName("consumed_at");
  e.Property(x=>x.ReleasedAt).HasColumnName("released_at");
  e.Property(x=>x.CodeSnapshot).HasColumnName("code_snapshot").HasMaxLength(32);
  e.Property(x=>x.FundingSource).HasColumnName("funding_source").HasConversion(new WireEnumValueConverter<FundingSource>()).HasColumnType("varchar(48)");
  e.Property(x=>x.RedemptionStatus).HasColumnName("redemption_status").HasConversion(new WireEnumValueConverter<RedemptionStatus>()).HasColumnType("varchar(48)");
  e.Property(x=>x.ReleaseReason).HasColumnName("release_reason").HasConversion(new WireEnumValueConverter<PromotionReleaseReason>()).HasColumnType("varchar(48)");
  e.Property(x=>x.Version).HasColumnName("version").IsRowVersion();
  e.HasIndex(x=>x.BookingId).IsUnique(); e.HasIndex(x=>new{x.PromotionId,x.RedemptionStatus}); e.HasIndex(x=>new{x.PromotionId,x.RenterId,x.RedemptionStatus});
  e.HasOne<RentalBooking>().WithMany().HasForeignKey(x=>x.BookingId); e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.RenterId); e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.FundingOwnerId);
  // FK to canonical Promotion and Vehicle entities added at integration.
 }
}
public sealed class PromotionRedemptionHistoryConfiguration : IEntityTypeConfiguration<PromotionRedemptionHistory>
{
 public void Configure(EntityTypeBuilder<PromotionRedemptionHistory> e)
 {
  e.ToTable("promotion_redemption_history"); e.HasKey(x=>x.Id);
  e.Property(x=>x.Id).HasColumnName("id");
  e.Property(x=>x.RedemptionId).HasColumnName("redemption_id");
  e.Property(x=>x.RecordedAt).HasColumnName("recorded_at");
  e.Property(x=>x.PreviousStatus).HasColumnName("previous_status").HasConversion(new WireEnumValueConverter<RedemptionStatus>()).HasColumnType("varchar(48)");
  e.Property(x=>x.NewStatus).HasColumnName("new_status").HasConversion(new WireEnumValueConverter<RedemptionStatus>()).HasColumnType("varchar(48)");
  e.Property(x=>x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80);
  e.HasOne<PromotionRedemption>().WithMany().HasForeignKey(x=>x.RedemptionId);
 }
}
