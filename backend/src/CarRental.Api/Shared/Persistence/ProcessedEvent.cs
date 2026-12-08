namespace CarRental.Api.Shared.Persistence;
public sealed class ProcessedEvent
{
    public string Consumer { get; set; } = string.Empty;
    public Guid EventId { get; set; }
    public DateTimeOffset ProcessedAt { get; set; }
}
