using Microsoft.AspNetCore.Identity;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Account.Domain;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Unverified;
    public DateOnly? DateOfBirth { get; set; }
    public byte[]? LegalNameEncrypted { get; set; }
    public int SecurityVersion { get; set; } = 1;
    public bool IsDemo { get; set; }
    public DateTimeOffset? DeactivatedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public byte[] Version { get; set; } = [];
}
