using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed class PaymentSession
{
    public Guid Id { get; set; }
    public Guid PaymentId { get; set; }
    public Guid BookingId { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public string MerchantReference { get; set; } = string.Empty;   // unique, max 100 characters
    public long ExpectedAmount { get; set; }
    public PaymentSessionStatus SessionStatus { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CashDueAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public byte[] Version { get; set; } = Array.Empty<byte>();
}