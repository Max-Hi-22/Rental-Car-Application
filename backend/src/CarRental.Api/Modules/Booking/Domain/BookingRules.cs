using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Booking.Domain;

public static class BookingRules
{
    public static readonly TimeSpan MinimumRental = TimeSpan.FromHours(2);
    public static readonly TimeSpan MaximumRental = TimeSpan.FromDays(30);
    public static readonly TimeSpan Buffer = TimeSpan.FromHours(2);
    public static readonly TimeSpan PaymentSession = TimeSpan.FromMinutes(15);

    public static string? ValidateRentalPeriod(DateTimeOffset start, DateTimeOffset end, DateTimeOffset now)
    {
        if (start.Ticks % TimeSpan.TicksPerMinute != 0 || end.Ticks % TimeSpan.TicksPerMinute != 0)
            return "INVALID_RENTAL_PERIOD";
        if (start <= now || end <= start) return "INVALID_RENTAL_PERIOD";
        var duration = end - start;
        if (duration < MinimumRental || duration > MaximumRental) return "INVALID_RENTAL_PERIOD";
        if (ResponseDeadline(now, start) <= now) return "BOOKING_DEADLINE_PASSED";
        return null;
    }

    public static DateTimeOffset ResponseDeadline(DateTimeOffset createdAt, DateTimeOffset start)
        => Min(createdAt.AddHours(24), start - PaymentSession);

    public static DateTimeOffset HoldDeadline(DateTimeOffset acceptedAt, DateTimeOffset start)
        => Min(acceptedAt.AddHours(1), start);

    public static DateTimeOffset ReconciliationDeadline(DateTimeOffset holdExpiresAt, DateTimeOffset start)
        => Min(holdExpiresAt.AddMinutes(30), start);

    public static DateTimeOffset BlockedUntil(DateTimeOffset end) => end + Buffer;
    public static DateTimeOffset NoShowThreshold(DateTimeOffset start, DateTimeOffset end)
        => Min(start.AddHours(2), end);

    public static bool CanRespond(DateTimeOffset now, DateTimeOffset responseDeadline) => now < responseDeadline;
    public static bool CanOpenAdvanceSession(DateTimeOffset now, DateTimeOffset holdExpiresAt)
        => now < holdExpiresAt && now + PaymentSession <= holdExpiresAt;

    // Half-open effective intervals. Apply the buffer once, before calling Overlaps.
    public static bool Overlaps(DateTimeOffset aStart, DateTimeOffset aEnd, DateTimeOffset bStart, DateTimeOffset bEnd)
        => aStart < aEnd && bStart < bEnd && aStart < bEnd && bStart < aEnd;

    public static bool RentalIntervalsOverlap(DateTimeOffset aStart, DateTimeOffset aEnd, DateTimeOffset bStart, DateTimeOffset bEnd)
        => Overlaps(aStart, BlockedUntil(aEnd), bStart, BlockedUntil(bEnd));

    // Necessary state/source guard only. Application services must also check authorization,
    // timestamps, payment proof, reservation, exception evidence and transaction locks.
    public static bool CanTransition(BookingStatus from, BookingStatus to, TransitionSource source,
        bool verifiedNoTrip = false) => (from, to, source) switch
    {
        (BookingStatus.Pending, BookingStatus.Accepted, TransitionSource.Owner) => true,
        (BookingStatus.Pending, BookingStatus.Rejected, TransitionSource.Owner or TransitionSource.SystemPayment) => true,
        (BookingStatus.Pending, BookingStatus.Cancelled, TransitionSource.Renter) => true,
        (BookingStatus.Pending, BookingStatus.Expired, TransitionSource.SystemExpiry) => true,
        (BookingStatus.Accepted, BookingStatus.Confirmed, TransitionSource.SystemPayment) => true,
        (BookingStatus.Accepted, BookingStatus.Expired, TransitionSource.SystemExpiry) => true,
        (BookingStatus.Accepted or BookingStatus.Confirmed, BookingStatus.Cancelled,
            TransitionSource.Renter or TransitionSource.Owner) => true,
        (BookingStatus.Accepted or BookingStatus.Confirmed or BookingStatus.InProgress or BookingStatus.Completed,
            BookingStatus.Cancelled, TransitionSource.AdminException) => verifiedNoTrip,
        (BookingStatus.Confirmed, BookingStatus.InProgress, TransitionSource.SystemSchedule or TransitionSource.AdminException) => true,
        (BookingStatus.InProgress, BookingStatus.Completed, TransitionSource.SystemSchedule or TransitionSource.AdminException or TransitionSource.Owner) => true,
        _ => false
    };

    public static bool CanCancelNormally(BookingStatus status, bool isRenter, DateTimeOffset now, DateTimeOffset start)
        => now < start && (status is BookingStatus.Accepted or BookingStatus.Confirmed ||
            (isRenter && status == BookingStatus.Pending));

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a <= b ? a : b;
}
