using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class RefundAttemptConfiguration : IEntityTypeConfiguration<RefundAttempt>
{
    public void Configure(EntityTypeBuilder<RefundAttempt> e)
    {
        e.ToTable("refund_attempts", t =>
        {
            t.HasCheckConstraint("CK_refund_attempts_status",
                "[attempt_status] IN ('PENDING','SUCCEEDED','FAILED','UNKNOWN')");
        });
        e.HasKey(x => x.Id);

        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.RefundId).HasColumnName("refund_id");
        e.Property(x => x.AttemptNumber).HasColumnName("attempt_number");
        e.Property(x => x.ProviderRequestRef).HasColumnName("provider_request_ref").HasMaxLength(128).IsRequired();
        e.Property(x => x.AttemptStatus).HasColumnName("attempt_status").HasColumnType("varchar(48)")
            .HasConversion<WireEnumValueConverter<RefundStatus>>();
        e.Property(x => x.RequestedAt).HasColumnName("requested_at");
        e.Property(x => x.RespondedAt).HasColumnName("responded_at");
        e.Property(x => x.SanitizedResultJson).HasColumnName("sanitized_result_json");

        e.HasIndex(x => x.ProviderRequestRef).IsUnique();
        e.HasIndex(x => new { x.RefundId, x.AttemptNumber }).IsUnique();

        e.HasOne<Refund>().WithMany().HasForeignKey(x => x.RefundId);
    }
}