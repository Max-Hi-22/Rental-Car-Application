using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Vehicle.Infrastructure;

public sealed class VehicleIdentityConfiguration : IEntityTypeConfiguration<VehicleIdentity>
{
    public void Configure(EntityTypeBuilder<VehicleIdentity> e)
    {
        e.ToTable("vehicle_identities");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.PhysicalIdentityReference).HasColumnName("physical_identity_reference").HasMaxLength(128) .IsRequired();
        e.Property(x => x.CreatedAt).HasColumnName("created_at");
        e.HasIndex(x => x.PhysicalIdentityReference).IsUnique();
    }
}

public sealed class VehicleListingConfiguration : IEntityTypeConfiguration<VehicleListing>
{
    public void Configure(EntityTypeBuilder<VehicleListing> e)
    {
        e.ToTable("vehicles", t =>
        {
            t.HasCheckConstraint("CK_vehicle_rates", "[hourly_rate] > 0 AND [daily_rate] > 0 AND [price_version] > 0");
            t.HasCheckConstraint("CK_vehicle_seats", "[seating_capacity] BETWEEN 2 AND 9");
            t.HasCheckConstraint("CK_vehicle_active", "[listing_status] <> 'ACTIVE' OR [approval_status] = 'APPROVED'");
            t.HasCheckConstraint("CK_vehicle_deleted", "([listing_status] = 'DELETED' AND [deleted_at] IS NOT NULL) OR ([listing_status] <> 'DELETED' AND [deleted_at] IS NULL)");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.VehicleIdentityId).HasColumnName("vehicle_identity_id");
        e.HasOne<VehicleIdentity>().WithMany().HasForeignKey(x => x.VehicleIdentityId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.OwnerId).HasColumnName("owner_id");
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.LicensePlate).HasColumnName("license_plate").HasMaxLength(24) .IsRequired();
        e.Property(x => x.NormalizedLicensePlate).HasColumnName("normalized_license_plate").HasMaxLength(24) .IsRequired();
        e.Property(x => x.Brand).HasColumnName("brand").HasMaxLength(80) .IsRequired();
        e.Property(x => x.Model).HasColumnName("model").HasMaxLength(80) .IsRequired();
        e.Property(x => x.ManufactureYear).HasColumnName("manufacture_year");
        e.Property(x => x.VehicleType).HasColumnName("vehicle_type").HasConversion(new WireEnumValueConverter<VehicleType>()).HasColumnType("varchar(48)");
        e.Property(x => x.TransmissionType).HasColumnName("transmission_type").HasConversion(new WireEnumValueConverter<TransmissionType>()).HasColumnType("varchar(48)");
        e.Property(x => x.FuelType).HasColumnName("fuel_type").HasConversion(new WireEnumValueConverter<FuelType>()).HasColumnType("varchar(48)");
        e.Property(x => x.SeatingCapacity).HasColumnName("seating_capacity");
        e.Property(x => x.HourlyRate).HasColumnName("hourly_rate");
        e.Property(x => x.DailyRate).HasColumnName("daily_rate");
        e.Property(x => x.PriceVersion).HasColumnName("price_version");
        e.Property(x => x.ProvinceCode).HasColumnName("province_code").HasMaxLength(20) .IsRequired();
        e.Property(x => x.DistrictName).HasColumnName("district_name").HasMaxLength(100) .IsRequired();
        e.Property(x => x.PickupAddress).HasColumnName("pickup_address").HasMaxLength(250) .IsRequired();
        e.Property(x => x.Description).HasColumnName("description").HasMaxLength(2000) .IsRequired();
        e.Property(x => x.ApprovalStatus).HasColumnName("approval_status").HasConversion(new WireEnumValueConverter<ApprovalStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.ListingStatus).HasColumnName("listing_status").HasConversion(new WireEnumValueConverter<ListingStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.PriorListingStatus).HasColumnName("prior_listing_status").HasConversion(new WireEnumValueConverter<ListingStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.InspectionRequired).HasColumnName("inspection_required");
        e.Property(x => x.PublishOnApproval).HasColumnName("publish_on_approval");
        e.Property(x => x.ApprovalReason).HasColumnName("approval_reason").HasMaxLength(1000);
        e.Property(x => x.DeletedAt).HasColumnName("deleted_at");
        e.Property(x => x.CreatedAt).HasColumnName("created_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x => x.NormalizedLicensePlate).IsUnique().HasFilter("[deleted_at] IS NULL");
        e.HasIndex(x => x.VehicleIdentityId).IsUnique().HasFilter("[deleted_at] IS NULL");
        e.HasIndex(x => new { x.ApprovalStatus, x.ListingStatus, x.ProvinceCode });
        e.HasIndex(x => x.OwnerId);
    }
}

public sealed class VehicleImageConfiguration : IEntityTypeConfiguration<VehicleImage>
{
    public void Configure(EntityTypeBuilder<VehicleImage> e)
    {
        e.ToTable("vehicle_images");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.HasOne<VehicleListing>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.FileId).HasColumnName("file_id");
        e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.IsPrimary).HasColumnName("is_primary");
        e.Property(x => x.SortOrder).HasColumnName("sort_order");
        e.Property(x => x.DeletedAt).HasColumnName("deleted_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x => x.VehicleId).IsUnique().HasFilter("[is_primary] = 1 AND [deleted_at] IS NULL");
    }
}

public sealed class VehicleDocumentConfiguration : IEntityTypeConfiguration<VehicleDocument>
{
    public void Configure(EntityTypeBuilder<VehicleDocument> e)
    {
        e.ToTable("vehicle_documents", t =>
        {
            t.HasCheckConstraint("CK_vehicle_doc_version", "[document_version] > 0");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.HasOne<VehicleListing>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.FileId).HasColumnName("file_id");
        e.HasOne<StoredFile>().WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.DocumentType).HasColumnName("document_type").HasConversion(new WireEnumValueConverter<VehicleDocumentType>()).HasColumnType("varchar(48)");
        e.Property(x => x.DocumentVersion).HasColumnName("document_version");
        e.Property(x => x.DocumentStatus).HasColumnName("document_status").HasConversion(new WireEnumValueConverter<DocumentStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.ExpiresOn).HasColumnName("expires_on");
        e.Property(x => x.IsCurrent).HasColumnName("is_current");
        e.Property(x => x.ReviewedById).HasColumnName("reviewed_by_id");
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReviewedById).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.ReviewedAt).HasColumnName("reviewed_at");
        e.Property(x => x.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(1000);
        e.Property(x => x.UploadedAt).HasColumnName("uploaded_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x => new { x.VehicleId, x.DocumentType, x.DocumentVersion }).IsUnique();
        e.HasIndex(x => new { x.VehicleId, x.DocumentType }).IsUnique().HasFilter("[is_current] = 1");
    }
}

public sealed class VehicleUnavailablePeriodConfiguration : IEntityTypeConfiguration<VehicleUnavailablePeriod>
{
    public void Configure(EntityTypeBuilder<VehicleUnavailablePeriod> e)
    {
        e.ToTable("vehicle_unavailable_periods", t =>
        {
            t.HasCheckConstraint("CK_vehicle_period", "[end_at] > [start_at]");
        });
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.HasOne<VehicleListing>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.StartAt).HasColumnName("start_at");
        e.Property(x => x.EndAt).HasColumnName("end_at");
        e.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500) .IsRequired();
        e.Property(x => x.DeletedAt).HasColumnName("deleted_at");
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x => new { x.VehicleId, x.StartAt, x.EndAt });
    }
}

public sealed class VehicleListingHistoryConfiguration : IEntityTypeConfiguration<VehicleListingHistory>
{
    public void Configure(EntityTypeBuilder<VehicleListingHistory> e)
    {
        e.ToTable("vehicle_listing_history");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.HasOne<VehicleListing>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.ApprovalStatus).HasColumnName("approval_status").HasConversion(new WireEnumValueConverter<ApprovalStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.ListingStatus).HasColumnName("listing_status").HasConversion(new WireEnumValueConverter<ListingStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.IsDocumentEligible).HasColumnName("is_document_eligible");
        e.Property(x => x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80) .IsRequired();
        e.Property(x => x.ActorId).HasColumnName("actor_id");
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.EffectiveAt).HasColumnName("effective_at");
        e.Property(x => x.RecordedAt).HasColumnName("recorded_at");
    }
}

public sealed class VehicleOwnershipHistoryConfiguration : IEntityTypeConfiguration<VehicleOwnershipHistory>
{
    public void Configure(EntityTypeBuilder<VehicleOwnershipHistory> e)
    {
        e.ToTable("vehicle_ownership_history");
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.VehicleIdentityId).HasColumnName("vehicle_identity_id");
        e.HasOne<VehicleIdentity>().WithMany().HasForeignKey(x => x.VehicleIdentityId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.VehicleId).HasColumnName("vehicle_id");
        e.HasOne<VehicleListing>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.OwnerId).HasColumnName("owner_id");
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.StartAt).HasColumnName("start_at");
        e.Property(x => x.EndAt).HasColumnName("end_at");
        e.Property(x => x.RecordedAt).HasColumnName("recorded_at");
        e.HasIndex(x => x.VehicleIdentityId).IsUnique().HasFilter("[end_at] IS NULL");
    }
}
