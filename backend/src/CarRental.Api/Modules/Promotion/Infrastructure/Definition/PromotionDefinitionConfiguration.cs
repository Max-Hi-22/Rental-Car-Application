using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Promotion.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Promotion.Infrastructure.Definition;

public sealed class PromotionDefinitionConfiguration : IEntityTypeConfiguration<PromotionDefinition>
{
    public void Configure(EntityTypeBuilder<PromotionDefinition> e)
    {
        e.ToTable("promotions", t =>
        {
            t.HasCheckConstraint("CK_promotions_limits", "discount_amount > 0 AND max_redemptions BETWEEN 1 AND 100000 AND per_account_limit BETWEEN 1 AND max_redemptions AND (min_billable_days IS NULL OR min_billable_days >= 1)");
            t.HasCheckConstraint("CK_promotions_dates", "ends_at > starts_at AND promotion_version >= 1");
            t.HasCheckConstraint("CK_promotions_funding", "(funding_source = 'OWNER' AND owner_id IS NOT NULL AND owner_id = creator_id AND promotion_scope IN ('ALL_OWNER_VEHICLES','SELECTED_VEHICLES')) OR (funding_source = 'ADMIN' AND owner_id IS NULL AND promotion_scope IN ('ALL_PLATFORM','SELECTED_VEHICLES'))");
            t.HasCheckConstraint("CK_promotions_status", "promotion_status IN ('DRAFT','ACTIVE','INACTIVE','SUSPENDED','DELETED') AND ((promotion_status = 'DELETED' AND deleted_at IS NOT NULL) OR (promotion_status <> 'DELETED' AND deleted_at IS NULL)) AND ((promotion_status = 'SUSPENDED' AND prior_status IS NOT NULL AND prior_status IN ('ACTIVE','INACTIVE')) OR (promotion_status <> 'SUSPENDED' AND prior_status IS NULL))");
            t.HasCheckConstraint("CK_promotions_exposure", "maximum_funding_exposure = discount_amount * CAST(max_redemptions AS bigint)");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.CreatorId).HasColumnName("creator_id");
        e.Property(x => x.OwnerId).HasColumnName("owner_id");
        e.Property(x => x.Code).HasColumnName("code").HasMaxLength(32);
        e.Property(x => x.NormalizedCode).HasColumnName("normalized_code").HasMaxLength(32);
        e.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        e.Property(x => x.Description).HasColumnName("description").HasMaxLength(500);
        e.Property(x => x.DiscountAmount).HasColumnName("discount_amount");
        e.Property(x => x.FundingSource).HasColumnName("funding_source").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<FundingSource>>();
        e.Property(x => x.Scope).HasColumnName("promotion_scope").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<PromotionScope>>();
        e.Property(x => x.Status).HasColumnName("promotion_status").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<PromotionStatus>>();
        e.Property(x => x.PriorStatus).HasColumnName("prior_status").HasColumnType("varchar(48)").HasConversion(new WireEnumValueConverter<PromotionStatus>());
        e.Property(x => x.StartsAt).HasColumnName("starts_at");
        e.Property(x => x.EndsAt).HasColumnName("ends_at");
        e.Property(x => x.MaxRedemptions).HasColumnName("max_redemptions");
        e.Property(x => x.PerAccountLimit).HasColumnName("per_account_limit");
        e.Property(x => x.MinBillableDays).HasColumnName("min_billable_days");
        e.Property(x => x.PromotionVersion).HasColumnName("promotion_version");
        e.Property(x => x.MaximumFundingExposure).HasColumnName("maximum_funding_exposure");
        e.Property(x => x.CreatedAt).HasColumnName("created_at");
        e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        e.Property(x => x.DeletedAt).HasColumnName("deleted_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x => x.NormalizedCode).IsUnique();
        e.HasIndex(x => new { x.Status, x.StartsAt, x.EndsAt });
        e.HasIndex(x => new { x.OwnerId, x.Status });
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatorId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerId);
        e.HasMany(x => x.Vehicles).WithOne().HasForeignKey(x => x.PromotionId);
        e.HasMany<PromotionRedemption>().WithOne().HasForeignKey(x => x.PromotionId);
        e.HasMany<RentalBooking>().WithOne().HasForeignKey(x => x.PromotionId);
    }
}

public sealed class PromotionVehicleConfiguration : IEntityTypeConfiguration<PromotionVehicle>
{
    public void Configure(EntityTypeBuilder<PromotionVehicle> e)
    {
        e.ToTable("promotion_vehicles");
        e.HasKey(x => new { x.PromotionId, x.VehicleId });
        e.Property(x => x.PromotionId).HasColumnName("promotion_id");
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.HasIndex(x => x.VehicleId);
        // Vehicle FK is added when B's canonical Vehicle entity is available.
    }
}
