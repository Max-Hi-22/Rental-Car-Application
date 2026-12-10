import { ApiClientError } from '../../../shared/api/apiClient'
import type { BookingStatus } from '../../../shared/types/enums'
import { promotionMessage } from '../../promotion/shared/promotionMessages'
export const field = 'w-full rounded-lg border border-slate-300 bg-white px-3 py-2 focus:outline-2 focus:outline-blue-600'
export const button = 'rounded-lg bg-blue-700 px-4 py-2 font-medium text-white hover:bg-blue-800 disabled:opacity-50'
export const secondary = 'rounded-lg border border-slate-300 bg-white px-4 py-2 font-medium disabled:opacity-50'
export const panel = 'space-y-4 rounded-xl border border-slate-200 bg-white p-5 shadow-sm'
export const statusText: Record<BookingStatus, string> = { PENDING:'Chờ chủ xe', ACCEPTED:'Chờ thanh toán', CONFIRMED:'Đã xác nhận', IN_PROGRESS:'Đang thuê', COMPLETED:'Hoàn thành', REJECTED:'Bị từ chối', CANCELLED:'Đã hủy', EXPIRED:'Hết hạn' }
export const signInRequiredMessage = 'Vui lòng đăng nhập lại.'
export function errorText(error: unknown): string {
  if (error instanceof ApiClientError) {
    if (error.status === 401) return signInRequiredMessage
    if (error.status === 403) return 'Tài khoản không có quyền thực hiện.'
    if (error.status === 503) return 'Dịch vụ phụ thuộc chưa sẵn sàng. Vui lòng thử lại.'
    if (error.errors.some(e => e.code === 'DEMO_TRIP_DISABLED')) return 'Công cụ kiểm thử chuyến thuê chưa được bật.'
    if (error.errors.some(e => e.code === 'ANOTHER_TRIP_IN_PROGRESS')) return 'Xe vẫn đang được thuê ở chuyến khác. Vui lòng chờ chủ xe nhận lại xe trước khi tiếp tục.'
    if (error.errors.some(e => e.code === 'DEMO_TRIP_NOT_ELIGIBLE')) return 'Chuyến thuê chưa đủ điều kiện mô phỏng. Kiểm tra trạng thái, khoản ứng trước, lịch xe và sự cố; sau đó tải lại.'
    if (error.errors.some(e => e.code === 'VEHICLE_SCHEDULE_CONFLICT')) return 'Khung giờ đã chọn bị trùng với lịch bận của xe. Vui lòng chọn lại thời gian.'
    if (error.errors.some(e => e.code === 'VEHICLE_INCOMPLETE')) return 'Hồ sơ xe chưa đầy đủ hoặc giấy tờ không hợp lệ. Hãy tải lại trang và kiểm tra danh sách điều kiện gửi duyệt.'
    if (error.errors.some(e => e.code === 'VEHICLE_UNAVAILABLE')) return 'Xe hiện không khả dụng. Vui lòng kiểm tra lại lịch thuê hoặc chọn xe khác.'
    return [error.message, ...error.errors.map(e => promotionMessage(e.code)), error.traceId ? `Mã tra cứu: ${error.traceId}` : ''].filter(Boolean).join(' · ')
  }
  return error instanceof Error ? error.message : 'Không thể kết nối máy chủ.'
}
export function toVietnamUtc(value: string): string {
  if (!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(value)) throw new Error('Thời gian không hợp lệ.')
  const date = new Date(`${value}:00+07:00`)
  if (!Number.isFinite(date.getTime()) || new Date(date.getTime()+7*3600000).toISOString().slice(0,16)!==value) throw new Error('Thời gian không hợp lệ.')
  return date.toISOString()
}

// Only known pre-commit business failures unlock checkout; network and post-commit detail failures do not.
const rejectedSubmissionCodes = new Set([
  'QUOTE_CHANGED', 'QUOTE_EXPIRED', 'QUOTE_CHANGED_OR_EXPIRED', 'PROMOTION_QUOTE_CHANGED', 'PROMOTION_QUOTA_EXCEEDED',
  'PROMOTION_NOT_FOUND', 'PROMOTION_EXPIRED', 'PROMOTION_NOT_ELIGIBLE',
  'PROMOTION_QUOTA_EXHAUSTED', 'PROMOTION_ACCOUNT_LIMIT', 'PROMOTION_CHANGED',
  'PROMOTION_INVALID_DISCOUNT', 'PROMOTION_UNAVAILABLE',
  'VEHICLE_UNAVAILABLE', 'VEHICLE_SCHEDULE_CONFLICT', 'VEHICLE_CHANGED', 'INVALID_RENTAL_PERIOD', 'BOOKING_DEADLINE_PASSED',
  'INVALID_COLLATERAL', 'INVALID_BOOKING_REQUEST', 'SELF_RENTAL_NOT_ALLOWED', 'RENTER_NOT_ELIGIBLE',
  'OWNER_NOT_ELIGIBLE',
])
export function canEditRejectedSubmission(error: unknown): boolean {
  return error instanceof ApiClientError && [400, 403, 409].includes(error.status) &&
    error.errors.length > 0 && error.errors.every(e => rejectedSubmissionCodes.has(e.code))
}
