import { ApiClientError } from '../../../shared/api/apiClient'
import type { BookingStatus } from '../../../shared/types/enums'
export const field = 'w-full rounded-lg border border-slate-300 bg-white px-3 py-2 focus:outline-2 focus:outline-blue-600'
export const button = 'rounded-lg bg-blue-700 px-4 py-2 font-medium text-white hover:bg-blue-800 disabled:opacity-50'
export const secondary = 'rounded-lg border border-slate-300 bg-white px-4 py-2 font-medium disabled:opacity-50'
export const panel = 'space-y-4 rounded-xl border border-slate-200 bg-white p-5 shadow-sm'
export const statusText: Record<BookingStatus, string> = { PENDING:'Chờ chủ xe', ACCEPTED:'Chờ thanh toán', CONFIRMED:'Đã xác nhận', IN_PROGRESS:'Đang thuê', COMPLETED:'Hoàn thành', REJECTED:'Bị từ chối', CANCELLED:'Đã hủy', EXPIRED:'Hết hạn' }
export function errorText(error: unknown): string {
  if (error instanceof ApiClientError) {
    if (error.status === 401) return 'Vui lòng đăng nhập lại.'
    if (error.status === 403) return 'Tài khoản không có quyền thực hiện.'
    if (error.status === 503) return 'Dịch vụ phụ thuộc chưa sẵn sàng. Vui lòng thử lại.'
    return [error.message, ...error.errors.map(e => e.code), error.traceId ? `Mã tra cứu: ${error.traceId}` : ''].filter(Boolean).join(' · ')
  }
  return error instanceof Error ? error.message : 'Không thể kết nối máy chủ.'
}
export function toVietnamUtc(value: string): string {
  if (!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}$/.test(value)) throw new Error('Thời gian không hợp lệ.')
  const date = new Date(`${value}:00+07:00`)
  if (!Number.isFinite(date.getTime()) || new Date(date.getTime()+7*3600000).toISOString().slice(0,16)!==value) throw new Error('Thời gian không hợp lệ.')
  return date.toISOString()
}
