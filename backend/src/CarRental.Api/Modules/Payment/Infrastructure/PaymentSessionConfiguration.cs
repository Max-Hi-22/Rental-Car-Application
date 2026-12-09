using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CarRental.Api.Modules.Booking.Domain;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class PaymentSessionConfiguration : IEntityTypeConfiguration<PaymentSession>
{
    public void Configure(EntityTypeBuilder<PaymentSession> e)
    {
        e.ToTable("payment_sessions", t =>
        {
            t.HasCheckConstraint("CK_payment_sessions_method", "[payment_method] IN ('VNPAY','CASH_SIMULATED')");
            t.HasCheckConstraint("CK_payment_sessions_status",
                "[session_status] IN ('PENDING','SUCCEEDED','FAILED','EXPIRED','CLOSED','UNKNOWN')");
        });
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.PaymentId).HasColumnName("payment_id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.PaymentMethod).HasColumnName("payment_method").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<PaymentMethod>>();
        e.Property(x => x.MerchantReference).HasColumnName("merchant_reference").HasMaxLength(100).IsRequired();
        e.Property(x => x.ExpectedAmount).HasColumnName("expected_amount");
        e.Property(x => x.SessionStatus).HasColumnName("session_status").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<PaymentSessionStatus>>();
        e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        e.Property(x => x.CreatedAt).HasColumnName("created_at");
        e.Property(x => x.CashDueAt).HasColumnName("cash_due_at");
        e.Property(x => x.ClosedAt).HasColumnName("closed_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();

        e.HasIndex(x => x.MerchantReference).IsUnique();
        e.HasIndex(x => x.PaymentId, "IX_payment_sessions_payment_id");
        e.HasIndex(x => x.BookingId);
        e.HasIndex(x => x.SessionStatus);
        e.HasIndex(x => x.PaymentId, "UX_payment_sessions_payment_id_active")
            .IsUnique()
            .HasFilter("[session_status] IN ('PENDING','UNKNOWN')");

        e.HasOne<PaymentRecord>().WithMany().HasForeignKey(x => x.PaymentId);
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);
    }
}