import '../promotionPages.css'
import { useCallback, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import { bookingApi } from '../../booking/api/bookingApi'
import { ErrorNotice, Pagination } from '../../booking/components/bookingUi'
import { panel } from '../../booking/components/bookingHelpers'
import { useLoad } from '../../booking/components/useBookingLoad'
import type { RedemptionStatus, PromotionReleaseReason } from '../../../shared/types/enums'

const statusLabels: Record<RedemptionStatus, string> = { RESERVED: 'Đang giữ lượt', CONSUMED: 'Đã sử dụng', RELEASED: 'Đã hoàn lượt' }
const releaseLabels: Record<PromotionReleaseReason, string> = { BOOKING_REJECTED: 'Yêu cầu thuê bị từ chối', BOOKING_EXPIRED: 'Yêu cầu thuê hết hạn', PRE_CONFIRM_CANCELLED: 'Hủy trước khi xác nhận', OWNER_FAULT: 'Lỗi thuộc chủ xe', NO_FAULT: 'Không thuộc lỗi của hai bên' }

export function PromotionRedemptionsPage({ view }: { view: 'owner' | 'admin' }) {
  const { promotionId = '' } = useParams()
  const [page, setPage] = useState(1)
  const load = useCallback((signal: AbortSignal) => bookingApi.redemptions(view, promotionId, page, signal), [view, promotionId, page])
  const state = useLoad(load)
  return <main className="mr-promo mx-auto max-w-5xl space-y-4 p-6">
    <Link className="mr-promo-back" to={`/${view}/promotions/${promotionId}`}>← Chi tiết ưu đãi</Link>
    <h1 className="text-2xl font-bold">Lịch sử sử dụng ưu đãi</h1>
    <ErrorNotice error={state.error}/>
    {state.loading && <p role="status">Đang tải…</p>}
    {!state.error && state.data && <>
      {state.data.items.length === 0 && <section className={panel}>Chưa có lượt sử dụng.</section>}
      {state.data.items.map(r => <section className={`${panel} mr-promo-redemption`} key={r.redemptionId}>
        <div className="flex flex-wrap items-center justify-between gap-2"><span className="mr-promo-status" data-status={r.redemptionStatus}>{statusLabels[r.redemptionStatus] ?? 'Chưa xác định'}</span><strong className="mr-promo-amount">{formatMoney(r.discountAmount)}</strong></div>
        <dl className="mr-promo-times"><div><dt>Giữ lượt</dt><dd>{formatDateTime(r.reservedAt)}</dd></div>{r.consumedAt && <div><dt>Sử dụng</dt><dd>{formatDateTime(r.consumedAt)}</dd></div>}{r.releasedAt && <div><dt>Hoàn lượt</dt><dd>{formatDateTime(r.releasedAt)}</dd></div>}</dl>
        {r.releasedAt && r.releaseReason && <p>Lý do: {releaseLabels[r.releaseReason] ?? 'Chưa xác định'}</p>}
        <Link className="mr-promo-back" to={`/${view}/bookings/${r.bookingId}`}>Xem chuyến thuê →</Link>
      </section>)}
      <Pagination page={page} total={state.data.totalPages} change={setPage}/>
    </>}
  </main>
}
