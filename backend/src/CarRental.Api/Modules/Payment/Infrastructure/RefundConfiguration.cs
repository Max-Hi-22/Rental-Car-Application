using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class RefundConfiguration : IEntityTypeConfiguration<Refund>
{
    public void Configure(EntityTypeBuilder<Refund> e)
    {
        e.ToTable("refunds", t =>
        {
            t.HasCheckConstraint("CK_refunds_purpose",
                "[refund_purpose] IN ('CANCELLATION','LATE_SUCCESS','DUPLICATE','NO_TRIP_CORRECTION')");
            t.HasCheckConstraint("CK_refunds_method", "[refund_method] IN ('VNPAY','CASH_SIMULATED')");
            t.HasCheckConstraint("CK_refunds_status", "[refund_status] IN ('PENDING','SUCCEEDED','FAILED','UNKNOWN')");
        });
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.TransactionId).HasColumnName("transaction_id");
        e.Property(x => x.CancellationId).HasColumnName("cancellation_id");
        e.Property(x => x.RefundPurpose).HasColumnName("refund_purpose").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<RefundPurpose>>();
        e.Property(x => x.Amount).HasColumnName("amount");
        e.Property(x => x.RefundMethod).HasColumnName("refund_method").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<RefundMethod>>();
        e.Property(x => x.RefundStatus).HasColumnName("refund_status").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<RefundStatus>>();
        e.Property(x => x.ProviderRef).HasColumnName("provider_ref").HasMaxLength(128);
        e.Property(x => x.RefundedAt).HasColumnName("refunded_at");
        e.Property(x => x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80).IsRequired();
        e.Property(x => x.CreatedAt).HasColumnName("created_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();

        e.HasIndex(x => x.BookingId);
        e.HasIndex(x => x.TransactionId);
        e.HasIndex(x => x.CancellationId);
        e.HasIndex(x => x.RefundStatus);
        e.HasIndex(x => x.ProviderRef, "UX_refunds_provider_ref")
            .IsUnique()
            .HasFilter("[provider_ref] IS NOT NULL");

        e.HasOne<PaymentTransaction>().WithMany().HasForeignKey(x => x.TransactionId).OnDelete(DeleteBehavior.NoAction);
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);
        e.HasOne<BookingCancellation>().WithMany().HasForeignKey(x => x.CancellationId).OnDelete(DeleteBehavior.NoAction);
    }
}