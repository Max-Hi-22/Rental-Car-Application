// Shared wire values. Do not redefine these in feature folders.

export const RoleNameValues = ['GUEST', 'RENTER', 'VEHICLE_OWNER', 'ADMIN'] as const
export type RoleName = (typeof RoleNameValues)[number]

export const AccountStatusValues = ['ACTIVE', 'LOCKED', 'DEACTIVATED'] as const
export type AccountStatus = (typeof AccountStatusValues)[number]

export const DocumentStatusValues = ['PENDING', 'APPROVED', 'REJECTED', 'EXPIRED', 'SUPERSEDED', 'DELETED'] as const
export type DocumentStatus = (typeof DocumentStatusValues)[number]

export const VerificationStatusValues = ['UNVERIFIED', 'PENDING', 'VERIFIED', 'REJECTED', 'EXPIRED'] as const
export type VerificationStatus = (typeof VerificationStatusValues)[number]

export const OwnerApplicationStatusValues = ['PENDING', 'APPROVED', 'REJECTED', 'REVOKED'] as const
export type OwnerApplicationStatus = (typeof OwnerApplicationStatusValues)[number]

export const IdentityDocumentTypeValues = ['NATIONAL_ID', 'DRIVER_LICENSE', 'SELFIE'] as const
export type IdentityDocumentType = (typeof IdentityDocumentTypeValues)[number]

export const VehicleDocumentTypeValues = ['REGISTRATION', 'INSPECTION', 'COMPULSORY_INSURANCE'] as const
export type VehicleDocumentType = (typeof VehicleDocumentTypeValues)[number]

export const ApprovalStatusValues = ['DRAFT', 'PENDING', 'APPROVED', 'REJECTED'] as const
export type ApprovalStatus = (typeof ApprovalStatusValues)[number]

export const ListingStatusValues = ['ACTIVE', 'HIDDEN', 'SUSPENDED', 'DELETED'] as const
export type ListingStatus = (typeof ListingStatusValues)[number]

export const AvailabilityStatusValues = ['AVAILABLE', 'BLOCKED', 'RESERVED', 'RENTED', 'UNAVAILABLE'] as const
export type AvailabilityStatus = (typeof AvailabilityStatusValues)[number]

export const VehicleTypeValues = ['HATCHBACK', 'SEDAN', 'SUV', 'MPV', 'PICKUP', 'OTHER'] as const
export type VehicleType = (typeof VehicleTypeValues)[number]

export const TransmissionTypeValues = ['MANUAL', 'AUTOMATIC'] as const
export type TransmissionType = (typeof TransmissionTypeValues)[number]

export const FuelTypeValues = ['GASOLINE', 'DIESEL', 'HYBRID', 'ELECTRIC', 'OTHER'] as const
export type FuelType = (typeof FuelTypeValues)[number]

export const BookingStatusValues = ['PENDING', 'ACCEPTED', 'CONFIRMED', 'IN_PROGRESS', 'COMPLETED', 'REJECTED', 'CANCELLED', 'EXPIRED'] as const
export type BookingStatus = (typeof BookingStatusValues)[number]

export const PricingModeValues = ['HOURLY', 'DAILY'] as const
export type PricingMode = (typeof PricingModeValues)[number]

export const CollateralTypeValues = ['CASH_15M', 'MOTORBIKE_REGISTRATION_15M_PLUS'] as const
export type CollateralType = (typeof CollateralTypeValues)[number]

export const TransitionSourceValues = ['RENTER', 'OWNER', 'ADMIN_EXCEPTION', 'SYSTEM_SCHEDULE', 'SYSTEM_PAYMENT', 'SYSTEM_EXPIRY'] as const
export type TransitionSource = (typeof TransitionSourceValues)[number]

export const CancellationReasonCodeValues = ['RENTER_REQUEST', 'OWNER_REQUEST', 'RENTER_NO_SHOW', 'OWNER_NO_SHOW', 'COLLATERAL_UNAVAILABLE', 'VEHICLE_UNAVAILABLE', 'VEHICLE_MISMATCH', 'ELIGIBILITY_FAILED', 'NO_FAULT', 'ADMIN_CORRECTION'] as const
export type CancellationReasonCode = (typeof CancellationReasonCodeValues)[number]

export const ExceptionTypeValues = ['RENTER_NO_SHOW', 'OWNER_NO_SHOW', 'VEHICLE_MISMATCH', 'COLLATERAL_UNAVAILABLE', 'VEHICLE_UNAVAILABLE', 'ELIGIBILITY_FAILED', 'TRIP_OVERDUE', 'TRIP_EARLY_END', 'FALSE_TRIP_STATUS', 'OTHER', 'VEHICLE_DAMAGE', 'COLLATERAL_NOT_RETURNED'] as const
export type ExceptionType = (typeof ExceptionTypeValues)[number]

export const BookingExceptionStatusValues = ['OPEN', 'RESOLVED', 'DISMISSED'] as const
export type BookingExceptionStatus = (typeof BookingExceptionStatusValues)[number]

export const ExceptionResolutionValues = ['DISMISS', 'CANCEL_OWNER_FAULT', 'CANCEL_RENTER_NO_SHOW', 'CANCEL_RENTER_FAULT', 'CANCEL_NO_FAULT', 'COMPLETE_TRIP', 'CONTINUE_TRIP'] as const
export type ExceptionResolution = (typeof ExceptionResolutionValues)[number]

export const ReviewModerationStatusValues = ['VISIBLE', 'HIDDEN'] as const
export type ReviewModerationStatus = (typeof ReviewModerationStatusValues)[number]

export const PaymentKindValues = ['ADVANCE', 'REMAINING'] as const
export type PaymentKind = (typeof PaymentKindValues)[number]

export const PaymentMethodValues = ['VNPAY', 'CASH_SIMULATED'] as const
export type PaymentMethod = (typeof PaymentMethodValues)[number]

export const PaymentRecordStatusValues = ['UNPAID', 'PENDING', 'PAID', 'CLOSED', 'PARTIALLY_REFUNDED', 'REFUNDED'] as const
export type PaymentRecordStatus = (typeof PaymentRecordStatusValues)[number]

export const PaymentSessionStatusValues = ['PENDING', 'SUCCEEDED', 'FAILED', 'EXPIRED', 'CLOSED', 'UNKNOWN'] as const
export type PaymentSessionStatus = (typeof PaymentSessionStatusValues)[number]

export const PaymentTransactionStatusValues = ['VERIFIED_SUCCESS', 'FAILED', 'UNKNOWN', 'LATE_SUCCESS', 'DUPLICATE_SUCCESS'] as const
export type PaymentTransactionStatus = (typeof PaymentTransactionStatusValues)[number]

export const PaymentApplicationStatusValues = ['PENDING_APPLICATION', 'APPLIED', 'CANCELLATION_ONLY', 'UNAPPLIED'] as const
export type PaymentApplicationStatus = (typeof PaymentApplicationStatusValues)[number]

export const RefundStatusValues = ['PENDING', 'SUCCEEDED', 'FAILED', 'UNKNOWN'] as const
export type RefundStatus = (typeof RefundStatusValues)[number]

export const RefundMethodValues = ['VNPAY', 'CASH_SIMULATED'] as const
export type RefundMethod = (typeof RefundMethodValues)[number]

export const OverallPaymentStatusValues = ['UNPAID', 'ADVANCE_PAID', 'FULLY_PAID', 'REFUNDED', 'PARTIALLY_REFUNDED', 'CANCELLATION_SETTLED', 'REFUND_PENDING'] as const
export type OverallPaymentStatus = (typeof OverallPaymentStatusValues)[number]

export const SettlementStatusValues = ['PENDING', 'SETTLED_SIMULATED', 'REVERSED_SIMULATED'] as const
export type SettlementStatus = (typeof SettlementStatusValues)[number]

export const PaymentApplicationDecisionValues = ['APPLY', 'IGNORE_REPEAT', 'REFUND_UNAPPLIED', 'RECONCILE_CANCELLATION'] as const
export type PaymentApplicationDecision = (typeof PaymentApplicationDecisionValues)[number]

export const RefundPurposeValues = ['CANCELLATION', 'LATE_SUCCESS', 'DUPLICATE', 'NO_TRIP_CORRECTION'] as const
export type RefundPurpose = (typeof RefundPurposeValues)[number]

export const FundingSourceValues = ['NONE', 'OWNER', 'ADMIN'] as const
export type FundingSource = (typeof FundingSourceValues)[number]

export const PromotionScopeValues = ['ALL_PLATFORM', 'ALL_OWNER_VEHICLES', 'SELECTED_VEHICLES'] as const
export type PromotionScope = (typeof PromotionScopeValues)[number]

export const PromotionStatusValues = ['DRAFT', 'ACTIVE', 'INACTIVE', 'SUSPENDED', 'DELETED'] as const
export type PromotionStatus = (typeof PromotionStatusValues)[number]

export const PromotionEffectiveStatusValues = ['DRAFT', 'ACTIVE', 'INACTIVE', 'SUSPENDED', 'DELETED', 'EXPIRED', 'SCHEDULED'] as const
export type PromotionEffectiveStatus = (typeof PromotionEffectiveStatusValues)[number]

export const RedemptionStatusValues = ['RESERVED', 'CONSUMED', 'RELEASED'] as const
export type RedemptionStatus = (typeof RedemptionStatusValues)[number]

export const PromotionReleaseReasonValues = ['BOOKING_REJECTED', 'BOOKING_EXPIRED', 'PRE_CONFIRM_CANCELLED', 'OWNER_FAULT', 'NO_FAULT'] as const
export type PromotionReleaseReason = (typeof PromotionReleaseReasonValues)[number]

export const ReportTypeValues = ['BOOKINGS', 'FINANCIAL', 'VEHICLES', 'USERS', 'PROMOTIONS'] as const
export type ReportType = (typeof ReportTypeValues)[number]

export const StatisticsGroupByValues = ['DAY', 'MONTH', 'YEAR'] as const
export type StatisticsGroupBy = (typeof StatisticsGroupByValues)[number]

export const StatisticsDataQualityValues = ['COMPLETE', 'INSUFFICIENT_HISTORY'] as const
export type StatisticsDataQuality = (typeof StatisticsDataQualityValues)[number]
