using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Modules.Booking.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class OwnerSettlementEntryConfiguration : IEntityTypeConfiguration<OwnerSettlementEntry>
{
    public void Configure(EntityTypeBuilder<OwnerSettlementEntry> e)
    {
        e.ToTable("owner_settlement_entries", t =>
        {
            t.HasCheckConstraint("CK_owner_settlement_entries_kind",
                "[entry_kind] IN ('CUSTOMER_RENTAL','ADMIN_SUBSIDY','CANCELLATION_FEE','REVERSAL')");
        });
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.SettlementId).HasColumnName("settlement_id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.OwnerId).HasColumnName("owner_id");
        e.Property(x => x.EntryKind).HasColumnName("entry_kind").HasColumnType("varchar(48)").IsRequired();
        e.Property(x => x.Amount).HasColumnName("amount");
        e.Property(x => x.ReversedEntryId).HasColumnName("reversed_entry_id");
        e.Property(x => x.SourceEventId).HasColumnName("source_event_id");
        e.Property(x => x.RecordedAt).HasColumnName("recorded_at");

        e.HasIndex(x => x.SettlementId);
        e.HasIndex(x => x.BookingId);
        e.HasIndex(x => x.OwnerId);
        e.HasIndex(x => x.RecordedAt);
        // The same source event cannot create the same kind of entry twice
        e.HasIndex(x => new { x.SourceEventId, x.EntryKind, x.ReversedEntryId },
                "UX_owner_settlement_entries_source_kind_reversed")
            .IsUnique();
        // Each original entry can be reversed only once
        e.HasIndex(x => x.ReversedEntryId, "UX_owner_settlement_entries_reversed_entry")
            .IsUnique()
            .HasFilter("[reversed_entry_id] IS NOT NULL");

        e.HasOne<OwnerSettlement>().WithMany().HasForeignKey(x => x.SettlementId);
        e.HasOne<OwnerSettlementEntry>().WithMany().HasForeignKey(x => x.ReversedEntryId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerId);
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.NoAction);
        // Foreign key to bookings is added once the Booking entity is on the integration branch.
    }
}