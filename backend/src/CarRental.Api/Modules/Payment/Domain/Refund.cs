using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed class Refund
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid TransactionId { get; set; }
    public Guid? CancellationId { get; set; }
    public RefundPurpose RefundPurpose { get; set; }
    public long Amount { get; set; }
    public RefundMethod RefundMethod { get; set; }
    public RefundStatus RefundStatus { get; set; }
    public string? ProviderRef { get; set; }
    public DateTimeOffset? RefundedAt { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public byte[] Version { get; set; } = Array.Empty<byte>();
}