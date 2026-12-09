using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class RentalQuoteConfiguration : IEntityTypeConfiguration<RentalQuote>
{
    public void Configure(EntityTypeBuilder<RentalQuote> e)
    {
        e.ToTable("rental_quotes", t =>
        {
            t.HasCheckConstraint("CK_rental_quotes_pricing_mode", "[pricing_mode] IN ('HOURLY','DAILY')");
            t.HasCheckConstraint("CK_rental_quotes_funding_source", "[funding_source] IN ('NONE','OWNER','ADMIN')");
        });
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.RenterId).HasColumnName("renter_id");
        e.Property(x => x.OwnerId).HasColumnName("owner_id");
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.Property(x => x.ScheduledStartAt).HasColumnName("scheduled_start_at");
        e.Property(x => x.ScheduledEndAt).HasColumnName("scheduled_end_at");
        e.Property(x => x.PricingMode).HasColumnName("pricing_mode").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<PricingMode>>();
        e.Property(x => x.DurationMinutes).HasColumnName("duration_minutes");
        e.Property(x => x.BillableUnits).HasColumnName("billable_units");
        e.Property(x => x.UnitRate).HasColumnName("unit_rate");
        e.Property(x => x.PriceVersion).HasColumnName("price_version");
        e.Property(x => x.BaseRentalFee).HasColumnName("base_rental_fee");
        e.Property(x => x.DiscountAmount).HasColumnName("discount_amount");
        e.Property(x => x.TotalRentalFee).HasColumnName("total_rental_fee");
        e.Property(x => x.AdvancePaymentAmount).HasColumnName("advance_payment_amount");
        e.Property(x => x.RemainingRentalFee).HasColumnName("remaining_rental_fee");
        e.Property(x => x.AdminSubsidyAmount).HasColumnName("admin_subsidy_amount");
        e.Property(x => x.OwnerDiscountAmount).HasColumnName("owner_discount_amount");
        e.Property(x => x.OwnerRentalEntitlement).HasColumnName("owner_rental_entitlement");
        e.Property(x => x.Currency).HasColumnName("currency").HasColumnType("varchar(3)").IsRequired();
        e.Property(x => x.PromotionId).HasColumnName("promotion_id");
        e.Property(x => x.PromotionVersion).HasColumnName("promotion_version");
        e.Property(x => x.PromotionCode).HasColumnName("promotion_code").HasMaxLength(32);
        e.Property(x => x.FundingSource).HasColumnName("funding_source").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<FundingSource>>();
        e.Property(x => x.BillingPolicyVersion).HasColumnName("billing_policy_version").HasMaxLength(32).IsRequired();
        e.Property(x => x.CancellationPolicyVersion).HasColumnName("cancellation_policy_version").HasMaxLength(32).IsRequired();
        e.Property(x => x.CollateralPolicyVersion).HasColumnName("collateral_policy_version").HasMaxLength(32).IsRequired();
        e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
        e.Property(x => x.CreatedAt).HasColumnName("created_at");

        e.HasIndex(x => x.RenterId);
        e.HasIndex(x => x.OwnerId);
        e.HasIndex(x => x.VehicleId);
        e.HasIndex(x => x.ExpiresAt);

        // FK tới accounts (đã có ApplicationUser). FK tới vehicles/promotions thêm sau khi B/C có entity.
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RenterId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerId);
    }
}