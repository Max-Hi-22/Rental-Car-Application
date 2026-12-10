import './paymentPages.css'
import { SearchDateTime } from '../../vehicle/components/VehicleSearchControls'
import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { ApiClientError } from '../../../shared/api/apiClient'
import { EmptyState } from '../../../shared/components/EmptyState'
import { ErrorState } from '../../../shared/components/ErrorState'
import { LoadingState } from '../../../shared/components/LoadingState'
import type { PagedDto } from '../../../shared/types/api'
import type { PaymentTransactionDto } from '../../../shared/types/contracts'
import {
  PaymentMethodValues,
  PaymentTransactionStatusValues,
  type PaymentMethod,
  type PaymentTransactionStatus,
} from '../../../shared/types/enums'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import { paymentApi } from '../api/paymentApi'
import {
  applicationStatusText,
  field,
  panel,
  paymentErrorText,
  paymentKindText,
  paymentMethodText,
  secondary,
  toVietnamUtc,
  transactionStatusText,
} from '../components/paymentHelpers'

export function MyTransactionsPage() {
  const [page, setPage] = useState(1)
  const [status, setStatus] = useState<PaymentTransactionStatus | ''>('')
  const [method, setMethod] = useState<PaymentMethod | ''>('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [appliedFilters, setAppliedFilters] = useState<{
    status?: PaymentTransactionStatus | ''
    method?: PaymentMethod | ''
    fromDate?: string
    toDate?: string
  }>({})

  const [data, setData] = useState<PagedDto<PaymentTransactionDto> | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    Promise.resolve().then(async () => {
      if (!active) return
      setLoading(true)
      setError('')
      try {
        const res = await paymentApi.getMyTransactions({ ...appliedFilters, page })
        if (!active) return
        setData(res)
      } catch (e) {
        if (!active) return
        setData(null)
        if (e instanceof ApiClientError && e.status === 400) {
          const fields = e.errors.map((item) => item.field?.toLowerCase())
          setError(fields.includes('status')
            ? 'Trạng thái giao dịch không hợp lệ. Vui lòng chọn lại trạng thái.'
            : fields.includes('method')
              ? 'Phương thức thanh toán không hợp lệ. Vui lòng chọn lại phương thức.'
              : 'Không thể lọc giao dịch. Vui lòng kiểm tra lại các lựa chọn và khoảng ngày.')
        } else {
          setError(paymentErrorText(e).split(' · Mã tra cứu:')[0])
        }
      } finally {
        if (active) setLoading(false)
      }
    })
    return () => {
      active = false
    }
  }, [appliedFilters, page])

  return (
    <main className="mr-pay-page mx-auto max-w-6xl space-y-5 p-6">
      <h1 className="text-2xl font-bold">Lịch sử giao dịch của tôi</h1>

      <form
        className={`${panel} grid gap-3 sm:grid-cols-2 lg:grid-cols-4`}
        onSubmit={(e) => {
          e.preventDefault()
          if (from && to && from > to) {
            setData(null)
            setError('Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.')
            return
          }
          try {
            setAppliedFilters({
              status,
              method,
              fromDate: from ? toVietnamUtc(from) : undefined,
              toDate: to ? toVietnamUtc(to) : undefined,
            })
            setPage(1)
            setError('')
          } catch (err) {
            setData(null)
            setError(err instanceof Error ? err.message : 'Bộ lọc không hợp lệ.')
          }
        }}
      >
        <label className="block text-sm">
          Trạng thái
          <select
            className={field}
            value={status}
            onChange={(e) => setStatus(e.target.value as PaymentTransactionStatus | '')}
          >
            <option value="">Tất cả</option>
            {PaymentTransactionStatusValues.map((s) => (
              <option key={s} value={s}>
                {transactionStatusText[s]}
              </option>
            ))}
          </select>
        </label>

        <label className="block text-sm">
          Phương thức
          <select
            className={field}
            value={method}
            onChange={(e) => setMethod(e.target.value as PaymentMethod | '')}
          >
            <option value="">Tất cả</option>
            {PaymentMethodValues.map((m) => (
              <option key={m} value={m}>
                {paymentMethodText[m]}
              </option>
            ))}
          </select>
        </label>

        <SearchDateTime label="Từ ngày" mode="any" value={from} onChange={setFrom}/>

        <SearchDateTime label="Đến ngày" mode="any" value={to} onChange={setTo}/>

        <div className="sm:col-span-2 lg:col-span-4">
          <button type="submit" className={secondary}>
            Lọc giao dịch
          </button>
        </div>
      </form>

      {error && <ErrorState message={error} />}
      {loading && <LoadingState />}

      {data && !loading && !error && (
        <>
          <p className="text-sm text-slate-600">Tổng cộng {data.totalItems} giao dịch</p>
          {data.items.length === 0 ? (
            <EmptyState message="Chưa có giao dịch thanh toán nào." />
          ) : (
            <div className="space-y-3">
              {data.items.map((tx) => (
                <article key={tx.transactionId} className={panel}>
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div>
                      <h2 className="font-bold">
                        {paymentKindText[tx.paymentKind]} · {tx.paymentMethod === 'VNPAY' ? (tx.isSimulated ? 'QR nội bộ (kiểm thử)' : 'VNPAY') : paymentMethodText[tx.paymentMethod]}
                      </h2>
                      <p className="break-all text-xs text-slate-500">Chuyến thuê: {tx.bookingId}</p>
                    </div>
                    <span className="text-lg font-bold text-blue-700">{formatMoney(tx.amount)}</span>
                  </div>
                  <p className="text-sm">
                    Trạng thái: {transactionStatusText[tx.transactionStatus]} · Ghi nhận:{' '}
                    {applicationStatusText[tx.applicationStatus]}
                  </p>
                  <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-slate-500">
                    <span>
                      Tạo lúc: {formatDateTime(tx.recordedAt)}
                      {tx.gatewayPaidAt ? ` · Thanh toán cổng: ${formatDateTime(tx.gatewayPaidAt)}` : ''}
                    </span>
                    <Link className="font-medium text-blue-700 underline" to={`/my-bookings/${tx.bookingId}`}>
                      Xem chuyến thuê
                    </Link>
                  </div>
                </article>
              ))}
            </div>
          )}

          <nav aria-label="Phân trang" className="flex items-center justify-between gap-3">
            <button type="button" className={secondary} disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>
              Trước
            </button>
            <span>
              Trang {page} / {Math.max(data.totalPages, 1)}
            </span>
            <button
              type="button"
              className={secondary}
              disabled={page >= data.totalPages}
              onClick={() => setPage((p) => p + 1)}
            >
              Sau
            </button>
          </nav>
        </>
      )}
    </main>
  )
}