import { useCallback, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { formatDateTime } from '../../../shared/utils/format'
import { bookingApi } from '../../booking/api/bookingApi'
import { accountApi, markNotificationsRead, type NotificationItem } from '../api/accountApi'
import { ErrorNotice, Loaded, Pager, Screen, useAction } from '../components/accountUi'
import { useAuth } from '../components/useAuth'

function CategoryIcon({ icon }: { icon: string }) {
  if (!['calendar', 'car', 'user'].includes(icon)) return <>{icon}</>
  return <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    {icon === 'calendar' ? <><rect x="3" y="5" width="18" height="16" rx="2"/><path d="M16 3v4M8 3v4M3 10h18m-13 5h2m4 0h2"/></> : icon === 'car' ? <><path d="m5 11 2-5h10l2 5M5 17v2m14-2v2M5 11h14l2 3v3H3v-3z"/><path d="M7 14h1m8 0h1"/></> : <><circle cx="12" cy="8" r="4"/><path d="M4 21v-2a8 8 0 0 1 16 0v2"/></>}
  </svg>
}

function category(n: NotificationItem) {
  if (n.notificationType.startsWith('PAYMENT_')) return { label: 'Thanh toán', icon: '₫', color: 'bg-emerald-100 text-emerald-700' }
  if (n.notificationType.includes('EXCEPTION')) return { label: 'Sự cố', icon: '!', color: 'bg-amber-100 text-amber-800' }
  if (n.notificationType.startsWith('REVIEW_')) return { label: 'Đánh giá', icon: '★', color: 'bg-yellow-100 text-yellow-700' }
  if (n.entityType?.toUpperCase() === 'BOOKING') return { label: 'Chuyến thuê', icon: 'calendar', color: 'bg-blue-100 text-blue-700' }
  if (n.entityType?.toUpperCase() === 'VEHICLE') return { label: 'Phương tiện', icon: 'car', color: 'bg-indigo-100 text-indigo-700' }
  return { label: 'Tài khoản', icon: 'user', color: 'bg-slate-100 text-slate-700' }
}

export function NotificationsPage({ embedded = false }: { embedded?: boolean } = {}) {
  const [page, setPage] = useState(1)
  const [unreadOnly, setUnreadOnly] = useState(false)
  const { session } = useAuth()
  const navigate = useNavigate()
  const load = useCallback(() => accountApi.notifications(page, unreadOnly), [page, unreadOnly])
  const action = useAction()
  async function open(n: NotificationItem, reload: () => void) {
    if (!session) return
    const roles = session.account.effectiveRoles
    const id = n.entityId
    const type = n.entityType?.toUpperCase()
    let target: string | null = null
    // Determine the actual participant, not merely the user's current roles.
    // Owners can also rent other people's vehicles.
    if (id && type === 'BOOKING') {
      const booking = await bookingApi.detail(id)
      if (roles.includes('ADMIN')) target = `/admin/bookings/${id}`
      else if (booking.ownerId === session.account.accountId) target = `/owner/bookings/${id}`
      else if (booking.renterId === session.account.accountId) target = `/my-bookings/${id}`
      else throw new Error('Không thể truy cập chuyến thuê này.')
    } else if (id && type === 'VEHICLE' && roles.includes('VEHICLE_OWNER')) target = `/owner/vehicles/${id}`
    else if (type === 'ACCOUNT') target = '/account'
    if (!n.readAt) await markNotificationsRead(n.notificationId)
    if (target) navigate(target)
    else reload()
  }
  const content = <div className="space-y-4">
    <div className="flex flex-wrap items-center justify-between gap-3"><div className="flex gap-2" aria-label="Lọc thông báo">
      {[false, true].map(value => <button key={String(value)} type="button" aria-pressed={unreadOnly === value} className={`rounded-full px-4 py-2 text-sm font-semibold ${unreadOnly === value ? 'bg-blue-100 text-blue-800' : 'bg-white text-slate-600 border border-slate-200'}`} onClick={() => { setPage(1); setUnreadOnly(value) }}>{value ? 'Chưa đọc' : 'Tất cả'}</button>)}
    </div></div>
    <Loaded key={`${page}:${unreadOnly}`} load={load}>{(data, reload) => <section className="space-y-3">
      <ErrorNotice text={action.error}/>
      <div className="flex items-center justify-between gap-3"><p className="text-sm text-slate-500">{data.totalItems} thông báo{unreadOnly ? ' chưa đọc' : ''}</p><button type="button" disabled={action.busy} className="rounded-lg px-3 py-2 text-sm font-semibold text-blue-700 hover:bg-blue-50 disabled:opacity-50" onClick={() => void action.run(async () => { await markNotificationsRead(); if (unreadOnly && page !== 1) setPage(1); else reload() }, '')}>✓ Đánh dấu đã đọc tất cả</button></div>
      {!data.items.length && <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-10 text-center text-slate-500">{unreadOnly ? 'Bạn đã đọc hết thông báo.' : 'Chưa có thông báo.'}</div>}
      {data.items.map(n => { const c = category(n); const entity = n.entityType?.toUpperCase(); const actionable = Boolean(n.entityId) && (entity === 'BOOKING' || entity === 'ACCOUNT' || (entity === 'VEHICLE' && session?.account.effectiveRoles.includes('VEHICLE_OWNER'))); return <article key={n.notificationId} className={`flex gap-4 rounded-2xl border p-4 shadow-sm ${n.readAt ? 'border-slate-200 bg-white' : 'border-blue-200 bg-blue-50/60'}`}>
        <span className={`flex h-11 w-11 shrink-0 items-center justify-center rounded-xl text-lg font-bold ${c.color}`} aria-hidden="true"><CategoryIcon icon={c.icon}/></span>
        <div className="min-w-0 flex-1"><button type="button" disabled={action.busy} className="block w-full text-left disabled:opacity-60" onClick={() => void action.run(() => open(n, reload), '')}>
          <div className="flex items-center gap-2 text-xs font-medium text-slate-500"><span>{c.label}</span>{!n.readAt && <span className="h-2 w-2 rounded-full bg-blue-600"/>}{!n.readAt && <span className="text-blue-700">Chưa đọc</span>}</div>
          <h2 className="mt-1 font-semibold text-slate-900">{n.title}</h2><p className="mt-1 break-words text-sm leading-relaxed text-slate-600">{n.message}</p>
          <div className="mt-2 flex flex-wrap items-center justify-between gap-2 text-xs text-slate-500"><time dateTime={n.createdAt}>{formatDateTime(n.createdAt)}</time>{actionable && <span className="font-semibold text-blue-700">Xem chi tiết →</span>}</div>
        </button>{!n.readAt && <button type="button" disabled={action.busy} className="mt-2 text-xs font-medium text-slate-600 underline underline-offset-2 disabled:opacity-50" onClick={() => void action.run(async () => { await markNotificationsRead(n.notificationId); if (unreadOnly && data.items.length === 1 && page > 1) setPage(p => p - 1); else reload() }, '')}>Đánh dấu đã đọc</button>}</div>
      </article> })}
      {data.totalPages > 1 && <Pager page={page} total={data.totalPages} onChange={setPage}/>}
    </section>}</Loaded>
  </div>
  return embedded ? content : <Screen title="Thông báo">{content}</Screen>
}
