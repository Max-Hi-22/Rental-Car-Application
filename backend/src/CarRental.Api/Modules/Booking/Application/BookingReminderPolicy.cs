using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Booking.Application;

public static class BookingReminderPolicy
{
    public static DateTimeOffset DueAt(DateTimeOffset deadline, TimeSpan lead, DateTimeOffset now)
        => deadline - lead > now ? deadline - lead : now;

    public static bool ShouldNotify(string type, RentalBooking b, DateTimeOffset now) => type switch
    {
        "BOOKING_RESPONSE_REMINDER" => b.BookingStatus == BookingStatus.Pending && now < b.ResponseDeadlineAt,
        "BOOKING_PAYMENT_REMINDER" => b.BookingStatus == BookingStatus.Accepted && b.HoldExpiresAt is { } hold && now < hold,
        "BOOKING_PICKUP_REMINDER" => b.BookingStatus == BookingStatus.Confirmed && now < b.ScheduledStartAt,
        "BOOKING_RETURN_REMINDER" => b.BookingStatus == BookingStatus.InProgress && now < b.ScheduledEndAt,
        _ => false
    };
}
