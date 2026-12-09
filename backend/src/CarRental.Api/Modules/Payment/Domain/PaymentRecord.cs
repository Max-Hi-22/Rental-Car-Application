using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed class PaymentRecord
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public PaymentKind PaymentKind { get; set; }
    public long ExpectedAmount { get; set; }
    public long AppliedAmount { get; set; }
    public PaymentRecordStatus PaymentRecordStatus { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public byte[] Version { get; set; } = Array.Empty<byte>();
}