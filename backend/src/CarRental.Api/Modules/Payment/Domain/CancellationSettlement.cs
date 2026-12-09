namespace CarRental.Api.Modules.Payment.Domain;

public sealed class CancellationSettlement
{
    public Guid Id { get; set; }
    public Guid CancellationId { get; set; }
    public Guid BookingId { get; set; }
    public long EligibleAdvanceAmount { get; set; }
    public long CancellationFeeAmount { get; set; }
    public long OrdinaryRefundAmount { get; set; }
    public bool ReconciliationPending { get; set; }
    public DateTimeOffset? SettledAt { get; set; }
    public byte[] Version { get; set; } = Array.Empty<byte>();
}