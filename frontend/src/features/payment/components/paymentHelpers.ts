import { ApiClientError } from '../../../shared/api/apiClient'
import type {
  OverallPaymentStatus,
  PaymentApplicationStatus,
  PaymentKind,
  PaymentMethod,
  PaymentSessionStatus,
  PaymentTransactionStatus,
  RefundMethod,
  RefundStatus,
  SettlementStatus,
} from '../../../shared/types/enums'

export const field =
  'w-full rounded-lg border border-slate-300 bg-white px-3 py-2 focus:outline-2 focus:outline-blue-600'
export const button =
  'rounded-lg bg-blue-700 px-4 py-2 font-medium text-white hover:bg-blue-800 disabled:opacity-50'
export const secondary =
  'rounded-lg border border-slate-300 bg-white px-4 py-2 font-medium hover:bg-slate-50 disabled:opacity-50'
export const panel = 'space-y-4 rounded-xl border border-slate-200 bg-white p-5 shadow-sm'

export const overallPaymentStatusText: Record<OverallPaymentStatus, string> = {
  UNPAID: 'Chưa thanh toán',
  ADVANCE_PAID: 'Đã thanh toán ứng trước (40%)',
  FULLY_PAID: 'Đã thanh toán đủ',
  REFUNDED: 'Đã hoàn tiền toàn bộ',
  PARTIALLY_REFUNDED: 'Đã hoàn tiền một phần',
  CANCELLATION_SETTLED: 'Đã quyết toán hủy chuyến',
  REFUND_PENDING: 'Đang xử lý hoàn tiền / đối soát',
}

export const paymentKindText: Record<PaymentKind, string> = {
  ADVANCE: 'Ứng trước (40%)',
  REMAINING: 'Phần còn lại (60%)',
}

export const paymentMethodText: Record<PaymentMethod, string> = {
  VNPAY: 'Thanh toán trực tuyến',
  CASH_SIMULATED: 'Tiền mặt (kiểm thử)',
}

export const sessionStatusText: Record<PaymentSessionStatus, string> = {
  PENDING: 'Đang chờ thanh toán',
  SUCCEEDED: 'Thành công',
  FAILED: 'Thất bại',
  EXPIRED: 'Hết hạn',
  CLOSED: 'Đã đóng',
  UNKNOWN: 'Đang đối soát',
}

export const transactionStatusText: Record<PaymentTransactionStatus, string> = {
  VERIFIED_SUCCESS: 'Thành công đã xác minh',
  FAILED: 'Thất bại',
  UNKNOWN: 'Chưa rõ kết quả',
  LATE_SUCCESS: 'Thanh toán trễ',
  DUPLICATE_SUCCESS: 'Thanh toán trùng',
}

export const applicationStatusText: Record<PaymentApplicationStatus, string> = {
  PENDING_APPLICATION: 'Chờ áp dụng vào chuyến thuê',
  APPLIED: 'Đã ghi nhận vào chuyến thuê',
  CANCELLATION_ONLY: 'Ghi nhận cho quyết toán hủy',
  UNAPPLIED: 'Không áp dụng (chờ hoàn)',
}

export const refundStatusText: Record<RefundStatus, string> = {
  PENDING: 'Đang chờ hoàn',
  SUCCEEDED: 'Đã hoàn tiền',
  FAILED: 'Hoàn tiền thất bại',
  UNKNOWN: 'Chưa rõ kết quả hoàn',
}

export const refundMethodText: Record<RefundMethod, string> = {
  VNPAY: 'Hoàn qua VNPAY',
  CASH_SIMULATED: 'Hoàn tiền (kiểm thử)',
}

export const settlementStatusText: Record<SettlementStatus, string> = {
  PENDING: 'Chờ quyết toán',
  SETTLED_SIMULATED: 'Đã quyết toán (kiểm thử)',
  REVERSED_SIMULATED: 'Đã đảo bút toán (kiểm thử)',
}

const paymentErrorMessages: Record<string, string> = {
  PROVIDER_NOT_CONFIGURED: 'Cổng thanh toán VNPAY chưa được cấu hình trên máy chủ.',
  HOLD_EXPIRED: 'Thời gian giữ xe không còn đủ 15 phút để tạo phiên thanh toán mới.',
  PAYMENT_ALREADY_APPLIED: 'Khoản thanh toán này đã được ghi nhận trước đó.',
  PAYMENT_SESSION_ACTIVE: 'Đang có một phiên thanh toán hoạt động. Vui lòng hoàn tất hoặc chờ phiên hết hạn.',
  PAYMENT_RECONCILIATION_PENDING: 'Có phiên thanh toán trước đó đang chờ đối soát với cổng thanh toán.',
  ANOTHER_TRIP_IN_PROGRESS: 'Xe vẫn đang được thuê ở chuyến khác. Chưa thể thanh toán phần còn lại.',
  PAYMENT_NOT_ELIGIBLE: 'Chuyến thuê hiện không đủ điều kiện thực hiện khoản thanh toán này.',
  REFUND_RETRY_NOT_SAFE: 'Chỉ có thể gửi lại yêu cầu hoàn tiền khi giao dịch hoàn trước đó đã thất bại hoàn toàn.',
  GATEWAY_UNAVAILABLE: 'Không thể kết nối tới cổng thanh toán VNPAY. Vui lòng thử lại sau.',
}

export function paymentErrorText(error: unknown): string {
  if (error instanceof ApiClientError) {
    if (error.status === 401) return 'Vui lòng đăng nhập lại.'
    if (error.status === 403) return 'Tài khoản không có quyền thực hiện thao tác này.'
    const mapped = error.errors.map((e) => paymentErrorMessages[e.code] ?? e.message).filter(Boolean)
    return [mapped.length ? mapped.join(' · ') : error.message, error.traceId ? `Mã tra cứu: ${error.traceId}` : '']
      .filter(Boolean)
      .join(' · ')
  }
  return error instanceof Error ? error.message : 'Không thể kết nối máy chủ.'
}

export function toVietnamUtc(value: string): string {
  if (!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(value)) {
    throw new Error('Thời gian không hợp lệ.')
  }
  const date = new Date(`${value}:00+07:00`)
  if (
    !Number.isFinite(date.getTime()) ||
    new Date(date.getTime() + 7 * 3600000).toISOString().slice(0, 16) !== value
  ) {
    throw new Error('Thời gian không hợp lệ.')
  }
  return date.toISOString()
}