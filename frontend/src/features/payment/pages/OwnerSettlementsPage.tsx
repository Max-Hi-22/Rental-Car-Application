import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { EmptyState } from '../../../shared/components/EmptyState'
import { ErrorState } from '../../../shared/components/ErrorState'
import { LoadingState } from '../../../shared/components/LoadingState'
import type { PagedDto } from '../../../shared/types/api'
import type { OwnerSettlementDto } from '../../../shared/types/contracts'
import { SettlementStatusValues, type SettlementStatus } from '../../../shared/types/enums'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import { paymentApi } from '../api/paymentApi'
import {
  field,
  panel,
  paymentErrorText,
  secondary,
  settlementStatusText,
  toVietnamUtc,
} from '../components/paymentHelpers'

export function OwnerSettlementsPage() {
  const [page, setPage] = useState(1)
  const [status, setStatus] = useState<SettlementStatus | ''>('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [appliedFilters, setAppliedFilters] = useState<{
    status?: SettlementStatus | ''
    fromDate?: string
    toDate?: string
  }>({})

  const [data, setData] = useState<PagedDto<OwnerSettlementDto> | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    Promise.resolve().then(async () => {
      if (!active) return
      setLoading(true)
      setError('')
      try {
        const res = await paymentApi.getOwnerSettlements({ ...appliedFilters, page })
        if (!active) return
        setData(res)
      } catch (e) {
        if (!active) return
        setError(paymentErrorText(e))
      } finally {
        if (active) setLoading(false)
      }
    })
    return () => {
      active = false
    }
  }, [appliedFilters, page])

  return (
    <main className="mx-auto max-w-6xl space-y-5 p-6">
      <h1 className="text-2xl font-bold">Quyết toán doanh thu chủ xe</h1>

      <form
        className={`${panel} grid gap-3 sm:grid-cols-3`}
        onSubmit={(e) => {
          e.preventDefault()
          try {
            setAppliedFilters({
              status,
              fromDate: from ? toVietnamUtc(from) : undefined,
              toDate: to ? toVietnamUtc(to) : undefined,
            })
            setPage(1)
            setError('')
          } catch (err) {
            setError(err instanceof Error ? err.message : 'Bộ lọc không hợp lệ.')
          }
        }}
      >
        <label className="block text-sm">
          Trạng thái quyết toán
          <select
            className={field}
            value={status}
            onChange={(e) => setStatus(e.target.value as SettlementStatus | '')}
          >
            <option value="">Tất cả</option>
            {SettlementStatusValues.map((s) => (
              <option key={s} value={s}>
                {settlementStatusText[s]}
              </option>
            ))}
          </select>
        </label>

        <label className="block text-sm">
          Ghi nhận từ (UTC+7)
          <input className={field} type="datetime-local" value={from} onChange={(e) => setFrom(e.target.value)} />
        </label>

        <label className="block text-sm">
          Ghi nhận trước (UTC+7)
          <input className={field} type="datetime-local" value={to} onChange={(e) => setTo(e.target.value)} />
        </label>

        <div className="sm:col-span-3">
          <button type="submit" className={secondary}>
            Lọc quyết toán
          </button>
        </div>
      </form>

      {error && <ErrorState message={error} />}
      {loading && <LoadingState />}

      {data && !loading && (
        <>
          <p className="text-sm text-slate-600">Tổng cộng {data.totalItems} khoản quyết toán</p>
          {data.items.length === 0 ? (
            <EmptyState message="Chưa có dữ liệu quyết toán." />
          ) : (
            <div className="space-y-3">
              {data.items.map((item) => (
                <article key={item.bookingId} className={panel}>
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div>
                      <h2 className="font-bold">
                        {settlementStatusText[item.settlementStatus] ?? item.settlementStatus}
                      </h2>
                      <p className="break-all text-xs text-slate-500">Chuyến thuê: {item.bookingId}</p>
                    </div>
                    <span className="text-lg font-bold text-green-700">
                      {formatMoney(item.totalEntitlementAmount)}
                    </span>
                  </div>
                  <dl className="grid grid-cols-2 gap-2 text-sm sm:grid-cols-4">
                    <div>
                      <dt className="text-slate-500">Tiền thuê khách trả</dt>
                      <dd className="font-medium">{formatMoney(item.customerRentalAmount)}</dd>
                    </div>
                    <div>
                      <dt className="text-slate-500">Trợ giá từ sàn</dt>
                      <dd className="font-medium">{formatMoney(item.adminSubsidyAmount)}</dd>
                    </div>
                    <div>
                      <dt className="text-slate-500">Phí hủy được hưởng</dt>
                      <dd className="font-medium">{formatMoney(item.cancellationFeeAmount)}</dd>
                    </div>
                    <div>
                      <dt className="text-slate-500">Ngày ghi nhận</dt>
                      <dd className="font-medium">
                        {item.recognizedAt ? formatDateTime(item.recognizedAt) : 'Chưa ghi nhận'}
                      </dd>
                    </div>
                  </dl>
                  <Link
                    className="inline-block text-sm font-medium text-blue-700 underline"
                    to={`/owner/bookings/${item.bookingId}`}
                  >
                    Xem chi tiết chuyến thuê
                  </Link>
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