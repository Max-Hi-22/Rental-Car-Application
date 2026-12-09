using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Modules.Booking.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class CancellationSettlementConfiguration : IEntityTypeConfiguration<CancellationSettlement>
{
    public void Configure(EntityTypeBuilder<CancellationSettlement> e)
    {
        e.ToTable("cancellation_settlements");
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.CancellationId).HasColumnName("cancellation_id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.EligibleAdvanceAmount).HasColumnName("eligible_advance_amount");
        e.Property(x => x.CancellationFeeAmount).HasColumnName("cancellation_fee_amount");
        e.Property(x => x.OrdinaryRefundAmount).HasColumnName("ordinary_refund_amount");
        e.Property(x => x.ReconciliationPending).HasColumnName("reconciliation_pending");
        e.Property(x => x.SettledAt).HasColumnName("settled_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();

        e.HasIndex(x => x.CancellationId).IsUnique();
        e.HasIndex(x => x.BookingId);
        e.HasIndex(x => x.ReconciliationPending);
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);
        e.HasOne<BookingCancellation>().WithMany().HasForeignKey(x => x.CancellationId).OnDelete(DeleteBehavior.NoAction);
        // Foreign keys to bookings and cancellations are added once those entities are on the integration branch.
    }
}