import { useCallback, useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import type { CollateralType } from '../../../shared/types/enums'
import type { RentalQuoteDto, CreateBookingRequest } from '../../../shared/types/contracts'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import { useAuth } from '../../account/components/useAuth'
import { promotionMessage } from '../../promotion/shared/promotionMessages'
import { SearchDateTime } from '../../vehicle/components/VehicleSearchControls'
import { rentalPeriodError, shiftMinutes, readRentalSearchParams } from '../../vehicle/vehicleSearchCalendar'
import { vehicleApi } from '../../vehicle/vehicleApi'
import { bookingApi } from '../api/bookingApi'
import { QuoteAmounts } from '../pages/BookingCheckoutPage'
import { button, secondary, field, panel, errorText, toVietnamUtc, canEditRejectedSubmission } from './bookingHelpers'
import { ErrorNotice } from './bookingUi'
import { CancellationPolicyNotice } from './CancellationPolicyNotice'
import { useLoad } from './useBookingLoad'
import { rentalAvailabilityMessage } from './rentalAvailability'
import { ApiClientError } from '../../../shared/api/apiClient'

type PendingSubmission = { quote: RentalQuoteDto; request: CreateBookingRequest; key: string }

export function BookingRentalPanel({ vehicleId, initialSearch }: { vehicleId: string; initialSearch: string }) {
  const { session, ready } = useAuth()
  const canQuote = Boolean(session?.account.effectiveRoles.includes('RENTER'))
  return <RentalForm key={`${vehicleId}:${initialSearch}:${session?.account.accountId ?? 'guest'}`} vehicleId={vehicleId} initialSearch={initialSearch} canQuote={canQuote} ready={ready} signedIn={Boolean(session)} />
}

function RentalForm({ vehicleId, initialSearch, canQuote, ready, signedIn }: { vehicleId: string; initialSearch: string; canQuote: boolean; ready: boolean; signedIn: boolean }) {
  const initial = readRentalSearchParams(initialSearch)
  const [start, setStart] = useState(initial.start), [end, setEnd] = useState(initial.end)
  const [code, setCode] = useState(''), [appliedCode, setAppliedCode] = useState('')
  const [showPromos, setShowPromos] = useState(false), [revision, setRevision] = useState(0)
  const [choice, setChoice] = useState<{ quoteId: string; type: CollateralType } | null>(null)
  const [acceptedQuoteId, setAcceptedQuoteId] = useState('')
  const [pending, setPending] = useState<PendingSubmission | null>(null)
  const [busy, setBusy] = useState(false), [submitError, setSubmitError] = useState(''), [bookingId, setBookingId] = useState('')
  const [now, setNow] = useState(Date.now)
  const inFlight = useRef(false)
  useEffect(() => { const timer = window.setInterval(() => setNow(Date.now()), 1000); return () => window.clearInterval(timer) }, [])

  // Re-evaluate local eligibility when the user changes dates. The clock is also checked on submit.
  const periodError = start && end ? rentalPeriodError(start, end, new Date(now)) : null
  const valid = Boolean(start && end && !periodError)
  const loadQuote = useCallback(async (signal: AbortSignal) => {
    if (!ready || !canQuote || !valid) return null
    const scheduledStartAt = toVietnamUtc(start), scheduledEndAt = toVietnamUtc(end)
    // Reuse the authoritative occupancy API, never add the 120-minute buffer again in the browser.
    const check = () => vehicleApi.availability(vehicleId, scheduledStartAt, scheduledEndAt, signal)
    const before = await check()
    if (!before.isAvailable) throw new Error(rentalAvailabilityMessage(before))
    try {
      return await bookingApi.quote({ vehicleId, scheduledStartAt, scheduledEndAt, promotionCode: appliedCode || null }, signal)
    } catch (error) {
      // A concurrent acceptance can invalidate the interval after the preflight.
      if (error instanceof ApiClientError && error.errors.some(e => ['VEHICLE_UNAVAILABLE', 'VEHICLE_SCHEDULE_CONFLICT'].includes(e.code))) {
        const latest = await check().catch(() => null)
        if (latest && !latest.isAvailable) throw new Error(rentalAvailabilityMessage(latest), { cause: error })
      }
      throw error
    }
  }, [vehicleId, start, end, appliedCode, canQuote, ready, valid])
  const result = useLoad(loadQuote, revision)
  const loadAvailability = useCallback(async (signal: AbortSignal) => {
    if (!ready || canQuote || !valid) return null
    return vehicleApi.availability(vehicleId, toVietnamUtc(start), toVietnamUtc(end), signal)
  }, [vehicleId, start, end, ready, canQuote, valid])
  const availability = useLoad(loadAvailability, revision)
  const loadPromos = useCallback(async (signal: AbortSignal) => {
    if (!ready || !canQuote || !valid || !showPromos) return []
    return bookingApi.eligible({ vehicleId, scheduledStartAt: toVietnamUtc(start), scheduledEndAt: toVietnamUtc(end), promotionCode: null }, signal)
  }, [vehicleId, start, end, canQuote, ready, valid, showPromos])
  const promos = useLoad(loadPromos, revision)
  const quote = pending?.quote ?? result.data ?? null
  const collateral = pending?.request.collateralType ?? (choice?.quoteId === quote?.quoteId ? choice?.type : quote?.allowedCollateralTypes[0]) ?? null
  const acknowledged = Boolean(quote && acceptedQuoteId === quote.quoteId)
  const expired = Boolean(quote && Date.parse(quote.expiresAt) <= now)
  const unappliedCode = code.trim() !== appliedCode
  const locked = busy || pending !== null

  function changePeriod(set: (v: string) => void, value: string) {
    set(value); setSubmitError(''); setAcceptedQuoteId(''); setChoice(null)
  }
  function applyCode(value: string) {
    const trimmed = value.trim()
    setCode(trimmed); setAppliedCode(trimmed); setAcceptedQuoteId(''); setChoice(null); setSubmitError(''); setRevision(r => r + 1)
  }
  function refreshQuote() { setAcceptedQuoteId(''); setChoice(null); setSubmitError(''); setRevision(r => r + 1) }

  async function submit() {
    if (inFlight.current || !quote || !collateral || !canQuote) return
    if (!pending && (!acknowledged || unappliedCode || result.loading || rentalPeriodError(start, end) || !valid || Date.parse(quote.expiresAt) <= Date.now())) return
    const attempt = pending ?? { quote, request: { quoteId: quote.quoteId, collateralType: collateral, collateralAcknowledged: true }, key: crypto.randomUUID() }
    inFlight.current = true; setBusy(true); setSubmitError(''); setPending(attempt)
    try {
      const response = await bookingApi.submit(attempt.request, attempt.key)
      setBookingId(response.bookingId)
    } catch (err) {
      // Unknown outcome: keep the original payload and key; never silently create a second booking.
      if (canEditRejectedSubmission(err)) { setPending(null); refreshQuote() }
      if (err instanceof ApiClientError && err.errors.some(e => ['VEHICLE_UNAVAILABLE', 'VEHICLE_SCHEDULE_CONFLICT'].includes(e.code))) {
        const latest = await vehicleApi.availability(vehicleId, toVietnamUtc(start), toVietnamUtc(end)).catch(() => null)
        setSubmitError(latest && !latest.isAvailable ? rentalAvailabilityMessage(latest) : errorText(err))
      } else setSubmitError(errorText(err))
    } finally { inFlight.current = false; setBusy(false) }
  }

  if (bookingId) return <section className={panel} aria-live="polite"><h2 className="text-xl font-bold text-green-700">Đã gửi yêu cầu thuê</h2><p>Chủ xe cần phản hồi. Chuyến thuê chưa được xác nhận.</p><Link className={button} to={`/my-bookings/${bookingId}`}>Xem yêu cầu thuê</Link></section>

  return <section className={`${panel} vd-rental`} aria-label="Đặt xe và báo giá">
    <h2 className="text-xl font-bold">Đặt xe tự lái</h2>
    <p className="text-sm text-slate-600">Chọn lịch thuê, xem giá và gửi yêu cầu ngay tại đây.</p>
    <fieldset disabled={locked} className="space-y-3">
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-1 xl:grid-cols-2">
        <SearchDateTime label="Nhận xe" disabled={locked} value={start} onChange={v => changePeriod(setStart, v)} />
        <SearchDateTime label="Trả xe" disabled={locked} min={start ? shiftMinutes(start, 120) : ''} max={start ? shiftMinutes(start, 43200) : ''} minimumHint="Thời gian thuê xe tối thiểu là 2 giờ" value={end} onChange={v => changePeriod(setEnd, v)} />
      </div>
      <p className="text-xs leading-relaxed text-slate-600">Thuê xe theo giờ áp dụng cho chuyến từ 2 đến 8 giờ. Trên 8 giờ tính giá theo ngày.</p>
      {periodError && <ErrorNotice error={periodError}/>}
      {(!start || !end) && <p className="text-sm text-slate-500">Chọn đầy đủ ngày nhận và trả xe để xem báo giá.</p>}
      {ready && !canQuote && <div className="rounded-lg bg-blue-50 p-3 text-sm text-blue-900">{signedIn ? <>Cần tài khoản khách thuê đã xác minh để gửi yêu cầu. <Link className="underline" to="/account">Kiểm tra hồ sơ</Link>.</> : <>Vui lòng <Link className="underline" to="/login">đăng nhập</Link> bằng tài khoản khách thuê để xem báo giá và đặt xe.</>}</div>}
      {valid && ready && !canQuote && <><ErrorNotice error={availability.error}/>{availability.loading ? <p role="status">Đang kiểm tra lịch thuê…</p> : availability.data && <p className={availability.data.isAvailable ? 'text-green-700' : 'text-red-700'}>{availability.data.isAvailable ? 'Xe có thể thuê trong khoảng đã chọn.' : rentalAvailabilityMessage(availability.data)}</p>}</>}
      {valid && canQuote && <div className="space-y-2 rounded-xl border border-slate-200 p-3">
        <label className="block text-sm font-medium" htmlFor="rental-voucher">Mã ưu đãi (không bắt buộc)</label>
        <div className="flex flex-wrap gap-2"><input id="rental-voucher" className={`${field} min-w-0 flex-1`} value={code} onChange={e => { setCode(e.target.value); setAcceptedQuoteId('') }} placeholder="Nhập mã voucher" maxLength={64}/><button type="button" className={secondary} onClick={() => applyCode(code)}>Áp dụng</button></div>
        <div className="flex flex-wrap gap-3 text-sm"><button type="button" className="text-blue-700 underline" onClick={() => setShowPromos(v => !v)}>{showPromos ? 'Ẩn ưu đãi' : 'Xem voucher khả dụng'}</button>{(code || appliedCode) && <button type="button" className="text-slate-600 underline" onClick={() => applyCode('')}>Bỏ mã</button>}</div>
        {unappliedCode && <p className="text-sm text-amber-700">Bấm Áp dụng để cập nhật báo giá theo mã vừa nhập.</p>}
        {showPromos && <><ErrorNotice error={promos.error}/>{promos.loading ? <p role="status">Đang tải ưu đãi…</p> : promos.data?.length === 0 ? <p className="text-sm text-slate-500">Chưa có voucher phù hợp.</p> : promos.data?.map(p => <div key={p.promotionId} className="space-y-2 rounded-lg border border-slate-200 p-3 text-sm"><p className="font-semibold">{p.code} · {p.name}</p><p>Giảm {formatMoney(p.discountAmount)}</p>{p.description && <p>{p.description}</p>}{p.minBillableDays !== null && <p>Thuê theo ngày, tối thiểu {p.minBillableDays} ngày tính tiền.</p>}<p>Hết hạn: {formatDateTime(p.endsAt)}</p>{p.reasonCode && p.reasonCode !== 'FINAL_QUOTE_REQUIRED' && <p>{promotionMessage(p.reasonCode)}</p>}<button type="button" className={secondary} disabled={p.eligible === false} onClick={() => applyCode(p.code)}>Áp dụng mã</button></div>)}</>}
      </div>}
    </fieldset>
    {valid && canQuote && !pending && <>{result.loading && <p role="status" className="text-sm text-blue-700">Đang kiểm tra lịch và cập nhật giá…</p>}<ErrorNotice error={result.error}/>{result.error && <button type="button" className={secondary} onClick={refreshQuote}>Thử lấy báo giá lại</button>}</>}
    {quote && (pending || (valid && !result.loading && !result.error)) && <div className="space-y-3 rounded-xl border border-blue-200 bg-blue-50/50 p-4">
      <p className="text-sm font-medium text-green-700">{unappliedCode && !pending ? 'Báo giá trước khi áp dụng mã mới' : 'Đã kiểm tra lịch và nhận báo giá'}</p>
      <p className="text-sm">{formatDateTime(quote.scheduledStartAt)} – {formatDateTime(quote.scheduledEndAt)}</p>
      <div className="border-b border-blue-200 pb-3"><p className="text-sm text-slate-600">Tổng tiền thuê</p><p className="text-2xl font-bold text-blue-700">{formatMoney(quote.totalRentalFee)}</p></div>
      <QuoteAmounts quote={quote}/>
      {quote.promotionCode && <p className="text-sm font-medium text-green-700">Mã đã áp dụng: {quote.promotionCode}</p>}
      <p className="text-xs text-slate-600">Báo giá có hiệu lực đến {formatDateTime(quote.expiresAt)}.</p>
      {!pending && expired && <><ErrorNotice error="Báo giá đã hết hạn. Vui lòng cập nhật giá."/><button type="button" className={secondary} onClick={refreshQuote}>Cập nhật báo giá</button></>}
      <p className="text-sm">Tài sản bảo đảm khi nhận xe: {formatMoney(quote.collateralRequiredAmount)}. Giao trực tiếp cho chủ xe, không tính vào khoản ứng trước online.</p>
      <fieldset disabled={locked || expired || unappliedCode} className="space-y-2">
        <label className="block text-sm">Hình thức bảo đảm<select className={field} value={collateral ?? ''} onChange={e => { const type = quote.allowedCollateralTypes.find(t => t === e.target.value); if (type) setChoice({quoteId: quote.quoteId, type}); setAcceptedQuoteId('') }}>{quote.allowedCollateralTypes.map(t => <option key={t} value={t}>{t === 'CASH_15M' ? 'Tiền mặt' : 'Giấy đăng ký xe máy đủ điều kiện'}</option>)}</select></label>
        <label className="flex items-start gap-2 text-sm"><input className="mt-1" type="checkbox" checked={acknowledged} onChange={e => setAcceptedQuoteId(e.target.checked ? quote.quoteId : '')}/> Tôi chấp nhận báo giá và điều kiện tài sản bảo đảm.</label>
      </fieldset>
      <p className="text-sm">Yêu cầu chỉ được xác nhận sau khi chủ xe đồng ý và hoàn tất khoản ứng trước.</p>
      <CancellationPolicyNotice version={quote.cancellationPolicyVersion}/>
      <button type="button" className={`${button} w-full`} disabled={busy || !canQuote || (!pending && (!acknowledged || !collateral || expired || unappliedCode))} onClick={() => void submit()}>{busy ? 'Đang gửi yêu cầu…' : pending ? 'Thử lại cùng yêu cầu' : 'Gửi yêu cầu thuê'}</button>
    </div>}
    <ErrorNotice error={submitError}/>
    {pending && submitError && <p className="text-sm">Kết quả chưa rõ. Thử lại cùng yêu cầu hoặc kiểm tra <Link className="underline" to="/my-bookings">lịch sử thuê</Link> trước khi tạo yêu cầu khác.</p>}
  </section>
}
