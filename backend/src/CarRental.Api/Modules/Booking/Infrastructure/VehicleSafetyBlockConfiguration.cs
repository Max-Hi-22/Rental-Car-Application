using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Booking.Infrastructure;

public sealed class VehicleSafetyBlockConfiguration : IEntityTypeConfiguration<VehicleSafetyBlock>
{
    public void Configure(EntityTypeBuilder<VehicleSafetyBlock> e)
    {
        e.ToTable("vehicle_safety_blocks", t => t.HasCheckConstraint("CK_safety_block_release",
            "([released_at] IS NULL AND [known_safe_at] IS NULL AND [released_by_id] IS NULL AND [release_reason] IS NULL) OR ([released_at] IS NOT NULL AND [known_safe_at] IS NOT NULL AND [released_by_id] IS NOT NULL AND [release_reason] IS NOT NULL AND [known_safe_at] <= [released_at])"));
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.ExceptionId).HasColumnName("exception_id");
        e.Property(x => x.BlockedFromAt).HasColumnName("blocked_from_at");
        e.Property(x => x.ReleasedAt).HasColumnName("released_at");
        e.Property(x => x.KnownSafeAt).HasColumnName("known_safe_at");
        e.Property(x => x.ReleaseReason).HasColumnName("release_reason").HasMaxLength(1000);
        e.Property(x => x.ReleasedById).HasColumnName("released_by_id");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x => x.BookingId).IsUnique().HasFilter("[released_at] IS NULL");
        e.HasIndex(x => new { x.VehicleId, x.ReleasedAt });
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId);
        e.HasOne<BookingException>().WithMany().HasForeignKey(x => x.ExceptionId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReleasedById);
        // Vehicle FK is added when B's listing entity is integrated.
    }
}
