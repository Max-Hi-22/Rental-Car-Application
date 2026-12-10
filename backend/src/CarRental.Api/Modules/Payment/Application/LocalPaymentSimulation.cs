using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Application;

// A durable marker distinct from existing DEMO fixtures and actual VNPAY references.
public static class LocalPaymentSimulation
{
    public const string Prefix = "LOCALQR-";
    public static string Reference(Guid id) => Prefix + id.ToString("N");
    public static bool IsReference(string reference) => reference.StartsWith(Prefix, StringComparison.Ordinal);
    public static string CheckoutUrl(Guid id) => $"/payment/simulate?sessionId={id:D}";

    public static bool CanConfirm(PaymentSession session, PaymentRecord payment,
        PaymentEligibilityDto eligibility, DateTimeOffset now)
    {
        // Opening an advance session needs 15 minutes remaining; confirming an existing one does not.
        var eligible = payment.PaymentKind == PaymentKind.Advance
            ? eligibility.BookingStatus == BookingStatus.Accepted && eligibility.HoldExpiresAt > now
            : eligibility.IsEligible;
        return IsReference(session.MerchantReference) && session.PaymentMethod == PaymentMethod.Vnpay
            && eligible && !eligibility.HasBlockingException && session.SessionStatus == PaymentSessionStatus.Pending
            && session.ExpiresAt > now && payment.AppliedAmount == 0 && payment.ExpectedAmount > 0
            && payment.ExpectedAmount == session.ExpectedAmount && eligibility.ExpectedAmount == session.ExpectedAmount
            && payment.PaymentRecordStatus != PaymentRecordStatus.Closed;
    }
}
