using CarRental.Api.Modules.Account.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Security;

namespace CarRental.Api.Shared.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();
    public DbSet<StoredFile> Files => Set<StoredFile>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();
    public DbSet<ScheduledJob> ScheduledJobs => Set<ScheduledJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("dbo");
        ConfigureIdentity(modelBuilder);
        ConfigureShared(modelBuilder);
        // Each module contributes IEntityTypeConfiguration<T> in its Infrastructure folder.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        // Preserve domain history; all FK deletes require explicit decisions.
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
            foreach (var fk in entity.GetForeignKeys())
                fk.DeleteBehavior = DeleteBehavior.NoAction;
    }

    private static void ConfigureIdentity(ModelBuilder modelBuilder)
    {
        var u = modelBuilder.Entity<ApplicationUser>();
        u.ToTable("accounts", t => {
            t.HasCheckConstraint("CK_accounts_status", "[account_status] IN ('ACTIVE','LOCKED','DEACTIVATED')");
            t.HasCheckConstraint("CK_accounts_verification", "[verification_status] IN ('UNVERIFIED','PENDING','VERIFIED','REJECTED','EXPIRED')");
        });
        u.Property(x => x.Id).HasColumnName("id");
        u.Property(x => x.Email).HasColumnName("email").HasMaxLength(254).IsRequired();
        u.Property(x => x.NormalizedEmail).HasColumnName("normalized_email").HasMaxLength(254).IsRequired();
        u.HasIndex(x => x.NormalizedEmail).IsUnique();
        u.Property(x => x.UserName).HasColumnName("user_name").HasMaxLength(254).IsRequired();
        u.Property(x => x.NormalizedUserName).HasColumnName("normalized_user_name").HasMaxLength(254).IsRequired();
        u.Property(x => x.EmailConfirmed).HasColumnName("email_confirmed");
        u.Property(x => x.PasswordHash).HasColumnName("password_hash");
        u.Property(x => x.SecurityStamp).HasColumnName("security_stamp");
        u.Property(x => x.ConcurrencyStamp).HasColumnName("concurrency_stamp");
        u.Property(x => x.PhoneNumber).HasColumnName("phone_number").HasMaxLength(32);
        u.Property(x => x.PhoneNumberConfirmed).HasColumnName("phone_number_confirmed");
        u.Property(x => x.TwoFactorEnabled).HasColumnName("two_factor_enabled");
        u.Property(x => x.LockoutEnd).HasColumnName("lockout_end");
        u.Property(x => x.LockoutEnabled).HasColumnName("lockout_enabled");
        u.Property(x => x.AccessFailedCount).HasColumnName("access_failed_count");
        u.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(100);
        u.Property(x => x.AccountStatus).HasColumnName("account_status").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<AccountStatus>>();
        u.Property(x => x.VerificationStatus).HasColumnName("verification_status").HasColumnType("varchar(48)").HasConversion<WireEnumValueConverter<VerificationStatus>>();
        u.Property(x => x.DateOfBirth).HasColumnName("date_of_birth");
        u.Property(x => x.LegalNameEncrypted).HasColumnName("legal_name_encrypted");
        u.Property(x => x.SecurityVersion).HasColumnName("security_version");
        u.Property(x => x.IsDemo).HasColumnName("is_demo");
        u.Property(x => x.DeactivatedAt).HasColumnName("deactivated_at");
        u.Property(x => x.CreatedAt).HasColumnName("created_at");
        u.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        u.Property(x => x.Version).HasColumnName("version").IsRowVersion();

        var r = modelBuilder.Entity<ApplicationRole>();
        r.ToTable("roles");
        r.Property(x => x.Id).HasColumnName("id");
        r.Property(x => x.Name).HasColumnName("name").HasMaxLength(48).IsRequired();
        r.Property(x => x.NormalizedName).HasColumnName("normalized_name").HasMaxLength(48).IsRequired();
        r.Property(x => x.ConcurrencyStamp).HasColumnName("concurrency_stamp");
        var roles = new[] { RoleNames.Guest, RoleNames.Renter, RoleNames.VehicleOwner, RoleNames.Admin };
        for (var i = 0; i < roles.Length; i++)
        {
            var id = Guid.Parse($"00000000-0000-4000-8000-{i+1:000000000000}");
            r.HasData(new ApplicationRole { Id = id, Name = roles[i], NormalizedName = roles[i], ConcurrencyStamp = id.ToString() });
        }
        var ur = modelBuilder.Entity<IdentityUserRole<Guid>>();
        ur.ToTable("account_roles"); ur.Property(x => x.UserId).HasColumnName("account_id"); ur.Property(x => x.RoleId).HasColumnName("role_id");
        var ul = modelBuilder.Entity<IdentityUserLogin<Guid>>();
        ul.ToTable("account_external_logins"); ul.Property(x => x.UserId).HasColumnName("account_id");
        ul.Property(x => x.LoginProvider).HasColumnName("login_provider"); ul.Property(x => x.ProviderKey).HasColumnName("provider_key"); ul.Property(x => x.ProviderDisplayName).HasColumnName("provider_display_name");
        var uc = modelBuilder.Entity<IdentityUserClaim<Guid>>();
        uc.ToTable("account_claims"); uc.Property(x => x.Id).HasColumnName("id"); uc.Property(x => x.UserId).HasColumnName("account_id"); uc.Property(x => x.ClaimType).HasColumnName("claim_type"); uc.Property(x => x.ClaimValue).HasColumnName("claim_value");
        var rc = modelBuilder.Entity<IdentityRoleClaim<Guid>>();
        rc.ToTable("role_claims"); rc.Property(x => x.Id).HasColumnName("id"); rc.Property(x => x.RoleId).HasColumnName("role_id"); rc.Property(x => x.ClaimType).HasColumnName("claim_type"); rc.Property(x => x.ClaimValue).HasColumnName("claim_value");
        var ut = modelBuilder.Entity<IdentityUserToken<Guid>>();
        ut.ToTable("account_tokens"); ut.Property(x => x.UserId).HasColumnName("account_id"); ut.Property(x => x.LoginProvider).HasColumnName("login_provider"); ut.Property(x => x.Name).HasColumnName("name"); ut.Property(x => x.Value).HasColumnName("value");
    }

    private static void ConfigureShared(ModelBuilder modelBuilder)
    {
        {
            var e = modelBuilder.Entity<AuthSession>();
            e.ToTable("auth_sessions");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AccountId).HasColumnName("account_id");
            e.Property(x => x.RefreshTokenHash).HasColumnName("refresh_token_hash").HasColumnType("binary(32)");
            e.Property(x => x.FamilyId).HasColumnName("family_id");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.Property(x => x.RevokedAt).HasColumnName("revoked_at");
            e.Property(x => x.ReplacedBySessionId).HasColumnName("replaced_by_session_id");
            e.Property(x => x.SecurityVersion).HasColumnName("security_version");
            e.Property(x => x.LastUsedAt).HasColumnName("last_used_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => x.RefreshTokenHash).IsUnique();
            e.HasIndex(x => x.FamilyId);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AccountId);
            e.HasOne<AuthSession>().WithMany().HasForeignKey(x => x.ReplacedBySessionId);
        }
        {
            var e = modelBuilder.Entity<StoredFile>();
            e.ToTable("files");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.OwnerAccountId).HasColumnName("owner_account_id");
            e.Property(x => x.StorageKey).HasColumnName("storage_key").HasMaxLength(300);
            e.Property(x => x.AccessLevel).HasColumnName("access_level").HasColumnType("varchar(48)");
            e.Property(x => x.Category).HasColumnName("category").HasColumnType("varchar(48)");
            e.Property(x => x.ContentType).HasColumnName("content_type").HasMaxLength(100);
            e.Property(x => x.SizeBytes).HasColumnName("size_bytes");
            e.Property(x => x.Sha256).HasColumnName("sha256").HasColumnType("binary(32)");
            e.Property(x => x.OriginalName).HasColumnName("original_name").HasMaxLength(255);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.DeletedAt).HasColumnName("deleted_at");
            e.HasIndex(x => x.StorageKey).IsUnique();
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.OwnerAccountId);
        }
        {
            var e = modelBuilder.Entity<Notification>();
            e.ToTable("notifications");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.RecipientId).HasColumnName("recipient_id");
            e.Property(x => x.EventId).HasColumnName("event_id");
            e.Property(x => x.NotificationType).HasColumnName("notification_type").HasMaxLength(80);
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(200);
            e.Property(x => x.Message).HasColumnName("message").HasMaxLength(1000);
            e.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(48);
            e.Property(x => x.EntityId).HasColumnName("entity_id");
            e.Property(x => x.ReadAt).HasColumnName("read_at");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.HasIndex(x => new { x.RecipientId, x.EventId, x.NotificationType }).IsUnique();
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RecipientId);
        }
        {
            var e = modelBuilder.Entity<AuditLog>();
            e.ToTable("audit_logs");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ActorId).HasColumnName("actor_id");
            e.Property(x => x.Module).HasColumnName("module").HasMaxLength(32);
            e.Property(x => x.Action).HasColumnName("action").HasMaxLength(80);
            e.Property(x => x.EntityType).HasColumnName("entity_type").HasMaxLength(48);
            e.Property(x => x.EntityId).HasColumnName("entity_id");
            e.Property(x => x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80);
            e.Property(x => x.MetadataJson).HasColumnName("metadata_json");
            e.Property(x => x.OccurredAt).HasColumnName("occurred_at");
            e.Property(x => x.RecordedAt).HasColumnName("recorded_at");
            e.HasIndex(x => x.OccurredAt);
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorId);
        }
        {
            var e = modelBuilder.Entity<OutboxMessage>();
            e.ToTable("outbox_messages");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.EventType).HasColumnName("event_type").HasMaxLength(80);
            e.Property(x => x.AggregateId).HasColumnName("aggregate_id");
            e.Property(x => x.SchemaVersion).HasColumnName("schema_version");
            e.Property(x => x.PayloadJson).HasColumnName("payload_json");
            e.Property(x => x.OccurredAt).HasColumnName("occurred_at");
            e.Property(x => x.NextAttemptAt).HasColumnName("next_attempt_at");
            e.Property(x => x.AttemptCount).HasColumnName("attempt_count");
            e.Property(x => x.ProcessedAt).HasColumnName("processed_at");
            e.Property(x => x.LastError).HasColumnName("last_error").HasMaxLength(1000);
            e.Property(x => x.LeasedUntil).HasColumnName("leased_until");
            e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
            e.HasIndex(x => new { x.ProcessedAt, x.NextAttemptAt });
        }
        {
            var e = modelBuilder.Entity<ProcessedEvent>();
            e.ToTable("processed_events");
            e.Property(x => x.Consumer).HasColumnName("consumer").HasMaxLength(80);
            e.Property(x => x.EventId).HasColumnName("event_id");
            e.Property(x => x.ProcessedAt).HasColumnName("processed_at");
            e.HasKey(x => new { x.Consumer, x.EventId });
        }
        {
            var e = modelBuilder.Entity<IdempotencyKey>();
            e.ToTable("idempotency_keys");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AccountId).HasColumnName("account_id");
            e.Property(x => x.Operation).HasColumnName("operation").HasMaxLength(80);
            e.Property(x => x.Key).HasColumnName("idempotency_key").HasMaxLength(128);
            e.Property(x => x.RequestHash).HasColumnName("request_hash").HasColumnType("binary(32)");
            e.Property(x => x.ResultStatus).HasColumnName("result_status");
            e.Property(x => x.ResourceId).HasColumnName("resource_id");
            e.Property(x => x.ResultJson).HasColumnName("result_json");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.HasIndex(x => new { x.AccountId, x.Operation, x.Key }).IsUnique();
            e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AccountId);
        }
        {
            var e = modelBuilder.Entity<ScheduledJob>();
            e.ToTable("scheduled_jobs");
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.JobType).HasColumnName("job_type").HasMaxLength(80);
            e.Property(x => x.EntityId).HasColumnName("entity_id");
            e.Property(x => x.JobKey).HasColumnName("job_key").HasMaxLength(128);
            e.Property(x => x.DueAt).HasColumnName("due_at");
            e.Property(x => x.Status).HasColumnName("status").HasColumnType("varchar(48)");
            e.Property(x => x.AttemptCount).HasColumnName("attempt_count");
            e.Property(x => x.NextAttemptAt).HasColumnName("next_attempt_at");
            e.Property(x => x.LeasedUntil).HasColumnName("leased_until");
            e.Property(x => x.LastError).HasColumnName("last_error").HasMaxLength(1000);
            e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
            e.HasIndex(x => x.JobKey).IsUnique();
            e.HasIndex(x => new { x.Status, x.DueAt });
        }
    }
}
