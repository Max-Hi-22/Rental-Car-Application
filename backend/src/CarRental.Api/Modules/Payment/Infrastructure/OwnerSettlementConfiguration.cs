using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class OwnerSettlementConfiguration : IEntityTypeConfiguration<OwnerSettlement>
{
    public void Configure(EntityTypeBuilder<OwnerSettlement> e)
    {
        e.ToTable("owner_settlements", t =>
        {
            t.HasCheckConstraint("CK_owner_settlements_status",
                "[settlement_status] IN ('PENDING','SETTLED_SIMULATED','REVERSED_SIMULATED')");
        });
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.OwnerId).HasColumnName("owner_id");
        e.Property(x => x.SettlementStatus).HasColumnName("settlement_status").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<SettlementStatus>>();
        e.Property(x => x.RecognizedAt).HasColumnName("recognized_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();

        e.HasIndex(x => x.BookingId).IsUnique();
        e.HasIndex(x => x.OwnerId);
        e.HasIndex(x => x.SettlementStatus);

        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerId);
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);
        // Foreign key to bookings is added once the Booking entity is on the integration branch.
    }
}