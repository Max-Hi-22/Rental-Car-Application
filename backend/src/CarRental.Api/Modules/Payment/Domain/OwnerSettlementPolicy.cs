using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed record SettlementLine(string EntryKind, long Amount);

public static class OwnerSettlementPolicy
{
    // Rental earnings are recognised only for a completed, fully paid booking without a blocking exception.
    public static bool CanSettleRental(
        BookingStatus status, long totalRentalFee, long appliedAdvance, long appliedRemaining, bool hasBlockingException)
        => status == BookingStatus.Completed
           && !hasBlockingException
           && appliedAdvance > 0
           && checked(appliedAdvance + appliedRemaining) >= totalRentalFee;

    // One line for the customer amount and one for the admin-funded subsidy, only when nonzero.
    public static IReadOnlyList<SettlementLine> RentalLines(long totalRentalFee, long adminSubsidyAmount)
    {
        var lines = new List<SettlementLine>();
        if (totalRentalFee > 0)
            lines.Add(new SettlementLine(OwnerSettlementEntryKinds.CustomerRental, totalRentalFee));
        if (adminSubsidyAmount > 0)
            lines.Add(new SettlementLine(OwnerSettlementEntryKinds.AdminSubsidy, adminSubsidyAmount));
        return lines;
    }
}