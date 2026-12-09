using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public static class PaymentObligationFactory
{
    // Creates the advance and remaining obligations of a booking. Amounts must add up to the total.
    public static bool TryCreate(
        Guid bookingId, long totalRentalFee, long advanceAmount, long remainingAmount,
        out IReadOnlyList<PaymentRecord> records)
    {
        records = [];

        if (bookingId == Guid.Empty || advanceAmount < 1 || remainingAmount < 1)
            return false;
        if (checked(advanceAmount + remainingAmount) != totalRentalFee)
            return false;

        records =
        [
            NewRecord(bookingId, PaymentKind.Advance, advanceAmount),
            NewRecord(bookingId, PaymentKind.Remaining, remainingAmount)
        ];
        return true;
    }

    private static PaymentRecord NewRecord(Guid bookingId, PaymentKind kind, long expectedAmount) => new()
    {
        Id = Guid.NewGuid(),
        BookingId = bookingId,
        PaymentKind = kind,
        ExpectedAmount = expectedAmount,
        AppliedAmount = 0,
        PaymentRecordStatus = PaymentRecordStatus.Unpaid
    };
}