import type { BookingHistoryDto, BookingSummaryDto, PaymentSummaryDto, RentalQuoteDto } from '../../../shared/types/contracts'
import type { CollateralType, ExceptionType, BookingExceptionStatus, ExceptionResolution, ReviewModerationStatus, VehicleType } from '../../../shared/types/enums'
export interface BookingDetailDto extends BookingSummaryDto {
  priceSnapshot: RentalQuoteDto
  vehicleSnapshot: { vehicleId: string; brand: string; model: string; vehicleType: VehicleType; provinceCode: string; districtName: string; licensePlate: string | null }
  collateralType: CollateralType
  collateralAcknowledged: boolean
  pickupAddress: string | null
  participantContact: { displayName: string; phone: string | null; email: string } | null
  confirmedAt: string | null
  startedAt: string | null
  completedAt: string | null
  cancelledAt: string | null
  cancellationReasonCode: string | null
  statusHistory: BookingHistoryDto[]
  paymentSummary: PaymentSummaryDto
  allowedActions: string[]
  tripFlowVersion?: number
  pickupReadyAt?: string | null
  returnReadyAt?: string | null
  collateralReturned?: boolean | null
}
export interface BookingExceptionDto {
  exceptionId: string; bookingId: string; exceptionType: ExceptionType; exceptionStatus: BookingExceptionStatus
  isBlocking: boolean; openedAt: string; resolvedAt: string | null; resolution: ExceptionResolution | null
  resolutionReason: string | null; version: string; hasActiveSafetyBlock: boolean
  reports: { reportId: string; reporterId: string | null; exceptionType: ExceptionType; reason: string; createdAt: string }[]
}
export interface PrivateReplyDto { replyId: string; comment: string; moderationStatus: ReviewModerationStatus; deletedAt: string | null; version: string }
export interface PrivateReviewDto { reviewId: string; bookingId: string; rating: number; comment: string | null; moderationStatus: ReviewModerationStatus; deletedAt: string | null; version: string; reply: PrivateReplyDto | null }
export type BookingView = 'renter' | 'owner' | 'admin'
