namespace CarRental.Api.Shared.Contracts;

/// <summary>Canonical outcomes of IPaymentBookingService.ReconcileAdvanceAsync.</summary>
public static class ReconciliationStatuses
{
    // No successful or unresolved charge remains that could qualify for this advance.
    // Both TransactionId and GatewayPaidAt must be null.
    public const string DefinitiveUnpaid = "DEFINITIVE_UNPAID";

    // Verified charge; nonempty TransactionId and GatewayPaidAt required.
    // Payment must persist it and dispatch the verified event durably, outside its locks.
    public const string VerifiedSuccess = "VERIFIED_SUCCESS";

    // Timeout, unresolved charge or inconclusive provider response; never proves nonpayment.
    public const string Unknown = "UNKNOWN";
}
