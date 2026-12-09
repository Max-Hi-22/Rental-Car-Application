using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Booking.Infrastructure;

public sealed class BookingStatusHistoryConfiguration : IEntityTypeConfiguration<BookingStatusHistory>
{
    public void Configure(EntityTypeBuilder<BookingStatusHistory> e)
    {
        e.ToTable("booking_status_history", t =>
        {
            t.HasCheckConstraint("CK_booking_status_history_version", "[state_version] >= 1");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.PreviousStatus).HasColumnName("previous_status").HasConversion(new WireEnumValueConverter<BookingStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.NewStatus).HasColumnName("new_status").HasConversion(new WireEnumValueConverter<BookingStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.TransitionSource).HasColumnName("transition_source").HasConversion(new WireEnumValueConverter<TransitionSource>()).HasColumnType("varchar(48)");
        e.Property(x => x.ActorId).HasColumnName("actor_id");
        e.Property(x => x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80).IsRequired();
        e.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(1000);
        e.Property(x => x.EffectiveAt).HasColumnName("effective_at");
        e.Property(x => x.RecordedAt).HasColumnName("recorded_at");
        e.Property(x => x.StateVersion).HasColumnName("state_version");
        e.HasIndex(x => new { x.BookingId, x.StateVersion }).IsUnique();
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorId);
    }
}
