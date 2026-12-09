using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CarRental.Api.Modules.Booking.Domain;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class PaymentTransactionConfiguration : IEntityTypeConfiguration<PaymentTransaction>
{
    public void Configure(EntityTypeBuilder<PaymentTransaction> e)
    {
        e.ToTable("payment_transactions", t =>
        {
            t.HasCheckConstraint("CK_payment_transactions_method", "[payment_method] IN ('VNPAY','CASH_SIMULATED')");
            t.HasCheckConstraint("CK_payment_transactions_status",
                "[transaction_status] IN ('VERIFIED_SUCCESS','FAILED','UNKNOWN','LATE_SUCCESS','DUPLICATE_SUCCESS')");
            t.HasCheckConstraint("CK_payment_transactions_application",
                "[application_status] IN ('PENDING_APPLICATION','APPLIED','CANCELLATION_ONLY','UNAPPLIED')");
        });
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.PaymentId).HasColumnName("payment_id");
        e.Property(x => x.SessionId).HasColumnName("session_id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.GatewayReference).HasColumnName("gateway_reference").HasMaxLength(128);
        e.Property(x => x.PaymentMethod).HasColumnName("payment_method").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<PaymentMethod>>();
        e.Property(x => x.TransactionStatus).HasColumnName("transaction_status").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<PaymentTransactionStatus>>();
        e.Property(x => x.ApplicationStatus).HasColumnName("application_status").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<PaymentApplicationStatus>>();
        e.Property(x => x.Amount).HasColumnName("amount");
        e.Property(x => x.Currency).HasColumnName("currency").HasColumnType("varchar(3)").IsRequired();
        e.Property(x => x.GatewayPaidAt).HasColumnName("gateway_paid_at");
        e.Property(x => x.CallbackReceivedAt).HasColumnName("callback_received_at");
        e.Property(x => x.VerifiedAt).HasColumnName("verified_at");
        e.Property(x => x.AppliedAt).HasColumnName("applied_at");
        e.Property(x => x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80);
        e.Property(x => x.IsSimulated).HasColumnName("is_simulated");
        e.Property(x => x.CreatedAt).HasColumnName("created_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();

        e.HasIndex(x => x.PaymentId);
        e.HasIndex(x => x.SessionId);
        e.HasIndex(x => x.BookingId);
        e.HasIndex(x => x.TransactionStatus);
        e.HasIndex(x => x.CreatedAt);
        // A verified successful charge reference can be recorded only once per payment method
        e.HasIndex(x => new { x.PaymentMethod, x.GatewayReference }, "UX_payment_transactions_method_reference_success")
            .IsUnique()
            .HasFilter("[gateway_reference] IS NOT NULL AND [transaction_status] IN ('VERIFIED_SUCCESS','LATE_SUCCESS','DUPLICATE_SUCCESS')");

        e.HasOne<PaymentRecord>().WithMany().HasForeignKey(x => x.PaymentId);
        e.HasOne<PaymentSession>().WithMany().HasForeignKey(x => x.SessionId);
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);
        // Foreign key to bookings is added once the Booking entity exists.
    }
}