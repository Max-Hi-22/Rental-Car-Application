using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed class OwnerSettlement
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid OwnerId { get; set; }
    public SettlementStatus SettlementStatus { get; set; }
    public DateTimeOffset? RecognizedAt { get; set; }
    public byte[] Version { get; set; } = Array.Empty<byte>();
}