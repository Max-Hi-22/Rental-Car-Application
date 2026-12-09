namespace CarRental.Api.Modules.Payment.Domain;

public sealed class PaymentAuditHistory
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
    public Guid? ActorId { get; set; }
    public string Source { get; set; } = string.Empty;
    public string? ReasonCode { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public string? SanitizedJson { get; set; }
}