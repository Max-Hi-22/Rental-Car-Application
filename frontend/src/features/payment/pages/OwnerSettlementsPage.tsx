import './paymentPages.css'
import { SearchDateTime, SearchChoice } from '../../vehicle/components/VehicleSearchControls'
import { SlidersHorizontal, RotateCcw } from 'lucide-react'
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
  panel,
  paymentErrorText,
  secondary,
  button,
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
    <main className="mr-pay-page mr-pay-settlements mx-auto max-w-6xl space-y-5 p-6">
      <h1 className="text-2xl font-bold">Quyết toán doanh thu</h1>

      <form
        className={`${panel} mr-pay-toolbar mr-pay-settlement-filter`}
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
        <SearchChoice variant="field" label="Trạng thái" value={status} choices={[{value:'',label:'Tất cả'}, ...SettlementStatusValues.map(value => ({value,label:settlementStatusText[value]}))]} onChange={value => setStatus(value as SettlementStatus | '')}/>

        <SearchDateTime label="Ghi nhận từ" mode="any" value={from} onChange={setFrom}/>

        <SearchDateTime label="Ghi nhận trước" mode="any" value={to} onChange={setTo}/>

        <div className="mr-pay-filter-actions">
          <button type="submit" className={button}><SlidersHorizontal size={15}/> Lọc</button>
          <button type="button" className={secondary} onClick={() => { setStatus(''); setFrom(''); setTo(''); setAppliedFilters({}); setPage(1); setError('') }}><RotateCcw size={15}/> Đặt lại</button>
        </div>
      </form>

      {error && <ErrorState message={error} />}
      {loading && <LoadingState />}

      {data && !loading && !error && (
        <>
          <p className="text-sm text-slate-600">Tổng cộng {data.totalItems} khoản quyết toán</p>
          {data.items.length === 0 ? (
            <EmptyState message="Chưa có dữ liệu quyết toán." />
          ) : (
            <div className="space-y-3">
              {data.items.map((item) => (
                <article key={item.bookingId} className={`${panel} mr-pay-settlement-card`}>
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <div>
                      <h2 className="mr-pay-status" data-status={item.settlementStatus}>
                        {settlementStatusText[item.settlementStatus] ?? item.settlementStatus}
                      </h2>
                      <p className="mr-pay-reference" title={item.bookingId}>Chuyến thuê: {item.bookingId.slice(0, 8)}…</p>
                    </div>
                    <span className="mr-pay-money">
                      {formatMoney(item.totalEntitlementAmount)}
                    </span>
                  </div>
                  <dl className="mr-pay-settlement-breakdown">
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