import { useCallback, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import { bookingApi } from '../../booking/api/bookingApi'
import { ErrorNotice, Pagination } from '../../booking/components/bookingUi'
import { panel } from '../../booking/components/bookingHelpers'
import { useLoad } from '../../booking/components/useBookingLoad'
export function PromotionRedemptionsPage({view}:{view:'owner'|'admin'}){const {promotionId=''}=useParams(),[page,setPage]=useState(1);const load=useCallback((signal:AbortSignal)=>bookingApi.redemptions(view,promotionId,page,signal),[view,promotionId,page]);const state=useLoad(load);return <main className="mx-auto max-w-5xl space-y-4 p-6"><h1 className="text-2xl font-bold">Lịch sử sử dụng ưu đãi</h1><p className="break-all">Mã ưu đãi: {promotionId}</p><ErrorNotice error={state.error}/>{state.loading&&<p>Đang tải…</p>}{state.data&&<>{state.data.items.length===0&&<p>Chưa có lượt sử dụng.</p>}{state.data.items.map(r=><section className={panel} key={r.redemptionId}><Link className="text-blue-700 underline" to={`/${view}/bookings/${r.bookingId}`}>Chuyến thuê {r.bookingId}</Link><p>{r.redemptionStatus} · {formatMoney(r.discountAmount)}</p><p>Giữ lượt: {formatDateTime(r.reservedAt)}</p>{r.consumedAt&&<p>Sử dụng: {formatDateTime(r.consumedAt)}</p>}{r.releasedAt&&<p>Hoàn lượt: {formatDateTime(r.releasedAt)} · {r.releaseReason}</p>}</section>)}<Pagination page={page} total={state.data.totalPages} change={setPage}/></>}</main>}
