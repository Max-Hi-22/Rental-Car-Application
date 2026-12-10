import { apiRequest } from '../../../shared/api/apiClient'
import type { PagedDto } from '../../../shared/types/api'
import type {
  OwnerSettlementDto,
  PaymentSessionDto,
  PaymentSummaryDto,
  PaymentTransactionDto,
  RefundDto,
} from '../../../shared/types/contracts'
import type {
  PaymentKind,
  PaymentMethod,
  PaymentTransactionStatus,
  RefundMethod,
  RefundStatus,
  SettlementStatus,
} from '../../../shared/types/enums'

export interface ReconciliationResultDto {
  status: string
  transactionId: string | null
  gatewayPaidAt: string | null
}

async function readData<T>(path: string, options: RequestInit = {}): Promise<T> {
  const result = await apiRequest<T>(path, options)
  if (result.data === null || result.data === undefined) {
    throw new Error('Máy chủ chưa trả dữ liệu.')
  }
  return result.data
}

function queryString(values: Record<string, string | number | undefined>): string {
  const params = new URLSearchParams()
  for (const [key, value] of Object.entries(values)) {
    if (value !== undefined && value !== '') {
      params.set(key, String(value))
    }
  }
  const text = params.toString()
  return text ? `?${text}` : ''
}

// MVC query binding uses CLR enum names, not JSON wire names.
const queryEnumNames: Record<string, string> = {
  VERIFIED_SUCCESS: 'VerifiedSuccess', FAILED: 'Failed', UNKNOWN: 'Unknown',
  LATE_SUCCESS: 'LateSuccess', DUPLICATE_SUCCESS: 'DuplicateSuccess',
  VNPAY: 'Vnpay', CASH_SIMULATED: 'CashSimulated', PENDING: 'Pending',
  SUCCEEDED: 'Succeeded', SETTLED_SIMULATED: 'SettledSimulated',
  REVERSED_SIMULATED: 'ReversedSimulated', ADVANCE: 'Advance', REMAINING: 'Remaining',
}

function queryEnum(value?: string): string | undefined {
  return value ? queryEnumNames[value] ?? value : undefined
}

const bookingPath = (bookingId: string) => `/bookings/${encodeURIComponent(bookingId)}`

export const paymentApi = {
  createAdvanceSession: (bookingId: string) =>
    readData<PaymentSessionDto>(`${bookingPath(bookingId)}/payments/advance/sessions`, {
      method: 'POST',
    }),

  createRemainingSession: (bookingId: string, paymentMethod: PaymentMethod) =>
    readData<PaymentSessionDto>(`${bookingPath(bookingId)}/payments/remaining/sessions`, {
      method: 'POST',
      body: JSON.stringify({ paymentMethod }),
    }),

  getSession: (sessionId: string, signal?: AbortSignal) =>
    readData<PaymentSessionDto>(`/payment-sessions/${encodeURIComponent(sessionId)}`, {
      signal,
    }),

  confirmSimulation: (sessionId: string) =>
    readData<PaymentSessionDto>(`/payment-sessions/${encodeURIComponent(sessionId)}/simulate-confirm`, {
      method: 'POST',
    }),

  getSummary: (bookingId: string, signal?: AbortSignal) =>
    readData<PaymentSummaryDto>(`${bookingPath(bookingId)}/payment-summary`, { signal }),

  getBookingTransactions: (bookingId: string, page: number, signal?: AbortSignal) =>
    readData<PagedDto<PaymentTransactionDto>>(
      `${bookingPath(bookingId)}/transactions${queryString({ page, pageSize: 20 })}`,
      { signal },
    ),

  getBookingRefunds: (bookingId: string, page: number, signal?: AbortSignal) =>
    readData<PagedDto<RefundDto>>(
      `${bookingPath(bookingId)}/refunds${queryString({ page, pageSize: 20 })}`,
      { signal },
    ),

  getMyTransactions: (
    filters: {
      status?: PaymentTransactionStatus | ''
      method?: PaymentMethod | ''
      fromDate?: string
      toDate?: string
      page?: number
    },
    signal?: AbortSignal,
  ) =>
    readData<PagedDto<PaymentTransactionDto>>(
      `/payments/my-transactions${queryString({
        status: queryEnum(filters.status),
        method: queryEnum(filters.method),
        fromDate: filters.fromDate,
        toDate: filters.toDate,
        page: filters.page ?? 1,
        pageSize: 20,
      })}`,
      { signal },
    ),

  getOwnerSettlements: (
    filters: {
      status?: SettlementStatus | ''
      fromDate?: string
      toDate?: string
      page?: number
    },
    signal?: AbortSignal,
  ) =>
    readData<PagedDto<OwnerSettlementDto>>(
      `/owner/settlements${queryString({
        status: queryEnum(filters.status),
        fromDate: filters.fromDate,
        toDate: filters.toDate,
        page: filters.page ?? 1,
        pageSize: 20,
      })}`,
      { signal },
    ),

  adminTransactions: (
    filters: {
      bookingId?: string
      status?: PaymentTransactionStatus | ''
      method?: PaymentMethod | ''
      fromDate?: string
      toDate?: string
      page?: number
    },
    signal?: AbortSignal,
  ) =>
    readData<PagedDto<PaymentTransactionDto>>(
      `/admin/payment-transactions${queryString({
        bookingId: filters.bookingId,
        status: queryEnum(filters.status),
        method: queryEnum(filters.method),
        fromDate: filters.fromDate,
        toDate: filters.toDate,
        page: filters.page ?? 1,
        pageSize: 20,
      })}`,
      { signal },
    ),

  adminRefunds: (
    filters: {
      bookingId?: string
      status?: RefundStatus | ''
      method?: RefundMethod | ''
      fromDate?: string
      toDate?: string
      page?: number
    },
    signal?: AbortSignal,
  ) =>
    readData<PagedDto<RefundDto>>(
      `/admin/refunds${queryString({
        bookingId: filters.bookingId,
        status: queryEnum(filters.status),
        method: queryEnum(filters.method),
        fromDate: filters.fromDate,
        toDate: filters.toDate,
        page: filters.page ?? 1,
        pageSize: 20,
      })}`,
      { signal },
    ),

  adminReconcileBooking: (bookingId: string, kind?: PaymentKind | '') =>
    readData<ReconciliationResultDto>(
      `/admin/bookings/${encodeURIComponent(bookingId)}/reconcile-payment${queryString({
        kind: queryEnum(kind),
      })}`,
      { method: 'POST' },
    ),

  adminReconcileRefund: (refundId: string) =>
    readData<{ refundId: string; status: RefundStatus }>(
      `/admin/refunds/${encodeURIComponent(refundId)}/reconcile`,
      { method: 'POST' },
    ),

  adminRetryRefund: (refundId: string) =>
    apiRequest<null>(`/admin/refunds/${encodeURIComponent(refundId)}/retry`, {
      method: 'POST',
    }),
}