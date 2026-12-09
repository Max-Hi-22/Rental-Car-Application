using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Booking.Domain;

public sealed class BookingStatusHistory
{
    public Guid Id { get; init; }
    public Guid BookingId { get; init; }
    public BookingStatus? PreviousStatus { get; init; }
    public BookingStatus NewStatus { get; init; }
    public TransitionSource TransitionSource { get; init; }
    public Guid? ActorId { get; init; }
    public string ReasonCode { get; init; } = string.Empty;
    public string? Reason { get; init; }
    public DateTimeOffset EffectiveAt { get; init; }
    public DateTimeOffset RecordedAt { get; init; }
    public int StateVersion { get; init; }
}
