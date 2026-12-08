using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Promotion.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace CarRental.Api.Modules.Booking.Infrastructure;
public sealed class VehicleReviewConfiguration : IEntityTypeConfiguration<VehicleReview>
{
 public void Configure(EntityTypeBuilder<VehicleReview> e)
 {
  e.ToTable("vehicle_reviews"); e.HasKey(x=>x.Id);
  e.Property(x=>x.Id).HasColumnName("id");
  e.Property(x=>x.BookingId).HasColumnName("booking_id");
  e.Property(x=>x.VehicleIdentityId).HasColumnName("vehicle_identity_id");
  e.Property(x=>x.VehicleId).HasColumnName("vehicle_id");
  e.Property(x=>x.RenterId).HasColumnName("renter_id");
  e.Property(x=>x.OwnerId).HasColumnName("owner_id");
  e.Property(x=>x.Rating).HasColumnName("rating");
  e.Property(x=>x.DeletedAt).HasColumnName("deleted_at");
  e.Property(x=>x.CreatedAt).HasColumnName("created_at");
  e.Property(x=>x.UpdatedAt).HasColumnName("updated_at");
  e.Property(x=>x.Comment).HasColumnName("comment").HasMaxLength(1000);
  e.Property(x=>x.HiddenReason).HasColumnName("hidden_reason").HasMaxLength(1000);
  e.Property(x=>x.ModerationStatus).HasColumnName("moderation_status").HasConversion(new WireEnumValueConverter<ReviewModerationStatus>()).HasColumnType("varchar(48)");
  e.Property(x=>x.Version).HasColumnName("version").IsRowVersion();
  e.ToTable("vehicle_reviews",t=>t.HasCheckConstraint("CK_vehicle_reviews_rating","[rating] BETWEEN 1 AND 5")); e.HasIndex(x=>x.BookingId).IsUnique(); e.HasIndex(x=>x.VehicleIdentityId);
  e.HasOne<RentalBooking>().WithMany().HasForeignKey(x=>x.BookingId); e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.RenterId); e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.OwnerId);
 }
}
public sealed class VehicleReviewReplyConfiguration : IEntityTypeConfiguration<VehicleReviewReply>
{
 public void Configure(EntityTypeBuilder<VehicleReviewReply> e)
 {
  e.ToTable("vehicle_review_replies"); e.HasKey(x=>x.Id);
  e.Property(x=>x.Id).HasColumnName("id");
  e.Property(x=>x.ReviewId).HasColumnName("review_id");
  e.Property(x=>x.OwnerId).HasColumnName("owner_id");
  e.Property(x=>x.DeletedAt).HasColumnName("deleted_at");
  e.Property(x=>x.CreatedAt).HasColumnName("created_at");
  e.Property(x=>x.UpdatedAt).HasColumnName("updated_at");
  e.Property(x=>x.Comment).HasColumnName("comment").HasMaxLength(1000);
  e.Property(x=>x.HiddenReason).HasColumnName("hidden_reason").HasMaxLength(1000);
  e.Property(x=>x.ModerationStatus).HasColumnName("moderation_status").HasConversion(new WireEnumValueConverter<ReviewModerationStatus>()).HasColumnType("varchar(48)");
  e.Property(x=>x.Version).HasColumnName("version").IsRowVersion();
  e.HasIndex(x=>x.ReviewId).IsUnique(); e.HasOne<VehicleReview>().WithMany().HasForeignKey(x=>x.ReviewId); e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.OwnerId);
 }
}
public sealed class ReviewHistoryConfiguration : IEntityTypeConfiguration<ReviewHistory>
{
 public void Configure(EntityTypeBuilder<ReviewHistory> e)
 {
  e.ToTable("review_history"); e.HasKey(x=>x.Id);
  e.Property(x=>x.Id).HasColumnName("id");
  e.Property(x=>x.ReviewId).HasColumnName("review_id");
  e.Property(x=>x.ReplyId).HasColumnName("reply_id");
  e.Property(x=>x.ActorId).HasColumnName("actor_id");
  e.Property(x=>x.BeforeJson).HasColumnName("before_json");
  e.Property(x=>x.AfterJson).HasColumnName("after_json");
  e.Property(x=>x.RecordedAt).HasColumnName("recorded_at");
  e.Property(x=>x.Action).HasColumnName("action").HasMaxLength(48);
  e.Property(x=>x.Reason).HasColumnName("reason").HasMaxLength(1000);
  e.HasOne<VehicleReview>().WithMany().HasForeignKey(x=>x.ReviewId); e.HasOne<VehicleReviewReply>().WithMany().HasForeignKey(x=>x.ReplyId); e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.ActorId);
 }
}
