import { SearchDateTime } from '../../vehicle/components/VehicleSearchControls'
import { useConfirmDialog } from '../../../shared/components/useConfirmDialog'
import { shiftMinutes } from '../../vehicle/vehicleSearchCalendar'
import { useCallback, useRef, useState } from 'react'
import type { FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { ApiClientError } from '../../../shared/api/apiClient'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import type { PromotionUpsertRequest } from '../../../shared/types/contracts'
import { PromotionEffectiveStatusValues, PromotionScopeValues } from '../../../shared/types/enums'
import { button, secondary, field, panel, errorText, toVietnamUtc } from '../../booking/components/bookingHelpers'
import { ErrorNotice, Pagination } from '../../booking/components/bookingUi'
import { useLoad } from '../../booking/components/useBookingLoad'
import { promotionDefinitionApi } from './promotionDefinitionApi'
import type { PromotionAction, PromotionDefinitionDto, PromotionFilters, PromotionView } from './promotionDefinitionApi'
import { actionsFor, canEditPromotion, fundingExposure, parseVehicleIds, scopesFor, toVietnamInput } from './promotionDefinitionPolicy'

const base = (view: PromotionView) => `/${view}/promotions`
const statusLabels = { DRAFT: 'Bản nháp', ACTIVE: 'Đang hoạt động', INACTIVE: 'Ngừng hoạt động', SUSPENDED: 'Bị khóa', DELETED: 'Đã xóa', EXPIRED: 'Hết hạn', SCHEDULED: 'Sắp diễn ra' }
const scopeLabels = { ALL_PLATFORM: 'Toàn hệ thống', ALL_OWNER_VEHICLES: 'Tất cả xe của tôi', SELECTED_VEHICLES: 'Xe được chọn' }
const actionLabels = { activate: 'Kích hoạt', deactivate: 'Ngừng kích hoạt', delete: 'Xóa mềm', suspend: 'Khóa', reinstate: 'Khôi phục' }
const initialFilters: PromotionFilters = { q: '', status: '', scope: '' }
const messages: Record<string, string> = {
  INVALID_PROMOTION_CONFIGURATION: 'Cấu hình ưu đãi không hợp lệ.', INVALID_PROMOTION_CODE: 'Mã chỉ gồm 4–32 ký tự A-Z, 0-9 hoặc dấu gạch ngang.',
  PROMOTION_CODE_EXISTS: 'Mã đã được sử dụng, kể cả mã đã xóa.', PROMOTION_CODE_IMMUTABLE: 'Không được đổi mã đã tạo.',
  PROMOTION_QUOTA_BELOW_USAGE: 'Hạn mức mới thấp hơn số lượt đã giữ hoặc sử dụng.', PROMOTION_VEHICLE_SCOPE_INVALID: 'Có xe không thuộc phạm vi được phép.',
  INVALID_PROMOTION_EXPOSURE: 'Giá trị tài trợ vượt giới hạn hoặc không hợp lệ.', PROMOTION_EDIT_FORBIDDEN: 'Không được sửa voucher này.',
  PROMOTION_STATUS_TRANSITION_NOT_ALLOWED: 'Không thể chuyển trạng thái này.', VERSION_CONFLICT: 'Dữ liệu đã thay đổi. Hãy tải lại.',
  IDEMPOTENCY_KEY_REUSED: 'Mã yêu cầu đã gắn với nội dung khác.', PROMOTION_DEPENDENCY_UNAVAILABLE: 'Module phụ thuộc chưa sẵn sàng.',
}
function message(e: unknown): string {
  if (e instanceof ApiClientError) {
    const text = e.errors.map(x => messages[x.code]).filter(Boolean).join(' ')
    if (text) return text
  }
  return errorText(e)
}

export function PromotionListPage({ view }: { view: PromotionView }) {
  const [filters, setFilters] = useState<PromotionFilters>(initialFilters)
  const [applied, setApplied] = useState<PromotionFilters>(initialFilters)
  const [page, setPage] = useState(1)
  const load = useCallback((signal: AbortSignal) => promotionDefinitionApi.list(view, applied, page, signal), [view, applied, page])
  const state = useLoad(load)
  return <main className="mx-auto max-w-6xl space-y-4 p-6">
    <div className="flex flex-wrap items-center justify-between gap-3">
      <h1 className="text-2xl font-bold">Quản lý khuyến mãi</h1>
      <Link className={button} to={`${base(view)}/new`}>Tạo ưu đãi</Link>
    </div>
    <form className={`${panel} grid gap-3 sm:grid-cols-2 lg:grid-cols-3`} onSubmit={e => { e.preventDefault(); setPage(1); setApplied({ ...filters }) }}>
      <label>Mã hoặc tên<input className={field} maxLength={100} value={filters.q} onChange={e => setFilters(f => ({ ...f, q: e.target.value }))}/></label>
      <label>Trạng thái<select className={field} value={filters.status} onChange={e => setFilters(f => ({ ...f, status: e.target.value as PromotionFilters['status'] }))}><option value="">Tất cả</option>{PromotionEffectiveStatusValues.map(s => <option key={s} value={s}>{statusLabels[s]}</option>)}</select></label>
      <label>Phạm vi<select className={field} value={filters.scope} onChange={e => setFilters(f => ({ ...f, scope: e.target.value as PromotionFilters['scope'] }))}><option value="">Tất cả</option>{(view === 'admin' ? PromotionScopeValues : scopesFor(view)).map(s => <option key={s} value={s}>{scopeLabels[s]}</option>)}</select></label>
      {view === 'admin' && <><label>Nguồn tài trợ<select className={field} value={filters.fundingSource ?? ''} onChange={e => setFilters(f => ({ ...f, fundingSource: e.target.value as PromotionFilters['fundingSource'] }))}><option value="">Tất cả</option><option value="OWNER">Chủ xe</option><option value="ADMIN">Nền tảng</option></select></label><label>Owner ID<input className={field} value={filters.ownerId ?? ''} onChange={e => setFilters(f => ({ ...f, ownerId: e.target.value.trim() }))}/></label></>}
      <div className="flex items-end gap-2"><button className={button}>Lọc</button><button className={secondary} type="button" onClick={() => { setFilters(initialFilters); setApplied(initialFilters); setPage(1) }}>Xóa lọc</button></div>
    </form>
    <ErrorNotice error={state.error}/>{state.loading && <p role="status">Đang tải…</p>}
    {state.data && <><p>{state.data.totalItems} ưu đãi</p>{state.data.items.length === 0 && <p>Không có ưu đãi phù hợp.</p>}
      <div className="grid gap-4 md:grid-cols-2">{state.data.items.map(row => <section key={row.promotionId} className={panel}>
        <div className="flex flex-wrap justify-between gap-2"><h2 className="font-bold">{row.code} · {row.name}</h2><span>{statusLabels[row.effectiveStatus]}</span></div>
        <p className="text-xl font-semibold">{formatMoney(row.discountAmount)}</p><p>{scopeLabels[row.scope]} · {row.fundingSource === 'OWNER' ? 'Chủ xe tài trợ' : 'Nền tảng tài trợ'}</p>
        <p>Đã giữ {row.reservedCount} · Đã dùng {row.consumedCount} · Còn {row.availableCount}</p><p>Hạn mức tài trợ: {formatMoney(row.maximumFundingExposure)}</p>
        <div className="flex flex-wrap gap-2"><Link className={secondary} to={`${base(view)}/${row.promotionId}`}>Chi tiết</Link><Link className={secondary} to={`${base(view)}/${row.promotionId}/redemptions`}>Lịch sử</Link></div>
      </section>)}</div><Pagination page={page} total={state.data.totalPages} change={setPage}/></>}
  </main>
}

export function PromotionDetailPage({ view }: { view: PromotionView }) {
  const { promotionId = '' } = useParams()
  const [revision, setRevision] = useState(0)
  const load = useCallback((signal: AbortSignal) => promotionDefinitionApi.detail(view, promotionId, signal), [view, promotionId])
  const state = useLoad(load, revision)
  return <main className="mx-auto max-w-4xl space-y-4 p-6"><Link className="text-blue-700 underline" to={base(view)}>← Danh sách ưu đãi</Link><ErrorNotice error={state.error}/>{state.loading && <p>Đang tải…</p>}{state.data && <Detail key={`${promotionId}-${revision}`} view={view} row={state.data} reload={() => setRevision(n => n + 1)}/>}</main>
}
function Detail({ view, row, reload }: { view: PromotionView; row: PromotionDefinitionDto; reload: () => void }) {
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [reason, setReason] = useState('')
  const inFlight = useRef(false)
  const { confirm, dialog } = useConfirmDialog()
  async function change(action: PromotionAction) {
    if (inFlight.current) return
    const moderated = action === 'suspend' || action === 'reinstate'
    if (moderated && !reason.trim()) { setError('Nhập lý do kiểm duyệt.'); return }
    const activating = action === 'activate'
    if (!await confirm(activating ? 'Ưu đãi sẽ được áp dụng trong thời gian hiệu lực và phạm vi đã thiết lập. Vui lòng kiểm tra trước khi kích hoạt.' : `Bạn có chắc muốn ${actionLabels[action].toLocaleLowerCase('vi')} mã ${row.code}?`, {
      title: activating ? 'Kích hoạt mã ưu đãi' : `${actionLabels[action]} mã ưu đãi`,
      confirmLabel: activating ? 'Xác nhận kích hoạt' : actionLabels[action],
      details: activating ? [
        `Mã: ${row.code} · ${row.name}`,
        `Giảm: ${formatMoney(row.discountAmount)}`,
        `Phạm vi: ${scopeLabels[row.scope]}`,
        `Hiệu lực: ${formatDateTime(row.startsAt)} – ${formatDateTime(row.endsAt)}`,
        `Tổng lượt: ${row.maxRedemptions} · Mỗi tài khoản: ${row.perAccountLimit}`,
        `Hạn mức tài trợ tối đa: ${formatMoney(row.maximumFundingExposure)}`,
      ] : [`Mã: ${row.code}`, ...(moderated ? [`Lý do: ${reason.trim()}`] : [])],
    })) return
    if (inFlight.current) return
    inFlight.current = true; setBusy(true); setError('')
    try { await promotionDefinitionApi.change(view, row.promotionId, action, moderated ? reason.trim() : undefined); reload() }
    catch (e) { setError(message(e)) }
    finally { inFlight.current = false; setBusy(false) }
  }
  return <>{dialog}<section className={panel}>
    <h1 className="text-2xl font-bold">{row.code} · {row.name}</h1><p>{statusLabels[row.effectiveStatus]} · {scopeLabels[row.scope]}</p>
    <p>{row.description || 'Không có mô tả.'}</p><p>Giảm: {formatMoney(row.discountAmount)}</p><p>Hiệu lực: {formatDateTime(row.startsAt)} – {formatDateTime(row.endsAt)}</p>
    <p>Hạn mức: {row.maxRedemptions} · Mỗi tài khoản: {row.perAccountLimit}</p><p>Đã giữ: {row.reservedCount} · Đã dùng: {row.consumedCount} · Còn: {row.availableCount}</p>
    <p>Tài trợ: {row.fundingSource === 'OWNER' ? 'Chủ xe' : 'Nền tảng'} · Tối đa {formatMoney(row.maximumFundingExposure)}</p>
    <p>Thuê tối thiểu: {row.minBillableDays ?? 'Không giới hạn'} {row.minBillableDays ? 'ngày' : ''}</p>
    {row.vehicleIds.length > 0 && <div><p>Xe áp dụng:</p><ul className="break-all text-sm">{row.vehicleIds.map(id => <li key={id}>{id}</li>)}</ul></div>}
    <p>Phiên bản khuyến mãi: {row.promotionVersion}</p><div className="flex flex-wrap gap-2">{canEditPromotion(view, row) && <Link className={button} to={`${base(view)}/${row.promotionId}/edit`}>Chỉnh sửa</Link>}<Link className={secondary} to={`${base(view)}/${row.promotionId}/redemptions`}>Lịch sử sử dụng</Link><button className={secondary} onClick={reload}>Tải lại</button></div>
  </section><section className={panel}><h2 className="font-bold">Thao tác trạng thái</h2><ErrorNotice error={error}/>{view === 'admin' && actionsFor(view, row).some(a => a === 'suspend' || a === 'reinstate') && <label>Lý do kiểm duyệt<textarea className={field} maxLength={1000} value={reason} onChange={e => setReason(e.target.value)}/></label>}<div className="flex flex-wrap gap-2">{actionsFor(view, row).map(action => <button key={action} className={secondary} disabled={busy} onClick={() => void change(action)}>{actionLabels[action]}</button>)}</div>{actionsFor(view, row).length === 0 && <p>Không có thao tác trạng thái phù hợp.</p>}</section></>
}

export function PromotionEditPage({ view, create = false }: { view: PromotionView; create?: boolean }) {
  const { promotionId = '' } = useParams()
  if (create) return <Editor view={view}/>
  return <LoadedEditor view={view} id={promotionId}/>
}
function LoadedEditor({ view, id }: { view: PromotionView; id: string }) {
  const load = useCallback((signal: AbortSignal) => promotionDefinitionApi.detail(view, id, signal), [view, id])
  const state = useLoad(load)
  return <><ErrorNotice error={state.error}/>{state.loading && <p>Đang tải…</p>}{state.data && (canEditPromotion(view, state.data) ? <Editor key={state.data.version} view={view} row={state.data}/> : <p>Không có quyền chỉnh sửa ưu đãi này.</p>)}</>
}
function Editor({ view, row }: { view: PromotionView; row?: PromotionDefinitionDto }) {
  const navigate = useNavigate()
  const [form, setForm] = useState<PromotionUpsertRequest>(() => row ? {
    code: row.code, name: row.name, description: row.description, discountAmount: row.discountAmount, scope: row.scope, vehicleIds: row.vehicleIds,
    startsAt: toVietnamInput(row.startsAt), endsAt: toVietnamInput(row.endsAt), maxRedemptions: row.maxRedemptions,
    perAccountLimit: row.perAccountLimit, minBillableDays: row.minBillableDays, version: row.version,
  } : { code: '', name: '', description: '', discountAmount: 0, scope: scopesFor(view)[0], vehicleIds: [], startsAt: '', endsAt: '', maxRedemptions: 100, perAccountLimit: 1, minBillableDays: null, version: null })
  const [vehicleText, setVehicleText] = useState(row?.vehicleIds.join('\n') ?? '')
  const [busy, setBusy] = useState(false)
  const [uncertain, setUncertain] = useState(false)
  const [error, setError] = useState('')
  const pending = useRef<{ key: string; request: PromotionUpsertRequest } | null>(null)
  const inFlight = useRef(false)
  const exposure = fundingExposure(form.discountAmount, form.maxRedemptions)
  function patch<K extends keyof PromotionUpsertRequest>(key: K, value: PromotionUpsertRequest[K]) { setForm(f => ({ ...f, [key]: value })) }
  async function submit(e: FormEvent) {
    e.preventDefault()
    if (inFlight.current) return
    setError(''); inFlight.current = true; setBusy(true)
    try {
      let request = pending.current?.request
      if (!request) {
        if (!form.startsAt || !form.endsAt) throw new Error('Vui lòng chọn thời điểm bắt đầu và kết thúc ưu đãi.')
        if (exposure === null || !form.name.trim() || form.perAccountLimit < 1 || form.perAccountLimit > form.maxRedemptions) throw new Error('Kiểm tra giá trị và hạn mức ưu đãi.')
        if (!row && !/^[A-Z0-9-]{4,32}$/.test((form.code ?? '').trim().toUpperCase())) throw new Error('Mã ưu đãi không hợp lệ.')
        request = { ...form, code: row ? null : (form.code ?? '').trim().toUpperCase(), name: form.name.trim(), description: form.description?.trim() || null,
          startsAt: toVietnamUtc(form.startsAt), endsAt: toVietnamUtc(form.endsAt), vehicleIds: form.scope === 'SELECTED_VEHICLES' ? parseVehicleIds(vehicleText) : [] }
        if (Date.parse(request.endsAt) <= Date.parse(request.startsAt)) throw new Error('Ngày kết thúc phải sau ngày bắt đầu.')
        if (!row) pending.current = { key: crypto.randomUUID(), request }
      }
      const result = row ? await promotionDefinitionApi.update(view, row.promotionId, request) : await promotionDefinitionApi.create(view, request, pending.current!.key)
      pending.current = null; setUncertain(false); navigate(`${base(view)}/${result.promotionId}`)
    } catch (e) {
      setError(message(e))
      if (pending.current) {
        // Only known business rejection permits new create intent; unknown transport/commit outcomes reuse the exact payload/key.
        const definitive = e instanceof ApiClientError && [400, 403, 409].includes(e.status) && e.errors.length > 0 &&
          e.errors.every(x => ['INVALID_PROMOTION_CONFIGURATION','INVALID_PROMOTION_CODE','INVALID_PROMOTION_EXPOSURE','PROMOTION_CODE_EXISTS','PROMOTION_VEHICLE_SCOPE_INVALID','OWNER_NOT_ELIGIBLE'].includes(x.code))
        if (definitive) { pending.current = null; setUncertain(false) } else setUncertain(true)
      }
    } finally { inFlight.current = false; setBusy(false) }
  }
  return <main className="mx-auto max-w-3xl space-y-4 p-6"><Link className="text-blue-700 underline" to={row ? `${base(view)}/${row.promotionId}` : base(view)}>← Quay lại</Link><h1 className="text-2xl font-bold">{row ? 'Sửa ưu đãi' : 'Tạo ưu đãi'}</h1><ErrorNotice error={error}/>{uncertain && <p role="status" className="rounded bg-amber-50 p-3">Chưa xác định kết quả tạo. Bấm thử lại với cùng nội dung và mã yêu cầu; không tạo yêu cầu mới.</p>}
    <form className={panel} onSubmit={submit}><fieldset className="space-y-3" disabled={busy || uncertain}>
      <label className="block">Mã ưu đãi<input className={field} required minLength={4} maxLength={32} disabled={!!row} value={form.code ?? ''} onChange={e => patch('code', e.target.value)}/></label>
      <label className="block">Tên<input className={field} required maxLength={100} value={form.name} onChange={e => patch('name', e.target.value)}/></label>
      <label className="block">Mô tả<textarea className={field} maxLength={500} value={form.description ?? ''} onChange={e => patch('description', e.target.value)}/></label>
      <label className="block">Giảm cố định (VND)<input className={field} type="number" required min={1} step={1} value={form.discountAmount} onChange={e => patch('discountAmount', Number(e.target.value))}/></label>
      <label className="block">Phạm vi<select className={field} value={form.scope} onChange={e => patch('scope', e.target.value as PromotionUpsertRequest['scope'])}>{scopesFor(view).map(s => <option key={s} value={s}>{scopeLabels[s]}</option>)}</select></label>
      {form.scope === 'SELECTED_VEHICLES' && <label className="block">ID xe (mỗi dòng một ID)<textarea className={field} required value={vehicleText} onChange={e => setVehicleText(e.target.value)}/><span className="text-sm text-slate-600">Máy chủ xác minh xe và quyền sở hữu. Danh sách chọn xe sẽ nối từ module Vehicle.</span></label>}
      <div className="grid gap-3 sm:grid-cols-2"><SearchDateTime label="Bắt đầu" mode="any" value={form.startsAt} onChange={v => patch('startsAt', v)}/><SearchDateTime label="Kết thúc" mode="any" min={form.startsAt ? shiftMinutes(form.startsAt, 1) : ''} value={form.endsAt} onChange={v => patch('endsAt', v)}/></div>
      {form.startsAt && form.endsAt && form.endsAt <= form.startsAt && <p role="alert" className="text-sm text-red-700">Thời điểm kết thúc phải sau thời điểm bắt đầu.</p>}
      <div className="grid gap-3 sm:grid-cols-2"><label>Tổng lượt<input className={field} type="number" required min={1} max={100000} value={form.maxRedemptions} onChange={e => patch('maxRedemptions', Number(e.target.value))}/></label><label>Lượt mỗi tài khoản<input className={field} type="number" required min={1} max={form.maxRedemptions} value={form.perAccountLimit} onChange={e => patch('perAccountLimit', Number(e.target.value))}/></label></div>
      <label className="block">Số ngày thuê tối thiểu (để trống nếu không giới hạn)<input className={field} type="number" min={1} value={form.minBillableDays ?? ''} onChange={e => patch('minBillableDays', e.target.value === '' ? null : Number(e.target.value))}/></label>
      <p>Nguồn tài trợ: {view === 'admin' ? 'Nền tảng' : 'Chủ xe'}</p><p>Hạn mức tài trợ tối đa: {exposure === null ? 'Không hợp lệ' : formatMoney(exposure)}</p>
    </fieldset><button className={button} disabled={busy || exposure === null}>{busy ? 'Đang lưu…' : uncertain ? 'Thử lại yêu cầu' : row ? 'Lưu thay đổi' : 'Tạo bản nháp'}</button></form>
  </main>
}
