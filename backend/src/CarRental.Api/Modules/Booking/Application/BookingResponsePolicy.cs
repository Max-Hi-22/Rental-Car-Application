using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Booking.Application;

public static class BookingResponsePolicy
{
    public static void EnsureOwnerCanRespond(RentalBooking booking, Guid ownerId, DateTimeOffset now)
    {
        if (ownerId == Guid.Empty || booking.OwnerId != ownerId)
            throw new BookingRequestException("BOOKING_NOT_FOUND", 404);
        if (booking.BookingStatus != BookingStatus.Pending)
            throw new BookingRequestException("BOOKING_STATE_CONFLICT", 409);
        if (!BookingRules.CanRespond(now, booking.ResponseDeadlineAt))
            throw new BookingRequestException("BOOKING_DEADLINE_PASSED", 409);
    }

    public static string NormalizeRejectReason(string? reason)
    {
        var result = reason?.Trim();
        if (string.IsNullOrEmpty(result) || result.Length > 1000)
            throw new BookingRequestException("INVALID_REJECTION_REASON", 400);
        return result;
    }

    public static BookingReservation CreateHold(RentalBooking booking, DateTimeOffset now)
    {
        EnsureOwnerCanRespond(booking, booking.OwnerId, now);
        var expires = BookingRules.HoldDeadline(now, booking.ScheduledStartAt);
        if (!BookingRules.CanOpenAdvanceSession(now, expires))
            throw new BookingRequestException("BOOKING_DEADLINE_PASSED", 409);
        return new BookingReservation
        {
            Id = Guid.NewGuid(), BookingId = booking.Id, VehicleId = booking.VehicleId,
            StartAt = booking.ScheduledStartAt, ScheduledEndAt = booking.ScheduledEndAt,
            BlockedUntilAt = BookingRules.BlockedUntil(booking.ScheduledEndAt),
            ReservationStatus = ReservationStatus.Held, HoldExpiresAt = expires
        };
    }
}
