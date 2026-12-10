import './paymentPages.css'
import { useCallback, useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { ErrorState } from '../../../shared/components/ErrorState'
import { LoadingState } from '../../../shared/components/LoadingState'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import type { PaymentSessionDto, PaymentSummaryDto } from '../../../shared/types/contracts'
import { paymentApi } from '../api/paymentApi'
import {
  button,
  overallPaymentStatusText,
  panel,
  paymentErrorText,
  paymentKindText,
  paymentMethodText,
  secondary,
  sessionStatusText,
} from '../components/paymentHelpers'

export function PaymentResultPage() {
  const [searchParams] = useSearchParams()
  const sessionId = searchParams.get('sessionId') ?? ''

  const [session, setSession] = useState<PaymentSessionDto | null>(null)
  const [summary, setSummary] = useState<PaymentSummaryDto | null>(null)
  const [loading, setLoading] = useState(Boolean(sessionId))
  const [error, setError] = useState('')

  const fetchResult = useCallback(async (id: string) => {
    setLoading(true)
    setError('')
    try {
      const currentSession = await paymentApi.getSession(id)
      setSession(currentSession)
      const currentSummary = await paymentApi.getSummary(currentSession.bookingId)
      setSummary(currentSummary)
    } catch (e) {
      setError(paymentErrorText(e))
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    if (!sessionId) return
    let active = true
    Promise.resolve().then(async () => {
      if (!active) return
      setLoading(true)
      setError('')
      try {
        const currentSession = await paymentApi.getSession(sessionId)
        if (!active) return
        setSession(currentSession)
        const currentSummary = await paymentApi.getSummary(currentSession.bookingId)
        if (!active) return
        setSummary(currentSummary)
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
  }, [sessionId])

  if (!sessionId) {
    return (
      <main className="mr-pay-page mx-auto max-w-2xl space-y-4 p-6">
        <section className={panel}>
          <h1 className="text-2xl font-bold">Kết quả thanh toán</h1>
          <p className="text-slate-600">Không tìm thấy mã phiên thanh toán trong đường dẫn trả về.</p>
          <Link className={button} to="/my-bookings">
            Về danh sách chuyến thuê
          </Link>
        </section>
      </main>
    )
  }

  const isSuccess = session?.sessionStatus === 'SUCCEEDED'
  const isApplied = session && summary && (session.paymentKind === 'ADVANCE'
    ? summary.appliedAdvanceAmount >= session.amount
    : summary.appliedRemainingAmount >= session.amount)
  const isFailed = session?.sessionStatus === 'FAILED' || session?.sessionStatus === 'EXPIRED'

  return (
    <main className="mr-pay-page mx-auto max-w-2xl space-y-4 p-6">
      <section className={panel}>
        <h1 className="text-2xl font-bold">Kết quả thanh toán</h1>

        {loading && <LoadingState message="Đang xác minh trạng thái thanh toán…" />}
        {error && <ErrorState message={error} />}

        {session && (
          <div className="space-y-3">
            <div
              className={`rounded-lg border p-4 ${
                isSuccess
                  ? 'border-green-200 bg-green-50 text-green-900'
                  : isFailed
                    ? 'border-red-200 bg-red-50 text-red-900'
                    : 'border-amber-200 bg-amber-50 text-amber-900'
              }`}
            >
              {session.isSimulated && <p className="text-sm font-semibold">Chế độ kiểm thử · Không phát sinh tiền thật</p>}
              <p className="text-lg font-bold">
                {session.isSimulated && isSuccess && !isApplied ? 'Đã ghi nhận giao dịch' : sessionStatusText[session.sessionStatus] ?? session.sessionStatus}
              </p>
              {session.isSimulated && isSuccess && !isApplied && <p className="text-sm">Khoản tiền chưa được ghi nhận vào chuyến thuê. Kiểm tra trạng thái bên dưới hoặc làm mới.</p>}
              <p className="text-sm">
                Khoản thanh toán: {paymentKindText[session.paymentKind]} ·{' '}
                {session.paymentMethod === 'VNPAY' ? (session.isSimulated ? 'QR nội bộ (kiểm thử)' : 'VNPAY') : paymentMethodText[session.paymentMethod]}
              </p>
            </div>

            <dl className="grid grid-cols-2 gap-2 text-sm">
              <dt className="text-slate-500">Mã phiên</dt>
              <dd className="break-all text-right font-mono text-xs">{session.sessionId}</dd>
              <dt className="text-slate-500">Số tiền</dt>
              <dd className="text-right font-semibold">{formatMoney(session.amount)}</dd>
              <dt className="text-slate-500">Hết hạn lúc</dt>
              <dd className="text-right">{formatDateTime(session.expiresAt)}</dd>
              {summary && (
                <>
                  <dt className="text-slate-500">Trạng thái chuyến thuê</dt>
                  <dd className="text-right font-semibold">
                    {overallPaymentStatusText[summary.paymentStatus] ?? summary.paymentStatus}
                  </dd>
                  <dt className="text-slate-500">Số tiền còn lại</dt>
                  <dd className="text-right font-semibold">{formatMoney(summary.outstandingAmount)}</dd>
                </>
              )}
            </dl>

            <div className="flex flex-wrap gap-3 pt-2">
              {session.checkoutUrl && <Link className={button} to={session.checkoutUrl}>Tiếp tục thanh toán</Link>}
              <Link className={button} to={`/my-bookings/${session.bookingId}`}>
                Xem chi tiết chuyến thuê
              </Link>
              <button
                type="button"
                className={secondary}
                disabled={loading}
                onClick={() => void fetchResult(sessionId)}
              >
                Kiểm tra lại trạng thái
              </button>
              <Link className={secondary} to="/payments/my-transactions">
                Lịch sử giao dịch
              </Link>
            </div>
          </div>
        )}
      </section>
    </main>
  )
}