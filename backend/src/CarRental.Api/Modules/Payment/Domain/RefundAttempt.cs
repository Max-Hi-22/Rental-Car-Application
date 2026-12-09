using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed class RefundAttempt
{
    public Guid Id { get; set; }
    public Guid RefundId { get; set; }
    public int AttemptNumber { get; set; }
    public string ProviderRequestRef { get; set; } = string.Empty;
    public RefundStatus AttemptStatus { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
    public string? SanitizedResultJson { get; set; }
}