using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Booking.Domain;

public sealed class BookingReservation
{
    public Guid Id { get; set; }
    public Guid BookingId { get; set; }
    public Guid VehicleId { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset ScheduledEndAt { get; set; }
    public DateTimeOffset BlockedUntilAt { get; set; }
    public ReservationStatus ReservationStatus { get; set; }
    public DateTimeOffset? HoldExpiresAt { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
    public byte[] Version { get; set; } = [];
}
