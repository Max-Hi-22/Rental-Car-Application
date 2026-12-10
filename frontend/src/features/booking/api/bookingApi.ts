import { apiRequest } from '../../../shared/api/apiClient'
import type { PagedDto } from '../../../shared/types/api'
import type { BookingSummaryDto, CancellationEstimateDto, CreateBookingRequest, QuoteRequest, RentalQuoteDto, PromotionSummaryDto, PromotionRedemptionDto } from '../../../shared/types/contracts'
import type { ExceptionResolution, ExceptionType } from '../../../shared/types/enums'
import type { BookingDetailDto, BookingExceptionDto, BookingView, PrivateReviewDto } from '../types/bookingTypes'
export async function readData<T>(path: string, options: RequestInit = {}): Promise<T> {
  const result = await apiRequest<T>(path, options)
  if (result.data == null) throw new Error('Máy chủ chưa trả dữ liệu.')
  return result.data
}
export function queryString(values: Record<string, string | number | undefined>): string {
  const q = new URLSearchParams()
  for (const [key, value] of Object.entries(values)) if (value !== undefined && value !== '') q.set(key, String(value))
  const text = q.toString()
  return text ? `?${text}` : ''
}
const write = <T>(path: string, method: string, body?: object, key?: string) => readData<T>(path, {
  method, ...(body === undefined ? {} : { body: JSON.stringify(body) }),
  ...(key ? { headers: { 'Idempotency-Key': key } } : {}),
})
const bookingPath = (id: string) => `/bookings/${encodeURIComponent(id)}`
export const bookingApi = {
  quote: (input: QuoteRequest, signal?: AbortSignal) => readData<RentalQuoteDto>('/bookings/quotes', { method: 'POST', body: JSON.stringify(input), signal }),
  submit: (input: CreateBookingRequest, key: string) => write<BookingDetailDto>('/bookings', 'POST', input, key),
  list: (view: BookingView, filters: Record<string, string | number | undefined>, signal?: AbortSignal) => readData<PagedDto<BookingSummaryDto>>(`${view === 'renter' ? '/bookings/my' : `/${view}/bookings`}${queryString(filters)}`, { signal }),
  detail: (id: string, signal?: AbortSignal) => readData<BookingDetailDto>(bookingPath(id), { signal }),
  simulateTrip: (id: string, start: boolean) => write<BookingDetailDto>(`/development${bookingPath(id)}/trip/${start ? 'start' : 'complete'}`, 'POST'),
  confirmReturn: (id: string, vehicleReceived: boolean, collateralReturned: boolean, damageReported: boolean, reason: string) => write<BookingDetailDto>(`/owner${bookingPath(id)}/complete`, 'POST', { vehicleReceived, collateralReturned, damageReported, reason }),
  respond: (id: string, accept: boolean, reason: string, key: string) => write<BookingDetailDto>(`/owner${bookingPath(id)}/${accept ? 'accept' : 'reject'}`, 'POST', accept ? undefined : { reason }, key),
  estimate: (id: string) => readData<CancellationEstimateDto>(`${bookingPath(id)}/cancellation-estimate`),
  cancel: (id: string, reason: string, estimate: CancellationEstimateDto, acknowledgeProvisional: boolean) => write<BookingDetailDto>(`${bookingPath(id)}/cancel`, 'POST', { reason, acceptedFeeAmount: estimate.cancellationFeeAmount, estimatePolicyVersion: estimate.cancellationPolicyVersion, acknowledgeProvisional }),
  exceptions: (id: string, signal?: AbortSignal) => readData<BookingExceptionDto[]>(`${bookingPath(id)}/exceptions`, { signal }),
  report: (id: string, exceptionType: ExceptionType, reason: string, exceptionId?: string) => write<BookingExceptionDto>(`${bookingPath(id)}/exceptions${exceptionId ? `/${encodeURIComponent(exceptionId)}/reports` : ''}`, 'POST', { exceptionType, reason }),
  adminExceptions: (page: number, signal?: AbortSignal) => readData<PagedDto<BookingExceptionDto>>(`/admin/booking-exceptions${queryString({ page, pageSize: 20 })}`, { signal }),
  releaseSafetyBlock: (id: string, reason: string, knownSafeAt: string) => write<BookingExceptionDto>(`/admin/booking-exceptions/${encodeURIComponent(id)}/release-safety-block`, 'POST', { reason, knownSafeAt }),
  resolve: (id: string, resolution: ExceptionResolution, resolutionReason: string, safeVehicleAvailable: boolean, knownTripEndAt: string | null, version: string) => write<BookingExceptionDto>(`/admin/booking-exceptions/${encodeURIComponent(id)}/resolve`, 'POST', { resolution, resolutionReason, safeVehicleAvailable, knownTripEndAt, version }),
  review: (id: string, signal?: AbortSignal) => readData<PrivateReviewDto>(`${bookingPath(id)}/review`, { signal }),
  saveReview: (id: string, rating: number, comment: string, version: string | null) => write<PrivateReviewDto>(`${bookingPath(id)}/review`, version ? 'PATCH' : 'POST', { rating, comment, version }),
  deleteReview: (id: string) => write<PrivateReviewDto>(`${bookingPath(id)}/review`, 'DELETE'),
  saveReply: (id: string, comment: string, version: string | null) => write<PrivateReviewDto>(`/owner/reviews/${encodeURIComponent(id)}/reply`, version ? 'PATCH' : 'POST', { comment, version }),
  deleteReply: (id: string) => write<PrivateReviewDto>(`/owner/reviews/${encodeURIComponent(id)}/reply`, 'DELETE'),
  adminReviews: (page: number, signal?: AbortSignal) => readData<PagedDto<PrivateReviewDto>>(`/admin/reviews${queryString({ page, pageSize: 20 })}`, { signal }),
  moderate: (id: string, hide: boolean, target: 'REVIEW' | 'REPLY', reason: string) => write<PrivateReviewDto>(`/admin/reviews/${encodeURIComponent(id)}/${hide ? 'hide' : 'restore'}`, 'POST', { target, reason }),
  eligible: (input: QuoteRequest, signal?: AbortSignal) => readData<PromotionSummaryDto[]>(`/promotions/eligible${queryString({ vehicleId: input.vehicleId, scheduledStartAt: input.scheduledStartAt, scheduledEndAt: input.scheduledEndAt })}`, { signal }),
  redemptions: (view: 'admin' | 'owner', id: string, page: number, signal?: AbortSignal) => readData<PagedDto<PromotionRedemptionDto>>(`/${view}/promotions/${encodeURIComponent(id)}/redemptions${queryString({ page, pageSize: 20 })}`, { signal }),
}
