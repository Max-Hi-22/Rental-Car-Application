using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Shared.Contracts;
public sealed record QuoteRequest(Guid VehicleId, DateTimeOffset ScheduledStartAt, DateTimeOffset ScheduledEndAt, string? PromotionCode);
public sealed record QuoteInputDto(Guid AccountId, Guid VehicleId, DateTimeOffset ScheduledStartAt, DateTimeOffset ScheduledEndAt, string? PromotionCode);
public sealed record RentalQuoteDto(Guid QuoteId, Guid VehicleId, DateTimeOffset ScheduledStartAt, DateTimeOffset ScheduledEndAt, PricingMode PricingMode, int DurationMinutes, int BillableUnits, long UnitRate, long BaseRentalFee, long DiscountAmount, long TotalRentalFee, long AdvancePaymentAmount, long RemainingRentalFee, long? AdminSubsidyAmount, long? OwnerDiscountAmount, long? OwnerRentalEntitlement, string Currency, string? PromotionCode, Guid? PromotionId, int? PromotionVersion, FundingSource? FundingSource, DateTimeOffset ExpiresAt, string BillingPolicyVersion, string CancellationPolicyVersion, string CollateralPolicyVersion, long CollateralRequiredAmount, IReadOnlyList<CollateralType> AllowedCollateralTypes);
public sealed record QuoteValidationResultDto(bool IsValid, string? ReasonCode, RentalQuoteDto? Quote);
public sealed record CancellationEstimateDto(Guid BookingId, bool CanCancel, string? ReasonCode, string CancellationPolicyVersion, int FeeRateBps, long EligibleAdvanceAmount, long CancellationFeeAmount, long EstimatedRefundAmount, bool IsProvisional, DateTimeOffset CalculatedAt);
public sealed record PaymentSummaryDto(Guid BookingId, long TotalRentalFee, long AdvancePaymentAmount, long RemainingRentalFee, long AppliedAdvanceAmount, long AppliedRemainingAmount, long CancellationEligibleAdvanceAmount, OverallPaymentStatus PaymentStatus, long OutstandingAmount, long PayableAmount, bool PaymentEligible, IReadOnlyList<PaymentKind> EligiblePaymentKinds, long CancellationFeeAmount, long RefundAmount, long RefundPendingAmount, bool HasUnresolvedTransactions, bool CancellationReconciliationPending, DateTimeOffset? RemainingDueAt, bool RemainingOverdue, string Currency, bool IsSimulated);
public sealed record VerifiedPaymentEventDto(Guid TransactionId, Guid BookingId, Guid SessionId, string GatewayReference, long Amount, DateTimeOffset GatewayPaidAt, DateTimeOffset SessionExpiresAt, DateTimeOffset VerifiedAt);
public sealed record PaymentApplicationDecisionDto(Guid BookingId, Guid TransactionId, PaymentApplicationDecision Decision, string? ReasonCode);
public sealed record ReconciliationResultDto(string Status, Guid? TransactionId, DateTimeOffset? GatewayPaidAt);
public sealed record PaymentSessionDto(Guid SessionId, Guid BookingId, PaymentKind PaymentKind, PaymentMethod PaymentMethod, PaymentSessionStatus SessionStatus, long Amount, DateTimeOffset ExpiresAt, string? CheckoutUrl, DateTimeOffset? CashDueAt, bool IsSimulated);
public sealed record PaymentTransactionDto(Guid TransactionId, Guid BookingId, PaymentKind PaymentKind, PaymentMethod PaymentMethod, PaymentTransactionStatus TransactionStatus, PaymentApplicationStatus ApplicationStatus, long Amount, DateTimeOffset? GatewayPaidAt, DateTimeOffset RecordedAt, string? ReasonCode, bool IsSimulated);
public sealed record RefundDto(Guid RefundId, Guid BookingId, Guid TransactionId, long Amount, RefundStatus RefundStatus, RefundMethod RefundMethod, string ReasonCode, DateTimeOffset? RefundedAt, DateTimeOffset CreatedAt, bool IsSimulated);
public sealed record OwnerSettlementDto(Guid BookingId, Guid OwnerId, SettlementStatus SettlementStatus, long CustomerRentalAmount, long AdminSubsidyAmount, long CancellationFeeAmount, long TotalEntitlementAmount, DateTimeOffset? RecognizedAt, bool IsSimulated);
public interface IPaymentQuoteService
{
    Task<RentalQuoteDto> CreateQuoteAsync(QuoteInputDto input, CancellationToken cancellationToken);
    Task<RentalQuoteDto> GetQuoteAsync(Guid quoteId, CancellationToken cancellationToken);
    Task<QuoteValidationResultDto> ValidateQuoteAsync(Guid quoteId, QuoteInputDto input, CancellationToken cancellationToken);
    Task<CancellationEstimateDto> GetCancellationEstimateAsync(Guid bookingId, CancellationReasonCode reasonCode, DateTimeOffset now, CancellationToken cancellationToken);
}
public interface IPaymentBookingService
{
    Task InitializeObligationsAsync(BookingFinancialSnapshotDto snapshot, CancellationToken cancellationToken);
    Task<PaymentSummaryDto> GetPaymentSummaryAsync(Guid bookingId, CancellationToken cancellationToken);
    // Read-only financial gate. False only when all financial obligations are known to be closed.
    // Joins an existing transaction; the payment lock must follow account/vehicle/booking locks.
    Task<bool> HasOpenFinancialObligationsAsync(Guid bookingId, CancellationToken cancellationToken);
    Task<ReconciliationResultDto> ReconcileAdvanceAsync(Guid bookingId, CancellationToken cancellationToken);
    Task ApplyBookingPaymentDecisionAsync(PaymentApplicationDecisionDto decision, CancellationToken cancellationToken);
    Task ProcessCancellationAsync(BookingCancellationInstructionDto instruction, CancellationToken cancellationToken);
    Task OnTripCompletedAsync(Guid bookingId, CancellationToken cancellationToken);
    Task OnExceptionChangedAsync(Guid bookingId, CancellationToken cancellationToken);
}
// Provider-specific callback data is allowed only at the gateway boundary.
public sealed record GatewaySessionRequest(string MerchantReference, long Amount, DateTimeOffset ExpiresAt, string ReturnUrl, string ClientIp);
public sealed record GatewaySessionResult(string MerchantReference, string CheckoutUrl);
public sealed record GatewayTransactionResult(string MerchantReference, string? GatewayReference, long Amount, string Status, DateTimeOffset? GatewayPaidAt, bool IsVerified);
public sealed record GatewayRefundRequest(string RefundReference, string MerchantReference, string GatewayReference, long Amount, long OriginalAmount, DateTimeOffset GatewayPaidAt, DateTimeOffset SessionCreatedAt);
public sealed record GatewayRefundResult(string RefundReference, string Status, long Amount, DateTimeOffset? RefundedAt, bool IsVerified);
public interface IPaymentGateway
{
    Task<GatewaySessionResult> CreateSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken);
    Task<GatewayTransactionResult> VerifyCallbackAsync(IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken);
    Task<GatewayTransactionResult> QueryTransactionAsync(string merchantReference, DateTimeOffset sessionCreatedAt, CancellationToken cancellationToken);
    Task<GatewayRefundResult> RequestRefundAsync(GatewayRefundRequest request, CancellationToken cancellationToken);
    Task<GatewayRefundResult> QueryRefundAsync(string refundReference, CancellationToken cancellationToken);
}
