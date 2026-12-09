using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed class PaymentTransaction
{
    public Guid Id { get; set; }
    public Guid PaymentId { get; set; }
    public Guid SessionId { get; set; }
    public Guid BookingId { get; set; }
    public string? GatewayReference { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentTransactionStatus TransactionStatus { get; set; }
    public PaymentApplicationStatus ApplicationStatus { get; set; }
    public long Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public DateTimeOffset? GatewayPaidAt { get; set; }
    public DateTimeOffset? CallbackReceivedAt { get; set; }
    public DateTimeOffset? VerifiedAt { get; set; }
    public DateTimeOffset? AppliedAt { get; set; }
    public string? ReasonCode { get; set; }
    public bool IsSimulated { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public byte[] Version { get; set; } = Array.Empty<byte>();
}