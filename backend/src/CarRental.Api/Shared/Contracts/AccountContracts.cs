using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Shared.Contracts;
public sealed record EligibilityResultDto(bool IsEligible, string? ReasonCode, DateTimeOffset EvaluatedAt);
public sealed record AccountContactDto(Guid AccountId, string DisplayName, string? Phone, string Email);
public sealed record AccountSummaryDto(Guid AccountId, string DisplayName, string? Email, AccountStatus AccountStatus, VerificationStatus VerificationStatus, IReadOnlyList<string> EffectiveRoles, DateTimeOffset CreatedAt, string Version);
public sealed record AccountProfileDto(Guid AccountId, string Email, bool EmailVerified, string DisplayName, string? Phone, AccountStatus AccountStatus, VerificationStatus VerificationStatus, IReadOnlyList<string> Roles, IReadOnlyList<string> EffectiveRoles, OwnerApplicationStatus? OwnerApplicationStatus, string Version);
public sealed record AuthSessionDto(string AccessToken, DateTimeOffset ExpiresAt, AccountProfileDto Account);
public sealed record IdentityDocumentDto(Guid DocumentId, IdentityDocumentType DocumentType, int DocumentVersion, DocumentStatus DocumentStatus, DateOnly? ExpiresOn, string? RejectionReason, DateTimeOffset UploadedAt, string Version);
public interface IAccountEligibilityService
{
    Task<EligibilityResultDto> GetRentalEligibilityAsync(Guid accountId, string vehicleType, DateTimeOffset requiredUntil, CancellationToken cancellationToken);
    Task<EligibilityResultDto> GetOwnerEligibilityAsync(Guid ownerId, CancellationToken cancellationToken);
    Task<AccountContactDto> GetAccountContactAsync(Guid accountId, CancellationToken cancellationToken);
    Task<AccountSummaryDto> GetAccountSummaryAsync(Guid accountId, CancellationToken cancellationToken);
}
