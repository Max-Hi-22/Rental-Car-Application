using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Shared.Contracts;
public sealed record OccupancyResultDto(bool IsAvailable, string? ReasonCode, DateTimeOffset? BlockedUntilAt);
public sealed record OccupancyIntervalDto(DateTimeOffset StartAt, DateTimeOffset EndAt, string Kind);
public sealed record PaymentEligibilityDto(Guid BookingId, Guid RenterId, Guid OwnerId, BookingStatus BookingStatus, bool IsEligible, string? ReasonCode, long ExpectedAmount, DateTimeOffset? HoldExpiresAt, bool HasBlockingException);
public sealed record BookingFinancialSnapshotDto(Guid BookingId, Guid RenterId, Guid OwnerId, Guid VehicleId, Guid VehicleIdentityId, BookingStatus BookingStatus, DateTimeOffset ScheduledStartAt, DateTimeOffset ScheduledEndAt, DateTimeOffset? ConfirmedAt, DateTimeOffset? CompletedAt, DateTimeOffset? CancelledAt, long BaseRentalFee, long DiscountAmount, long TotalRentalFee, long AdvancePaymentAmount, long RemainingRentalFee, long AdminSubsidyAmount, long OwnerDiscountAmount, long OwnerRentalEntitlement, FundingSource? FundingSource, Guid? PromotionId, int? PromotionVersion, string Currency, string BillingPolicyVersion, string CancellationPolicyVersion, CancellationReasonCode? CancellationReasonCode, int StateVersion, int TripFlowVersion = 1, DateTimeOffset? PickupReadyAt = null);
public sealed record BookingCancellationInstructionDto(Guid BookingId, Guid CancellationId, Guid? ActorId, CancellationReasonCode CancellationReasonCode, DateTimeOffset CancelledAt, string CancellationPolicyVersion, int FeeRateBps, BookingStatus PriorStatus, int StateVersion);
public sealed record CreateBookingRequest(Guid QuoteId, CollateralType CollateralType, bool CollateralAcknowledged);
public sealed record BookingSummaryDto(Guid BookingId, Guid VehicleId, Guid? RenterId, Guid? OwnerId, string VehicleName, DateTimeOffset ScheduledStartAt, DateTimeOffset ScheduledEndAt, BookingStatus BookingStatus, OverallPaymentStatus PaymentStatus, long TotalRentalFee, string Currency, DateTimeOffset ResponseDeadlineAt, DateTimeOffset? HoldExpiresAt, bool HasBlockingException, DateTimeOffset CreatedAt, string Version);
public sealed record BookingHistoryDto(BookingStatus? PreviousStatus, BookingStatus NewStatus, TransitionSource TransitionSource, DateTimeOffset EffectiveAt, DateTimeOffset RecordedAt, string? ReasonCode);
public sealed record RatingSummaryDto(decimal? AverageRating, int ReviewCount);
public sealed record ReviewReplyDto(Guid ReplyId, string OwnerDisplayName, string Comment, DateTimeOffset UpdatedAt);
public sealed record ReviewDto(Guid ReviewId, Guid VehicleIdentityId, int Rating, string? Comment, string RenterDisplayName, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, ReviewReplyDto? Reply);
public interface IBookingOccupancyReader
{
    Task<OccupancyResultDto> CheckConflictAsync(Guid vehicleId, DateTimeOffset startAt, DateTimeOffset endAt, Guid? excludeBookingId, CancellationToken cancellationToken);
    Task<IReadOnlyList<OccupancyIntervalDto>> GetBlockingIntervalsAsync(Guid vehicleId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken);
    // Historical booking existence for this listing (not the physical identity).
    Task<bool> HasBookingHistoryAsync(Guid vehicleId, CancellationToken cancellationToken);
    // Open obligations across all listings of the physical identity resolved from vehicleId.
    Task<bool> HasOpenObligationsAsync(Guid vehicleId, CancellationToken cancellationToken);
    Task<bool> HasAccountOpenObligationsAsync(Guid accountId, CancellationToken cancellationToken);
}
public interface IBookingPaymentReader
{
    Task<PaymentEligibilityDto> GetPaymentEligibilityAsync(Guid bookingId, PaymentKind kind, CancellationToken cancellationToken);
    Task<BookingFinancialSnapshotDto> GetBookingFinancialSnapshotAsync(Guid bookingId, CancellationToken cancellationToken);
    // Historical and current bookings in which this account is the renter or owner.
    Task<IReadOnlyList<Guid>> GetBookingIdsForAccountAsync(Guid accountId, CancellationToken cancellationToken);
}
public interface IBookingPaymentEventHandler
{
    Task<PaymentApplicationDecisionDto> ApplyVerifiedAdvanceAsync(VerifiedPaymentEventDto paymentEvent, CancellationToken cancellationToken);
}
public interface IReviewSummaryReader
{
    Task<PagedDto<ReviewDto>> GetPublicReviewsAsync(Guid vehicleIdentityId, int page, int pageSize, CancellationToken cancellationToken);
    Task<RatingSummaryDto> GetRatingSummaryAsync(Guid vehicleIdentityId, CancellationToken cancellationToken);
}
