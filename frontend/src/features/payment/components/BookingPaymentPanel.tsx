import { useCallback, useEffect, useState } from 'react'
import { ErrorState } from '../../../shared/components/ErrorState'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import type {
  PaymentSessionDto,
  PaymentSummaryDto,
  PaymentTransactionDto,
  RefundDto,
} from '../../../shared/types/contracts'
import type { PaymentMethod } from '../../../shared/types/enums'
import { paymentApi } from '../api/paymentApi'
import {
  applicationStatusText,
  button,
  overallPaymentStatusText,
  panel,
  paymentErrorText,
  paymentKindText,
  paymentMethodText,
  refundMethodText,
  refundStatusText,
  secondary,
  sessionStatusText,
  transactionStatusText,
} from './paymentHelpers'

interface BookingPaymentPanelProps {
  bookingId: string
  isRenter: boolean
  allowedActions: string[]
  initialSummary: PaymentSummaryDto
  onPaymentUpdated: () => void
}

export function BookingPaymentPanel({
  bookingId,
  isRenter,
  allowedActions,
  initialSummary,
  onPaymentUpdated,
}: BookingPaymentPanelProps) {
  const [summary, setSummary] = useState<PaymentSummaryDto>(initialSummary)
  const [syncedBookingId, setSyncedBookingId] = useState(bookingId)
  const [transactions, setTransactions] = useState<PaymentTransactionDto[]>([])
  const [refunds, setRefunds] = useState<RefundDto[]>([])
  const [remainingMethod, setRemainingMethod] = useState<PaymentMethod>('VNPAY')
  const [activeSession, setActiveSession] = useState<PaymentSessionDto | null>(null)
  const [busy, setBusy] = useState(false)
  const [loadingDetails, setLoadingDetails] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const currentSummary = syncedBookingId === bookingId ? summary : initialSummary

  const refreshPaymentDetails = useCallback(async () => {
    setLoadingDetails(true)
    try {
      const [latestSummary, txPage, refundPage] = await Promise.all([
        paymentApi.getSummary(bookingId),
        paymentApi.getBookingTransactions(bookingId, 1),
        paymentApi.getBookingRefunds(bookingId, 1),
      ])
      setSyncedBookingId(bookingId)
      setSummary(latestSummary)
      setTransactions(txPage.items)
      setRefunds(refundPage.items)
    } catch (e) {
      setError(paymentErrorText(e))
    } finally {
      setLoadingDetails(false)
    }
  }, [bookingId])

  useEffect(() => {
    let active = true
    Promise.resolve().then(async () => {
      if (!active) return
      setLoadingDetails(true)
      try {
        const [latestSummary, txPage, refundPage] = await Promise.all([
          paymentApi.getSummary(bookingId),
          paymentApi.getBookingTransactions(bookingId, 1),
          paymentApi.getBookingRefunds(bookingId, 1),
        ])
        if (!active) return
        setSyncedBookingId(bookingId)
        setSummary(latestSummary)
        setTransactions(txPage.items)
        setRefunds(refundPage.items)
      } catch (e) {
        if (!active) return
        setError(paymentErrorText(e))
      } finally {
        if (active) setLoadingDetails(false)
      }
    })
    return () => {
      active = false
    }
  }, [bookingId])

  // Poll simulated cash session until the background worker confirms it.
  useEffect(() => {
    if (!activeSession || activeSession.paymentMethod !== 'CASH_SIMULATED') return
    if (activeSession.sessionStatus !== 'PENDING') return

    const timer = window.setInterval(() => {
      void (async () => {
        try {
          const updated = await paymentApi.getSession(activeSession.sessionId)
          setActiveSession(updated)
          if (updated.sessionStatus !== 'PENDING') {
            window.clearInterval(timer)
            setNotice('Thanh toán tiền mặt mô phỏng đã được xác nhận.')
            await refreshPaymentDetails()
            onPaymentUpdated()
          }
        } catch {
          // Keep polling until the session expires or succeeds.
        }
      })()
    }, 1500)

    return () => window.clearInterval(timer)
  }, [activeSession, refreshPaymentDetails, onPaymentUpdated])

  async function handlePayAdvance() {
    setBusy(true)
    setError('')
    setNotice('')
    try {
      const session = await paymentApi.createAdvanceSession(bookingId)
      setActiveSession(session)
      if (session.checkoutUrl) {
        window.location.assign(session.checkoutUrl)
      }
    } catch (e) {
      setError(paymentErrorText(e))
    } finally {
      setBusy(false)
    }
  }

  async function handlePayRemaining() {
    setBusy(true)
    setError('')
    setNotice('')
    try {
      const session = await paymentApi.createRemainingSession(bookingId, remainingMethod)
      setActiveSession(session)
      if (session.checkoutUrl) {
        window.location.assign(session.checkoutUrl)
        return
      }
      if (session.paymentMethod === 'CASH_SIMULATED') {
        setNotice('Đã tạo yêu cầu thanh toán tiền mặt mô phỏng. Hệ thống sẽ tự xác nhận sau vài giây.')
      }
    } catch (e) {
      setError(paymentErrorText(e))
    } finally {
      setBusy(false)
    }
  }

  const canPayAdvance =
    isRenter &&
    (allowedActions.includes('PAY_ADVANCE') || currentSummary.eligiblePaymentKinds.includes('ADVANCE'))
  const canPayRemaining =
    isRenter &&
    (allowedActions.includes('PAY_REMAINING') ||
      currentSummary.eligiblePaymentKinds.includes('REMAINING'))

  return (
    <section className={panel}>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-xl font-bold">Thanh toán & Hoàn tiền</h2>
        <button
          type="button"
          className={secondary}
          disabled={loadingDetails || busy}
          onClick={() => void refreshPaymentDetails()}
        >
          Làm mới thanh toán
        </button>
      </div>

      {error && <ErrorState message={error} />}
      {notice && (
        <p role="status" className="rounded-lg border border-green-200 bg-green-50 p-3 text-sm text-green-800">
          {notice}
        </p>
      )}

      <dl className="grid grid-cols-2 gap-2 rounded-lg bg-slate-50 p-4 text-sm sm:grid-cols-3">
        <div>
          <dt className="text-slate-500">Trạng thái thanh toán</dt>
          <dd className="font-semibold">
            {overallPaymentStatusText[currentSummary.paymentStatus] ?? currentSummary.paymentStatus}
          </dd>
        </div>
        <div>
          <dt className="text-slate-500">Đã thanh toán ứng trước</dt>
          <dd className="font-semibold">
            {formatMoney(currentSummary.appliedAdvanceAmount)} / {formatMoney(currentSummary.advancePaymentAmount)}
          </dd>
        </div>
        <div>
          <dt className="text-slate-500">Đã thanh toán còn lại</dt>
          <dd className="font-semibold">
            {formatMoney(currentSummary.appliedRemainingAmount)} / {formatMoney(currentSummary.remainingRentalFee)}
          </dd>
        </div>
        <div>
          <dt className="text-slate-500">Còn phải thanh toán</dt>
          <dd className="font-semibold text-blue-700">{formatMoney(currentSummary.outstandingAmount)}</dd>
        </div>
        <div>
          <dt className="text-slate-500">Phí hủy / Đã hoàn</dt>
          <dd className="font-semibold">
            {formatMoney(currentSummary.cancellationFeeAmount)} / {formatMoney(currentSummary.refundAmount)}
          </dd>
        </div>
        <div>
          <dt className="text-slate-500">Đang chờ hoàn</dt>
          <dd className="font-semibold">{formatMoney(currentSummary.refundPendingAmount)}</dd>
        </div>
      </dl>

      {currentSummary.remainingDueAt &&
        currentSummary.appliedRemainingAmount < currentSummary.remainingRentalFee && (
          <p
            className={`text-sm ${
              currentSummary.remainingOverdue ? 'font-semibold text-red-700' : 'text-slate-600'
            }`}
          >
            Thời điểm phát sinh khoản còn lại: {formatDateTime(currentSummary.remainingDueAt)}
            {currentSummary.remainingOverdue ? ' · Đã quá hạn thanh toán (72 giờ).' : ''}
          </p>
        )}

      {currentSummary.hasUnresolvedTransactions && (
        <p className="rounded-lg border border-amber-200 bg-amber-50 p-3 text-sm text-amber-900">
          Đang có giao dịch hoặc yêu cầu hoàn tiền chưa chốt kết quả cuối cùng.
        </p>
      )}

      {/* Pay advance (40%) */}
      {canPayAdvance && (
        <div className="space-y-3 rounded-lg border border-blue-200 bg-blue-50 p-4">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div>
              <h3 className="font-semibold text-blue-950">Thanh toán tiền cọc ứng trước (40%)</h3>
              <p className="text-sm text-blue-900">
                Số tiền cần thanh toán: <strong>{formatMoney(currentSummary.advancePaymentAmount)}</strong> qua cổng VNPAY.
              </p>
            </div>
            <button type="button" className={button} disabled={busy} onClick={() => void handlePayAdvance()}>
              {busy ? 'Đang chuyển sang VNPAY…' : 'Thanh toán ứng trước qua VNPAY'}
            </button>
          </div>
        </div>
      )}

      {/* Pay remaining (60%) */}
      {canPayRemaining && (
        <div className="space-y-3 rounded-lg border border-blue-200 bg-blue-50 p-4">
          <h3 className="font-semibold text-blue-950">Thanh toán phần còn lại (60%)</h3>
          <p className="text-sm text-blue-900">
            Số tiền cần thanh toán: <strong>{formatMoney(currentSummary.remainingRentalFee)}</strong>
          </p>
          <div className="flex flex-wrap items-center gap-3">
            <label className="flex items-center gap-2 text-sm">
              <input
                type="radio"
                name={`remaining-method-${bookingId}`}
                checked={remainingMethod === 'VNPAY'}
                onChange={() => setRemainingMethod('VNPAY')}
              />
              VNPAY
            </label>
            <label className="flex items-center gap-2 text-sm">
              <input
                type="radio"
                name={`remaining-method-${bookingId}`}
                checked={remainingMethod === 'CASH_SIMULATED'}
                onChange={() => setRemainingMethod('CASH_SIMULATED')}
              />
              Tiền mặt (mô phỏng)
            </label>
            <button type="button" className={button} disabled={busy} onClick={() => void handlePayRemaining()}>
              {busy
                ? 'Đang tạo phiên…'
                : remainingMethod === 'VNPAY'
                  ? 'Thanh toán qua VNPAY'
                  : 'Xác nhận thanh toán tiền mặt'}
            </button>
          </div>
        </div>
      )}

      {activeSession && (
        <div className="rounded-lg border border-slate-200 bg-slate-50 p-3 text-sm">
          <p className="font-semibold">
            Phiên thanh toán gần nhất: {paymentKindText[activeSession.paymentKind]} ·{' '}
            {paymentMethodText[activeSession.paymentMethod]}
          </p>
          <p>
            Trạng thái: {sessionStatusText[activeSession.sessionStatus] ?? activeSession.sessionStatus} · Số tiền:{' '}
            {formatMoney(activeSession.amount)}
          </p>
          <p className="text-slate-600">Hết hạn lúc: {formatDateTime(activeSession.expiresAt)}</p>
        </div>
      )}

      {/* Booking transactions */}
      <div className="space-y-2">
        <h3 className="font-semibold">Giao dịch thanh toán của chuyến thuê ({transactions.length})</h3>
        {transactions.length === 0 ? (
          <p className="text-sm text-slate-600">Chưa có giao dịch thanh toán nào.</p>
        ) : (
          <div className="space-y-2">
            {transactions.map((tx) => (
              <div key={tx.transactionId} className="rounded-lg border border-slate-200 p-3 text-sm">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="font-semibold">
                    {paymentKindText[tx.paymentKind]} · {paymentMethodText[tx.paymentMethod]}
                  </span>
                  <span className="font-semibold">{formatMoney(tx.amount)}</span>
                </div>
                <p>
                  Kết quả: {transactionStatusText[tx.transactionStatus] ?? tx.transactionStatus} · Ghi nhận:{' '}
                  {applicationStatusText[tx.applicationStatus] ?? tx.applicationStatus}
                </p>
                <p className="text-xs text-slate-500">
                  Thời gian tạo: {formatDateTime(tx.recordedAt)}
                  {tx.gatewayPaidAt ? ` · Cổng xác nhận: ${formatDateTime(tx.gatewayPaidAt)}` : ''}
                  {tx.reasonCode ? ` · Mã lý do: ${tx.reasonCode}` : ''}
                </p>
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Booking refunds */}
      {refunds.length > 0 && (
        <div className="space-y-2">
          <h3 className="font-semibold">Lịch sử hoàn tiền ({refunds.length})</h3>
          <div className="space-y-2">
            {refunds.map((refund) => (
              <div key={refund.refundId} className="rounded-lg border border-slate-200 p-3 text-sm">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <span className="font-semibold">{refundMethodText[refund.refundMethod]}</span>
                  <span className="font-semibold">{formatMoney(refund.amount)}</span>
                </div>
                <p>
                  Trạng thái: {refundStatusText[refund.refundStatus] ?? refund.refundStatus} · Lý do:{' '}
                  {refund.reasonCode}
                </p>
                <p className="text-xs text-slate-500">
                  Tạo lúc: {formatDateTime(refund.createdAt)}
                  {refund.refundedAt ? ` · Hoàn thành lúc: ${formatDateTime(refund.refundedAt)}` : ''}
                </p>
              </div>
            ))}
          </div>
        </div>
      )}
    </section>
  )
}