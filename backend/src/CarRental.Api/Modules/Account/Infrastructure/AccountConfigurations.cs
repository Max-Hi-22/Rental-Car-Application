using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace CarRental.Api.Modules.Account.Infrastructure;
public sealed class ActionTokenConfiguration : IEntityTypeConfiguration<AccountActionToken>
{
    public void Configure(EntityTypeBuilder<AccountActionToken> e)
    {
        e.ToTable("account_action_tokens");
        e.Property(x=>x.Id).HasColumnName("id");
        e.Property(x=>x.AccountId).HasColumnName("account_id");
        e.Property(x=>x.Purpose).HasColumnName("purpose").HasMaxLength(32).IsUnicode(false);
        e.Property(x=>x.TokenHash).HasColumnName("token_hash").HasColumnType("binary(32)");
        e.Property(x=>x.FailedAttempts).HasColumnName("failed_attempts").HasDefaultValue(0);
        e.Property(x=>x.PendingEmail).HasColumnName("pending_email").HasMaxLength(254);
        e.Property(x=>x.ExpiresAt).HasColumnName("expires_at");
        e.Property(x=>x.UsedAt).HasColumnName("used_at");
        e.Property(x=>x.CreatedAt).HasColumnName("created_at");
        e.HasIndex(x=>x.TokenHash).IsUnique();
        e.HasIndex(x=>new{x.AccountId,x.Purpose,x.CreatedAt});
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.AccountId);
    }
}
public sealed class IdentityDocumentConfiguration : IEntityTypeConfiguration<IdentityDocument>
{
    public void Configure(EntityTypeBuilder<IdentityDocument> e)
    {
        e.ToTable("identity_documents");
        e.Property(x=>x.Id).HasColumnName("id");
        e.Property(x=>x.AccountId).HasColumnName("account_id");
        e.Property(x=>x.DocumentType).HasColumnName("document_type").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<IdentityDocumentType>>();
        e.Property(x=>x.DocumentVersion).HasColumnName("document_version");
        e.Property(x=>x.FileId).HasColumnName("file_id");
        e.Property(x=>x.DocumentNumberEncrypted).HasColumnName("document_number_encrypted");
        e.Property(x=>x.LegalNameEncrypted).HasColumnName("legal_name_encrypted");
        e.Property(x=>x.BirthDate).HasColumnName("birth_date");
        e.Property(x=>x.LicenseCategory).HasColumnName("license_category").HasMaxLength(20);
        e.Property(x=>x.ExpiresOn).HasColumnName("expires_on");
        e.Property(x=>x.DocumentStatus).HasColumnName("document_status").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<DocumentStatus>>();
        e.Property(x=>x.ReviewedById).HasColumnName("reviewed_by_id");
        e.Property(x=>x.ReviewedAt).HasColumnName("reviewed_at");
        e.Property(x=>x.RejectionReason).HasColumnName("rejection_reason").HasMaxLength(1000);
        e.Property(x=>x.IsCurrent).HasColumnName("is_current");
        e.Property(x=>x.UploadedAt).HasColumnName("uploaded_at");
        e.Property(x=>x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x=>new{x.AccountId,x.DocumentType,x.DocumentVersion}).IsUnique();
        e.HasIndex(x=>new{x.AccountId,x.DocumentType}).IsUnique().HasFilter("[is_current] = 1");
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.AccountId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.ReviewedById);
        e.HasOne<StoredFile>().WithMany().HasForeignKey(x=>x.FileId);
    }
}
public sealed class OwnerApplicationConfiguration : IEntityTypeConfiguration<OwnerApplication>
{
    public void Configure(EntityTypeBuilder<OwnerApplication> e)
    {
        e.ToTable("owner_applications");
        e.Property(x=>x.Id).HasColumnName("id");
        e.Property(x=>x.AccountId).HasColumnName("account_id");
        e.Property(x=>x.ApplicationStatus).HasColumnName("application_status").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<OwnerApplicationStatus>>();
        e.Property(x=>x.Reason).HasColumnName("reason").HasMaxLength(1000);
        e.Property(x=>x.ReviewReason).HasColumnName("review_reason").HasMaxLength(1000);
        e.Property(x=>x.ReviewedById).HasColumnName("reviewed_by_id");
        e.Property(x=>x.ReviewedAt).HasColumnName("reviewed_at");
        e.Property(x=>x.CreatedAt).HasColumnName("created_at");
        e.Property(x=>x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x=>x.AccountId).IsUnique().HasFilter("[application_status] = 'PENDING'");
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.AccountId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.ReviewedById);
    }
}
public sealed class AccountStatusHistoryConfiguration : IEntityTypeConfiguration<AccountStatusHistory>
{
    public void Configure(EntityTypeBuilder<AccountStatusHistory> e)
    {
        e.ToTable("account_status_history");
        e.Property(x=>x.Id).HasColumnName("id");
        e.Property(x=>x.AccountId).HasColumnName("account_id");
        e.Property(x=>x.AccountStatus).HasColumnName("account_status").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<AccountStatus>>();
        e.Property(x=>x.VerificationStatus).HasColumnName("verification_status").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<VerificationStatus>>();
        e.Property(x=>x.EffectiveRolesJson).HasColumnName("effective_roles_json");
        e.Property(x=>x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80);
        e.Property(x=>x.ActorId).HasColumnName("actor_id");
        e.Property(x=>x.EffectiveAt).HasColumnName("effective_at");
        e.Property(x=>x.RecordedAt).HasColumnName("recorded_at");
        e.HasIndex(x=>new{x.AccountId,x.EffectiveAt});
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.AccountId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.ActorId);
    }
}
