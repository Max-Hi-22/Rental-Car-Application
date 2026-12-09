namespace CarRental.Api.Shared.Errors;

// Stable wire codes from Master Specification 15; retain aliases during migration.
public static class ErrorCodes
{
    public const string UnexpectedError = "UNEXPECTED_ERROR";
    public const string RequestProcessing = "REQUEST_PROCESSING";
    public const string IdempotencyConflict = "IDEMPOTENCY_CONFLICT";
    public const string QuoteChanged = "QUOTE_CHANGED";
    public const string QuoteExpired = "QUOTE_EXPIRED";
    public const string PromotionChanged = "PROMOTION_CHANGED";

    public static string Normalize(string code) => code switch
    {
        "REQUEST_IN_PROGRESS" or "BOOKING_REQUEST_PROCESSING" => RequestProcessing,
        "IDEMPOTENCY_PAYLOAD_MISMATCH" => IdempotencyConflict,
        "PROMOTION_QUOTE_CHANGED" => PromotionChanged,
        "QUOTE_CHANGED_OR_EXPIRED" => QuoteChanged,
        _ => code
    };
}
