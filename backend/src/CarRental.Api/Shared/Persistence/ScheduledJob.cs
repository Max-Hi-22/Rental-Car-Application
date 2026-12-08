namespace CarRental.Api.Shared.Persistence;
public sealed class ScheduledJob
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string JobType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string JobKey { get; set; } = string.Empty;
    public DateTimeOffset DueAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public int AttemptCount { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public DateTimeOffset? LeasedUntil { get; set; }
    public string? LastError { get; set; }
    public byte[] Version { get; set; } = [];
}
