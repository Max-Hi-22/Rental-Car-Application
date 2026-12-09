using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class PaymentApplicationConfiguration : IEntityTypeConfiguration<PaymentApplication>
{
    public void Configure(EntityTypeBuilder<PaymentApplication> e)
    {
        e.ToTable("payment_applications", t =>
        {
            t.HasCheckConstraint("CK_payment_applications_decision",
                "[decision] IN ('APPLY','IGNORE_REPEAT','REFUND_UNAPPLIED','RECONCILE_CANCELLATION')");
        });
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.TransactionId).HasColumnName("transaction_id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.PaymentId).HasColumnName("payment_id");
        e.Property(x => x.Decision).HasColumnName("decision").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<PaymentApplicationDecision>>();
        e.Property(x => x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80).IsRequired();
        e.Property(x => x.DecidedAt).HasColumnName("decided_at");

        e.HasIndex(x => x.TransactionId).IsUnique();
        e.HasIndex(x => x.BookingId);
        e.HasIndex(x => x.PaymentId, "IX_payment_applications_payment_id");
        // Only one eligible charge per payment obligation
        e.HasIndex(x => x.PaymentId, "UX_payment_applications_payment_id_eligible")
            .IsUnique()
            .HasFilter("[decision] IN ('APPLY','RECONCILE_CANCELLATION')");

        e.HasOne<PaymentTransaction>().WithMany().HasForeignKey(x => x.TransactionId);
        e.HasOne<PaymentRecord>().WithMany().HasForeignKey(x => x.PaymentId);
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);
        // Foreign key to bookings is added once the Booking entity exists.
    }
}