using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Booking.Infrastructure;

public sealed class BookingReservationConfiguration : IEntityTypeConfiguration<BookingReservation>
{
    public void Configure(EntityTypeBuilder<BookingReservation> e)
    {
        e.ToTable("booking_reservations", t =>
        {
            t.HasCheckConstraint("CK_booking_reservations_period", "[start_at] < [scheduled_end_at] AND [blocked_until_at] >= [scheduled_end_at]");
            t.HasCheckConstraint("CK_booking_reservations_status", "[reservation_status] IN ('HELD','RESERVED','RELEASED')");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.Property(x => x.StartAt).HasColumnName("start_at");
        e.Property(x => x.ScheduledEndAt).HasColumnName("scheduled_end_at");
        e.Property(x => x.BlockedUntilAt).HasColumnName("blocked_until_at");
        e.Property(x => x.ReservationStatus).HasColumnName("reservation_status").HasConversion(new WireEnumValueConverter<ReservationStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.HoldExpiresAt).HasColumnName("hold_expires_at");
        e.Property(x => x.ReleasedAt).HasColumnName("released_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x => x.BookingId).IsUnique();
        e.HasIndex(x => new { x.VehicleId, x.ReservationStatus, x.StartAt, x.BlockedUntilAt });
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId);
    }
}
