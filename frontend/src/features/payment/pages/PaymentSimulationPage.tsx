import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { ErrorState } from '../../../shared/components/ErrorState'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import type { PaymentSessionDto } from '../../../shared/types/contracts'
import { paymentApi } from '../api/paymentApi'
import { button, panel, paymentErrorText, paymentKindText, secondary, sessionStatusText } from '../components/paymentHelpers'

export function PaymentSimulationPage() {
  const [params] = useSearchParams()
  const id = params.get('sessionId') ?? ''
  const navigate = useNavigate()
  const [session, setSession] = useState<PaymentSessionDto | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const controller = new AbortController()
    if (id) void paymentApi.getSession(id, controller.signal).then(data => {
      if (!controller.signal.aborted) setSession(data)
    }).catch(e => { if (!controller.signal.aborted) setError(paymentErrorText(e)) })
    const timer = window.setInterval(() => setNow(Date.now()), 1000)
    return () => { controller.abort(); window.clearInterval(timer) }
  }, [id])
  const current = session?.sessionId === id && session.isSimulated && session.paymentMethod === 'VNPAY' ? session : null
  const remaining = current ? Math.max(0, Math.ceil((Date.parse(current.expiresAt) - now) / 1000)) : 0
  const live = current?.sessionStatus === 'PENDING' && remaining > 0 && Boolean(current.checkoutUrl)
  async function confirm() {
    if (!current || !live || busy) return
    setBusy(true)
    setError('')
    try {
      await paymentApi.confirmSimulation(current.sessionId)
      navigate(`/payment/result?sessionId=${encodeURIComponent(current.sessionId)}`, { replace: true })
    } catch (e) {
      setError(paymentErrorText(e))
      try { setSession(await paymentApi.getSession(current.sessionId)) } catch { /* retain the original error */ }
    } finally { setBusy(false) }
  }
  return (
    <main className="mx-auto max-w-4xl space-y-4 p-4 sm:p-8">
      <div className="rounded-3xl bg-gradient-to-br from-slate-950 via-blue-950 to-blue-700 p-6 text-white shadow-lg sm:p-9">
        <p className="text-xs font-semibold tracking-widest text-blue-200">MRCAR / PAYMENT</p>
        <h1 className="mt-2 text-3xl font-bold">Thanh toán trực tuyến</h1>
        <p className="mt-2 text-blue-100">Cổng thanh toán MRcar</p>
      </div>
      <section className={panel}>
        <p role="note" className="rounded-xl border border-amber-200 bg-amber-50 p-3 text-sm font-medium text-amber-900">Chế độ kiểm thử · Không chuyển tiền thật.</p>
        {error && <ErrorState message={error} />}
        {!id && <p>Không tìm thấy mã phiên thanh toán.</p>}
        {id && !session && !error && <p role="status">Đang tải phiên thanh toán…</p>}
        {session && !current && <p>Phiên này không hỗ trợ thanh toán QR nội bộ.</p>}
        {current && <>
          <div className="grid gap-6 sm:grid-cols-2">
            <div className="flex flex-col items-center gap-3 rounded-2xl border border-slate-200 bg-slate-50 p-5 text-center">
              <h2 className="text-lg font-bold text-slate-900">Quét mã QR</h2>
              <div className="w-64 max-w-full rounded-xl bg-white p-2 shadow-sm">
                <img src="/images/payment/vnpay-qr-test.png" alt="VNPAY QR kiểm thử, không chuyển tiền thật" className="w-full" />
              </div>
            </div>
            <div className="space-y-4">
              <p className="text-sm text-slate-600">Số tiền thanh toán</p>
              <p className="text-3xl font-bold text-blue-700">{formatMoney(current.amount)}</p>
              <dl className="space-y-3 border-y border-slate-200 py-4 text-sm">
                <div><dt className="text-slate-500">Khoản thanh toán</dt><dd className="font-semibold">{paymentKindText[current.paymentKind]}</dd></div>
                <div><dt className="text-slate-500">Mã phiên</dt><dd className="break-all font-mono text-xs">{current.sessionId}</dd></div>
                <div><dt className="text-slate-500">Hết hạn</dt><dd>{formatDateTime(current.expiresAt)}</dd></div>
              </dl>
              <p role="status" className="rounded-xl bg-blue-50 p-3 font-semibold text-blue-900">
                {live ? `Thời gian còn lại: ${Math.floor(remaining / 60).toString().padStart(2, '0')}:${(remaining % 60).toString().padStart(2, '0')}` : remaining === 0 && current.sessionStatus === 'PENDING' ? 'Phiên thanh toán đã hết hạn' : sessionStatusText[current.sessionStatus]}
              </p>
              {live && <button type="button" disabled={busy} className={`${button} w-full py-3`} onClick={() => void confirm()}>{busy ? 'Đang xác nhận…' : 'Đã thanh toán'}</button>}
              {current.sessionStatus === 'SUCCEEDED' && <Link className={button} to={`/payment/result?sessionId=${current.sessionId}`}>Xem kết quả thanh toán</Link>}
              <Link className={`${secondary} block text-center`} to={`/my-bookings/${current.bookingId}`}>Quay về chuyến thuê</Link>
            </div>
          </div>
        </>}
        {!current && <Link className={secondary} to="/my-bookings">Về danh sách chuyến thuê</Link>}
      </section>
    </main>
  )
}
