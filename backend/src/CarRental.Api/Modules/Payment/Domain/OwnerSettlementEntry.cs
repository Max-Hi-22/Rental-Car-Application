namespace CarRental.Api.Modules.Payment.Domain;

public static class OwnerSettlementEntryKinds
{
    public const string CustomerRental = "CUSTOMER_RENTAL";
    public const string AdminSubsidy = "ADMIN_SUBSIDY";
    public const string CancellationFee = "CANCELLATION_FEE";
    public const string Reversal = "REVERSAL";
}

public sealed class OwnerSettlementEntry
{
    public Guid Id { get; set; }
    public Guid SettlementId { get; set; }
    public Guid BookingId { get; set; }
    public Guid OwnerId { get; set; }
    public string EntryKind { get; set; } = string.Empty;
    public long Amount { get; set; }   // signed
    public Guid? ReversedEntryId { get; set; }
    public Guid SourceEventId { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}