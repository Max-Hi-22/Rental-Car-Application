using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Modules.Booking.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class PaymentAuditHistoryConfiguration : IEntityTypeConfiguration<PaymentAuditHistory>
{
    public void Configure(EntityTypeBuilder<PaymentAuditHistory> e)
    {
        e.ToTable("payment_audit_history");
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(48).IsRequired();
        e.Property(x => x.EntityId).HasColumnName("entity_id");
        e.Property(x => x.PreviousStatus).HasColumnName("previous_status").HasMaxLength(48);
        e.Property(x => x.NewStatus).HasColumnName("new_status").HasMaxLength(48);
        e.Property(x => x.ActorId).HasColumnName("actor_id");
        e.Property(x => x.Source).HasColumnName("source").HasMaxLength(48).IsRequired();
        e.Property(x => x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80);
        e.Property(x => x.RecordedAt).HasColumnName("recorded_at");
        e.Property(x => x.SanitizedJson).HasColumnName("sanitized_json");

        e.HasIndex(x => x.BookingId);
        e.HasIndex(x => new { x.EntityType, x.EntityId });
        e.HasIndex(x => x.RecordedAt);

        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorId);
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);
    }
}