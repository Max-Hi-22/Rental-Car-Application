namespace CarRental.Api.Modules.Booking.Domain;

public sealed class VehicleSafetyBlock
{
    public Guid Id { get; init; }
    public Guid VehicleId { get; init; }
    public Guid BookingId { get; init; }
    public Guid? ExceptionId { get; init; }
    public DateTimeOffset BlockedFromAt { get; init; }
    public DateTimeOffset? ReleasedAt { get; set; }
    // Preserve evidence time separately from the audit/recording time.
    public DateTimeOffset? KnownSafeAt { get; set; }
    public string? ReleaseReason { get; set; }
    public Guid? ReleasedById { get; set; }
    public byte[] Version { get; set; } = [];
}

public static class SafetyBlockPolicy
{
    public static bool CanRelease(DateTimeOffset knownSafeAt, DateTimeOffset now) =>
        knownSafeAt != default && knownSafeAt <= now;

    public static DateTimeOffset EffectiveEnd(DateTimeOffset? knownSafeAt) =>
        knownSafeAt is { } safe ? BookingRules.BlockedUntil(safe) : DateTimeOffset.MaxValue;
}
