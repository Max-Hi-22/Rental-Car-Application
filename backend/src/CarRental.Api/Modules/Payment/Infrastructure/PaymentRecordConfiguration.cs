using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class PaymentRecordConfiguration : IEntityTypeConfiguration<PaymentRecord>
{
    public void Configure(EntityTypeBuilder<PaymentRecord> e)
    {
        e.ToTable("payments", t =>
        {
            t.HasCheckConstraint("CK_payments_kind", "[payment_kind] IN ('ADVANCE','REMAINING')");
            t.HasCheckConstraint("CK_payments_status",
                "[payment_record_status] IN ('UNPAID','PENDING','PAID','CLOSED','PARTIALLY_REFUNDED','REFUNDED')");
        });
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.PaymentKind).HasColumnName("payment_kind").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<PaymentKind>>();
        e.Property(x => x.ExpectedAmount).HasColumnName("expected_amount");
        e.Property(x => x.AppliedAmount).HasColumnName("applied_amount");
        e.Property(x => x.PaymentRecordStatus).HasColumnName("payment_record_status").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<PaymentRecordStatus>>();
        e.Property(x => x.PaidAt).HasColumnName("paid_at");
        e.Property(x => x.ClosedAt).HasColumnName("closed_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();

        e.HasIndex(x => new { x.BookingId, x.PaymentKind }).IsUnique();
        e.HasIndex(x => x.PaymentRecordStatus);

        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);
    }
}