// Shared wire DTOs for foundation. Extend only through reviewed changes.
import type {
  AccountStatus,
  AvailabilityStatus,
  BookingStatus,
  CollateralType,
  DocumentStatus,
  FuelType,
  FundingSource,
  IdentityDocumentType,
  OverallPaymentStatus,
  OwnerApplicationStatus,
  PaymentApplicationStatus,
  PaymentKind,
  PaymentMethod,
  PaymentSessionStatus,
  PaymentTransactionStatus,
  PricingMode,
  PromotionReleaseReason,
  PromotionScope,
  RedemptionStatus,
  RefundMethod,
  RefundStatus,
  ReportType,
  SettlementStatus,
  StatisticsDataQuality,
  StatisticsGroupBy,
  TransitionSource,
  TransmissionType,
  VehicleDocumentType,
  VehicleType,
  VerificationStatus
} from './enums'

export interface AuthSessionDto {
  accessToken: string
  expiresAt: string
  account: AccountProfileDto
}

export interface AccountProfileDto {
  accountId: string
  email: string
  emailVerified: boolean
  displayName: string
  phone: string | null
  accountStatus: AccountStatus
  verificationStatus: VerificationStatus
  roles: string[]
  effectiveRoles: string[]
  ownerApplicationStatus: OwnerApplicationStatus | null
  version: string
}

export interface AccountSummaryDto {
  accountId: string
  displayName: string
  email: string | null
  accountStatus: AccountStatus
  verificationStatus: VerificationStatus
  effectiveRoles: string[]
  createdAt: string
  version: string
}

export interface IdentityDocumentDto {
  documentId: string
  documentType: IdentityDocumentType
  documentVersion: number
  documentStatus: DocumentStatus
  expiresOn: string | null
  rejectionReason: string | null
  uploadedAt: string
  version: string
}

export interface VehicleUpsertRequest {
  licensePlate: string
  brand: string
  model: string
  manufactureYear: number
  vehicleType: VehicleType
  transmissionType: TransmissionType
  fuelType: FuelType
  seatingCapacity: number
  hourlyRate: number
  dailyRate: number
  provinceCode: string
  districtName: string
  pickupAddress: string
  description: string
  inspectionRequired: boolean
  version: string | null
}

export interface VehicleSummaryDto {
  vehicleId: string
  brand: string
  model: string
  manufactureYear: number
  vehicleType: VehicleType
  transmissionType: TransmissionType
  seatingCapacity: number
  hourlyRate: number
  dailyRate: number
  provinceCode: string
  districtName: string
  primaryImageUrl: string | null
  averageRating: number | null
  reviewCount: number
  availabilityStatus: AvailabilityStatus | null
  eligiblePromotionCount: number
}

export interface VehicleDocumentDto {
  documentId: string
  documentType: VehicleDocumentType
  documentStatus: DocumentStatus
  documentVersion: number
  expiresOn: string | null
  rejectionReason: string | null
  uploadedAt: string
  version: string
}

export interface UnavailablePeriodDto {
  periodId: string
  vehicleId: string
  startAt: string
  endAt: string
  reason: string | null
  version: string
}

export interface QuoteRequest {
  vehicleId: string
  scheduledStartAt: string
  scheduledEndAt: string
  promotionCode: string | null
}

export interface RentalQuoteDto {
  quoteId: string
  vehicleId: string
  scheduledStartAt: string
  scheduledEndAt: string
  pricingMode: PricingMode
  durationMinutes: number
  billableUnits: number
  unitRate: number
  baseRentalFee: number
  discountAmount: number
  totalRentalFee: number
  advancePaymentAmount: number
  remainingRentalFee: number
  adminSubsidyAmount: number | null
  ownerDiscountAmount: number | null
  ownerRentalEntitlement: number | null
  currency: string
  promotionCode: string | null
  promotionId: string | null
  promotionVersion: number | null
  fundingSource: FundingSource | null
  expiresAt: string
  billingPolicyVersion: string
  cancellationPolicyVersion: string
  collateralPolicyVersion: string
  collateralRequiredAmount: number
  allowedCollateralTypes: CollateralType[]
}

export interface CreateBookingRequest {
  quoteId: string
  collateralType: CollateralType
  collateralAcknowledged: boolean
}

export interface BookingSummaryDto {
  bookingId: string
  vehicleId: string
  renterId: string | null
  ownerId: string | null
  vehicleName: string
  scheduledStartAt: string
  scheduledEndAt: string
  bookingStatus: BookingStatus
  paymentStatus: OverallPaymentStatus
  totalRentalFee: number
  currency: string
  responseDeadlineAt: string
  holdExpiresAt: string | null
  hasBlockingException: boolean
  createdAt: string
  version: string
}

export interface BookingHistoryDto {
  previousStatus: BookingStatus | null
  newStatus: BookingStatus
  transitionSource: TransitionSource
  effectiveAt: string
  recordedAt: string
  reasonCode: string | null
}

export interface RatingSummaryDto {
  averageRating: number | null
  reviewCount: number
}

export interface ReviewReplyDto {
  replyId: string
  ownerDisplayName: string
  comment: string
  updatedAt: string
}

export interface ReviewDto {
  reviewId: string
  vehicleIdentityId: string
  rating: number
  comment: string | null
  renterDisplayName: string
  createdAt: string
  updatedAt: string
  reply: ReviewReplyDto | null
}

export interface CancellationEstimateDto {
  bookingId: string
  canCancel: boolean
  reasonCode: string | null
  cancellationPolicyVersion: string
  feeRateBps: number
  eligibleAdvanceAmount: number
  cancellationFeeAmount: number
  estimatedRefundAmount: number
  isProvisional: boolean
  calculatedAt: string
}

export interface PaymentSummaryDto {
  bookingId: string
  totalRentalFee: number
  advancePaymentAmount: number
  remainingRentalFee: number
  appliedAdvanceAmount: number
  appliedRemainingAmount: number
  cancellationEligibleAdvanceAmount: number
  paymentStatus: OverallPaymentStatus
  outstandingAmount: number
  payableAmount: number
  paymentEligible: boolean
  eligiblePaymentKinds: PaymentKind[]
  cancellationFeeAmount: number
  refundAmount: number
  refundPendingAmount: number
  hasUnresolvedTransactions: boolean
  cancellationReconciliationPending: boolean
  remainingDueAt: string | null
  remainingOverdue: boolean
  currency: string
  isSimulated: boolean
}

export interface PaymentSessionDto {
  sessionId: string
  bookingId: string
  paymentKind: PaymentKind
  paymentMethod: PaymentMethod
  sessionStatus: PaymentSessionStatus
  amount: number
  expiresAt: string
  checkoutUrl: string | null
  cashDueAt: string | null
  isSimulated: boolean
}

export interface PaymentTransactionDto {
  transactionId: string
  bookingId: string
  paymentKind: PaymentKind
  paymentMethod: PaymentMethod
  transactionStatus: PaymentTransactionStatus
  applicationStatus: PaymentApplicationStatus
  amount: number
  gatewayPaidAt: string | null
  recordedAt: string
  reasonCode: string | null
  isSimulated: boolean
}

export interface RefundDto {
  refundId: string
  bookingId: string
  transactionId: string
  amount: number
  refundStatus: RefundStatus
  refundMethod: RefundMethod
  reasonCode: string
  refundedAt: string | null
  createdAt: string
  isSimulated: boolean
}

export interface OwnerSettlementDto {
  bookingId: string
  ownerId: string
  settlementStatus: SettlementStatus
  customerRentalAmount: number
  adminSubsidyAmount: number
  cancellationFeeAmount: number
  totalEntitlementAmount: number
  recognizedAt: string | null
  isSimulated: boolean
}

export interface PromotionUpsertRequest {
  code: string | null
  name: string
  description: string | null
  discountAmount: number
  scope: PromotionScope
  vehicleIds: string[]
  startsAt: string
  endsAt: string
  maxRedemptions: number
  perAccountLimit: number
  minBillableDays: number | null
  version: string | null
}

export interface PromotionSummaryDto {
  promotionId: string
  code: string
  name: string
  description: string | null
  discountAmount: number
  startsAt: string
  endsAt: string
  minBillableDays: number | null
  fundingSource: FundingSource
  eligible: boolean | null
  reasonCode: string | null
}

export interface PromotionRedemptionDto {
  redemptionId: string
  promotionId: string
  bookingId: string
  redemptionStatus: RedemptionStatus
  discountAmount: number
  reservedAt: string
  consumedAt: string | null
  releasedAt: string | null
  releaseReason: PromotionReleaseReason | null
}

export interface StatisticsFilterDto {
  fromDate: string
  toDate: string
  groupBy: StatisticsGroupBy
  vehicleId: string | null
  ownerId: string | null
}

export interface StatisticsSeriesDto {
  periodStart: string
  periodEnd: string
  metrics: StatisticsMetricsDto
}

export interface StatisticsRowDto {
  entityId: string
  label: string
  metrics: StatisticsMetricsDto
}

export interface StatisticsReportDto {
  reportType: ReportType
  filter: StatisticsFilterDto
  generatedAt: string
  asOfAt: string
  timezone: string
  metricDefinitionsVersion: number
  isSimulated: boolean
  dataQuality: StatisticsDataQuality
  metrics: StatisticsMetricsDto
  series: StatisticsSeriesDto[]
  rows: StatisticsRowDto[]
}

export interface StatisticsDashboardDto {
  filter: StatisticsFilterDto
  generatedAt: string
  asOfAt: string
  metrics: StatisticsMetricsDto
}

export interface StatisticsMetricsDto {
  bookingRequestCount: number | null
  confirmedBookingCount: number | null
  completedBookingCount: number | null
  cancelledBookingCount: number | null
  rejectedBookingCount: number | null
  expiredBookingCount: number | null
  noShowCount: number | null
  requestCancellationRate: number | null
  bookingStatusCounts: Record<string, number> | null
  bookingCancellationReasonCounts?: Record<string, number> | null
  grossBookingValue: number | null
  netBookingValue: number | null
  customerCollectedAmount: number | null
  appliedCollectionAmount: number | null
  refundedAmount: number | null
  netCollections: number | null
  outstandingAmount: number | null
  overdueOutstandingAmount: number | null
  cancellationFeeAmount: number | null
  ownerEarningsAmount: number | null
  adminSubsidyAmount: number | null
  platformRevenueAmount: number | null
  vehicleCount: number | null
  activeVehicleCount: number | null
  rentedVehicleCount: number | null
  safetyBlockedVehicleCount: number | null
  averageRating: number | null
  reviewCount: number | null
  userRegistrationCount: number | null
  verifiedUserCount: number | null
  ownerCount: number | null
  lockedUserCount: number | null
  reservedPromotionCount: number | null
  consumedPromotionCount: number | null
  releasedPromotionCount: number | null
  redemptionConversionCount: number | null
  discountAppliedAmount: number | null
  scheduledOccupancyRate: number | null
}
