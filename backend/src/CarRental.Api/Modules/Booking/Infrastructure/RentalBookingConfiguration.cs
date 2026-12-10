using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Booking.Infrastructure;

public sealed class RentalBookingConfiguration : IEntityTypeConfiguration<RentalBooking>
{
    public void Configure(EntityTypeBuilder<RentalBooking> e)
    {
        e.ToTable("bookings", t =>
        {
            t.HasCheckConstraint("CK_bookings_period", "[scheduled_start_at] < [scheduled_end_at] AND [duration_minutes] BETWEEN 120 AND 43200");
            t.HasCheckConstraint("CK_bookings_money", "[unit_rate] >= 0 AND [base_rental_fee] >= 0 AND [discount_amount] >= 0 AND [total_rental_fee] >= 0 AND [advance_payment_amount] >= 0 AND [remaining_rental_fee] >= 0 AND [admin_subsidy_amount] >= 0 AND [owner_discount_amount] >= 0 AND [owner_rental_entitlement] >= 0 AND [total_rental_fee] = [base_rental_fee] - [discount_amount] AND [advance_payment_amount] + [remaining_rental_fee] = [total_rental_fee] AND [owner_rental_entitlement] = [total_rental_fee] + [admin_subsidy_amount] AND [discount_amount] = [admin_subsidy_amount] + [owner_discount_amount]");
            t.HasCheckConstraint("CK_bookings_party", "[renter_id] <> [owner_id]");
            t.HasCheckConstraint("CK_bookings_state", "[state_version] >= 1 AND [booking_status] IN ('PENDING','ACCEPTED','CONFIRMED','IN_PROGRESS','COMPLETED','REJECTED','CANCELLED','EXPIRED')");
            t.HasCheckConstraint("CK_bookings_collateral", "[collateral_acknowledged] = 1");
            t.HasCheckConstraint("CK_bookings_currency", "[currency] = 'VND'");
            t.HasCheckConstraint("CK_bookings_units", "[billable_units] > 0");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.RenterId).HasColumnName("renter_id");
        e.Property(x => x.OwnerId).HasColumnName("owner_id");
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.Property(x => x.VehicleIdentityId).HasColumnName("vehicle_identity_id");
        e.Property(x => x.QuoteId).HasColumnName("quote_id");
        e.Property(x => x.ScheduledStartAt).HasColumnName("scheduled_start_at");
        e.Property(x => x.ScheduledEndAt).HasColumnName("scheduled_end_at");
        e.Property(x => x.PricingMode).HasColumnName("pricing_mode").HasConversion(new WireEnumValueConverter<PricingMode>()).HasColumnType("varchar(48)");
        e.Property(x => x.DurationMinutes).HasColumnName("duration_minutes");
        e.Property(x => x.BillableUnits).HasColumnName("billable_units");
        e.Property(x => x.UnitRate).HasColumnName("unit_rate");
        e.Property(x => x.BaseRentalFee).HasColumnName("base_rental_fee");
        e.Property(x => x.DiscountAmount).HasColumnName("discount_amount");
        e.Property(x => x.TotalRentalFee).HasColumnName("total_rental_fee");
        e.Property(x => x.AdvancePaymentAmount).HasColumnName("advance_payment_amount");
        e.Property(x => x.RemainingRentalFee).HasColumnName("remaining_rental_fee");
        e.Property(x => x.AdminSubsidyAmount).HasColumnName("admin_subsidy_amount");
        e.Property(x => x.OwnerDiscountAmount).HasColumnName("owner_discount_amount");
        e.Property(x => x.OwnerRentalEntitlement).HasColumnName("owner_rental_entitlement");
        e.Property(x => x.StateVersion).HasColumnName("state_version");
        e.Property(x => x.Currency).HasColumnName("currency").HasColumnType("varchar(3)").IsRequired();
        e.Property(x => x.BillingPolicyVersion).HasColumnName("billing_policy_version").HasColumnType("varchar(32)").HasMaxLength(32).IsRequired();
        e.Property(x => x.CancellationPolicyVersion).HasColumnName("cancellation_policy_version").HasColumnType("varchar(32)").HasMaxLength(32).IsRequired();
        e.Property(x => x.CollateralPolicyVersion).HasColumnName("collateral_policy_version").HasColumnType("varchar(32)").HasMaxLength(32).IsRequired();
        e.Property(x => x.PromotionId).HasColumnName("promotion_id");
        e.Property(x => x.PromotionVersion).HasColumnName("promotion_version");
        e.Property(x => x.PromotionCode).HasColumnName("promotion_code").HasMaxLength(32);
        e.Property(x => x.FundingSource).HasColumnName("funding_source").HasConversion(new WireEnumValueConverter<FundingSource>()).HasColumnType("varchar(48)");
        e.Property(x => x.CollateralType).HasColumnName("collateral_type").HasConversion(new WireEnumValueConverter<CollateralType>()).HasColumnType("varchar(48)");
        e.Property(x => x.CollateralAcknowledged).HasColumnName("collateral_acknowledged");
        e.Property(x => x.VehicleSnapshotJson).HasColumnName("vehicle_snapshot_json").IsRequired();
        e.Property(x => x.PickupAddressSnapshot).HasColumnName("pickup_address_snapshot").HasMaxLength(250).IsRequired();
        e.Property(x => x.BookingStatus).HasColumnName("booking_status").HasConversion(new WireEnumValueConverter<BookingStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.ResponseDeadlineAt).HasColumnName("response_deadline_at");
        e.Property(x => x.AcceptedAt).HasColumnName("accepted_at");
        e.Property(x => x.HoldExpiresAt).HasColumnName("hold_expires_at");
        e.Property(x => x.ConfirmedAt).HasColumnName("confirmed_at");
        e.Property(x => x.StartedAt).HasColumnName("started_at");
        e.Property(x => x.TripFlowVersion).HasColumnName("trip_flow_version").HasDefaultValue(1);
        e.Property(x => x.PickupReadyAt).HasColumnName("pickup_ready_at");
        e.Property(x => x.ReturnReadyAt).HasColumnName("return_ready_at");
        e.Property(x => x.CollateralReturned).HasColumnName("collateral_returned");
        e.Property(x => x.CompletedAt).HasColumnName("completed_at");
        e.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
        e.Property(x => x.CancellationReasonCode).HasColumnName("cancellation_reason_code").HasConversion(new WireEnumValueConverter<CancellationReasonCode>()).HasColumnType("varchar(48)");
        e.Property(x => x.TransitionSource).HasColumnName("transition_source").HasConversion(new WireEnumValueConverter<TransitionSource>()).HasColumnType("varchar(48)");
        e.Property(x => x.CreatedAt).HasColumnName("created_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x => x.QuoteId).IsUnique();
        e.HasIndex(x => new { x.RenterId, x.ScheduledStartAt });
        e.HasIndex(x => new { x.OwnerId, x.ScheduledStartAt });
        e.HasIndex(x => new { x.VehicleIdentityId, x.BookingStatus, x.ScheduledStartAt });
        e.HasIndex(x => new { x.BookingStatus, x.ResponseDeadlineAt });
        e.HasIndex(x => new { x.BookingStatus, x.HoldExpiresAt });
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RenterId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerId);
        // Vehicle, quote and promotion FKs must be added at integration when their entities exist.
    }
}
