using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Modules.Account.Domain;
public sealed class AccountActionToken
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public string Purpose { get; set; } = "";
    public byte[] TokenHash { get; set; } = [];
    public int FailedAttempts { get; set; }
    public string? PendingEmail { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
public sealed class IdentityDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public IdentityDocumentType DocumentType { get; set; }
    public int DocumentVersion { get; set; }
    public Guid FileId { get; set; }
    public byte[]? DocumentNumberEncrypted { get; set; }
    public byte[]? LegalNameEncrypted { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? LicenseCategory { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public DocumentStatus DocumentStatus { get; set; } = DocumentStatus.Pending;
    public Guid? ReviewedById { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public string? RejectionReason { get; set; }
    public bool IsCurrent { get; set; } = true;
    public DateTimeOffset UploadedAt { get; set; }
    public byte[] Version { get; set; } = [];
}
public sealed class OwnerApplication
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public OwnerApplicationStatus ApplicationStatus { get; set; } = OwnerApplicationStatus.Pending;
    public string? Reason { get; set; }
    public string? ReviewReason { get; set; }
    public Guid? ReviewedById { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public byte[] Version { get; set; } = [];
}
public sealed class AccountStatusHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public AccountStatus AccountStatus { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public string EffectiveRolesJson { get; set; } = "[]";
    public string ReasonCode { get; set; } = "";
    public Guid? ActorId { get; set; }
    public DateTimeOffset EffectiveAt { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}
