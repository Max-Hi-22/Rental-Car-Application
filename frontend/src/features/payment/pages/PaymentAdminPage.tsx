import { useCallback, useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { EmptyState } from '../../../shared/components/EmptyState'
import { ErrorState } from '../../../shared/components/ErrorState'
import { LoadingState } from '../../../shared/components/LoadingState'
import type { PagedDto } from '../../../shared/types/api'
import type { PaymentTransactionDto, RefundDto } from '../../../shared/types/contracts'
import {
  PaymentKindValues,
  PaymentMethodValues,
  PaymentTransactionStatusValues,
  RefundMethodValues,
  RefundStatusValues,
  type PaymentKind,
  type PaymentMethod,
  type PaymentTransactionStatus,
  type RefundMethod,
  type RefundStatus,
} from '../../../shared/types/enums'
import { formatDateTime, formatMoney } from '../../../shared/utils/format'
import { paymentApi } from '../api/paymentApi'
import {
  applicationStatusText,
  button,
  field,
  panel,
  paymentErrorText,
  paymentKindText,
  paymentMethodText,
  refundMethodText,
  refundStatusText,
  secondary,
  transactionStatusText,
} from '../components/paymentHelpers'

export function PaymentAdminPage() {
  const [tab, setTab] = useState<'transactions' | 'refunds'>('transactions')
  const [reconcileBookingId, setReconcileBookingId] = useState('')
  const [reconcileKind, setReconcileKind] = useState<PaymentKind | ''>('')
  const [actionBusy, setActionBusy] = useState(false)
  const [actionNotice, setActionNotice] = useState('')
  const [actionError, setActionError] = useState('')

  // Transactions state
  const [txPage, setTxPage] = useState(1)
  const [txBookingId, setTxBookingId] = useState('')
  const [txStatus, setTxStatus] = useState<PaymentTransactionStatus | ''>('')
  const [txMethod, setTxMethod] = useState<PaymentMethod | ''>('')
  const [txData, setTxData] = useState<PagedDto<PaymentTransactionDto> | null>(null)
  const [txLoading, setTxLoading] = useState(false)
  const [txRevision, setTxRevision] = useState(0)

  // Refunds state
  const [rfPage, setRfPage] = useState(1)
  const [rfBookingId, setRfBookingId] = useState('')
  const [rfStatus, setRfStatus] = useState<RefundStatus | ''>('')
  const [rfMethod, setRfMethod] = useState<RefundMethod | ''>('')
  const [rfData, setRfData] = useState<PagedDto<RefundDto> | null>(null)
  const [rfLoading, setRfLoading] = useState(false)
  const [rfRevision, setRfRevision] = useState(0)

  const reloadCurrentTab = useCallback(() => {
    if (tab === 'transactions') {
      setTxRevision((n) => n + 1)
    } else {
      setRfRevision((n) => n + 1)
    }
  }, [tab])

  useEffect(() => {
    if (tab !== 'transactions') return
    let active = true
    Promise.resolve().then(async () => {
      if (!active) return
      setTxLoading(true)
      setActionError('')
      try {
        const res = await paymentApi.adminTransactions({
          bookingId: txBookingId.trim() || undefined,
          status: txStatus,
          method: txMethod,
          page: txPage,
        })
        if (!active) return
        setTxData(res)
      } catch (e) {
        if (!active) return
        setActionError(paymentErrorText(e))
      } finally {
        if (active) setTxLoading(false)
      }
    })
    return () => {
      active = false
    }
  }, [tab, txBookingId, txMethod, txPage, txStatus, txRevision])

  useEffect(() => {
    if (tab !== 'refunds') return
    let active = true
    Promise.resolve().then(async () => {
      if (!active) return
      setRfLoading(true)
      setActionError('')
      try {
        const res = await paymentApi.adminRefunds({
          bookingId: rfBookingId.trim() || undefined,
          status: rfStatus,
          method: rfMethod,
          page: rfPage,
        })
        if (!active) return
        setRfData(res)
      } catch (e) {
        if (!active) return
        setActionError(paymentErrorText(e))
      } finally {
        if (active) setRfLoading(false)
      }
    })
    return () => {
      active = false
    }
  }, [tab, rfBookingId, rfMethod, rfPage, rfStatus, rfRevision])

  async function handleReconcileBooking(e: React.FormEvent) {
    e.preventDefault()
    const id = reconcileBookingId.trim()
    if (!id) return
    setActionBusy(true)
    setActionError('')
    setActionNotice('')
    try {
      const result = await paymentApi.adminReconcileBooking(id, reconcileKind)
      setActionNotice(
        `Kết quả đối soát chuyến thuê ${id}: ${result.status}${
          result.transactionId ? ` · Mã giao dịch: ${result.transactionId}` : ''
        }`,
      )
      setTxRevision((n) => n + 1)
    } catch (err) {
      setActionError(paymentErrorText(err))
    } finally {
      setActionBusy(false)
    }
  }

  async function handleReconcileRefund(refundId: string) {
    setActionBusy(true)
    setActionError('')
    setActionNotice('')
    try {
      const res = await paymentApi.adminReconcileRefund(refundId)
      setActionNotice(
        `Đối soát hoàn tiền ${res.refundId}: ${refundStatusText[res.status] ?? res.status}`,
      )
      setRfRevision((n) => n + 1)
    } catch (err) {
      setActionError(paymentErrorText(err))
    } finally {
      setActionBusy(false)
    }
  }

  async function handleRetryRefund(refundId: string) {
    if (!window.confirm('Gửi lại yêu cầu hoàn tiền cho giao dịch này?')) return
    setActionBusy(true)
    setActionError('')
    setActionNotice('')
    try {
      await paymentApi.adminRetryRefund(refundId)
      setActionNotice(`Đã gửi lại yêu cầu hoàn tiền ${refundId}.`)
      setRfRevision((n) => n + 1)
    } catch (err) {
      setActionError(paymentErrorText(err))
    } finally {
      setActionBusy(false)
    }
  }

  return (
    <main className="mx-auto max-w-6xl space-y-5 p-6">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 className="text-2xl font-bold">Quản lý thanh toán & Hoàn tiền</h1>
        <button type="button" className={secondary} onClick={reloadCurrentTab}>
          Tải lại danh sách
        </button>
      </div>

      {actionError && <ErrorState message={actionError} />}
      {actionNotice && (
        <p role="status" className="rounded-lg border border-green-200 bg-green-50 p-3 text-sm text-green-800">
          {actionNotice}
        </p>
      )}

      {/* Manual booking reconciliation */}
      <form className={`${panel} grid gap-3 sm:grid-cols-3`} onSubmit={(e) => void handleReconcileBooking(e)}>
        <div className="sm:col-span-3">
          <h2 className="font-bold">Đối soát thanh toán theo chuyến thuê</h2>
        </div>
        <label className="block text-sm">
          Mã Booking (UUID)
          <input
            className={field}
            required
            placeholder="Nhập bookingId..."
            value={reconcileBookingId}
            onChange={(e) => setReconcileBookingId(e.target.value)}
          />
        </label>
        <label className="block text-sm">
          Khoản thanh toán
          <select
            className={field}
            value={reconcileKind}
            onChange={(e) => setReconcileKind(e.target.value as PaymentKind | '')}
          >
            <option value="">Tất cả (Ứng trước & Còn lại)</option>
            {PaymentKindValues.map((k) => (
              <option key={k} value={k}>
                {paymentKindText[k]}
              </option>
            ))}
          </select>
        </label>
        <div className="flex items-end">
          <button type="submit" className={button} disabled={actionBusy || !reconcileBookingId.trim()}>
            Đối soát ngay
          </button>
        </div>
      </form>

      {/* Tabs */}
      <div className="flex gap-2">
        <button
          type="button"
          className={tab === 'transactions' ? button : secondary}
          onClick={() => setTab('transactions')}
        >
          Giao dịch thanh toán
        </button>
        <button
          type="button"
          className={tab === 'refunds' ? button : secondary}
          onClick={() => setTab('refunds')}
        >
          Yêu cầu hoàn tiền
        </button>
      </div>

      {tab === 'transactions' ? (
        <div className="space-y-4">
          <div className={`${panel} grid gap-3 sm:grid-cols-3`}>
            <label className="block text-sm">
              Mã Booking (UUID)
              <input
                className={field}
                value={txBookingId}
                onChange={(e) => {
                  setTxBookingId(e.target.value)
                  setTxPage(1)
                }}
              />
            </label>
            <label className="block text-sm">
              Trạng thái
              <select
                className={field}
                value={txStatus}
                onChange={(e) => {
                  setTxStatus(e.target.value as PaymentTransactionStatus | '')
                  setTxPage(1)
                }}
              >
                <option value="">Tất cả</option>
                {PaymentTransactionStatusValues.map((s) => (
                  <option key={s} value={s}>
                    {transactionStatusText[s]}
                  </option>
                ))}
              </select>
            </label>
            <label className="block text-sm">
              Phương thức
              <select
                className={field}
                value={txMethod}
                onChange={(e) => {
                  setTxMethod(e.target.value as PaymentMethod | '')
                  setTxPage(1)
                }}
              >
                <option value="">Tất cả</option>
                {PaymentMethodValues.map((m) => (
                  <option key={m} value={m}>
                    {paymentMethodText[m]}
                  </option>
                ))}
              </select>
            </label>
          </div>

          {txLoading && <LoadingState />}
          {txData && !txLoading && (
            <>
              <p className="text-sm text-slate-600">Tổng cộng {txData.totalItems} giao dịch</p>
              {txData.items.length === 0 ? (
                <EmptyState message="Không có giao dịch nào." />
              ) : (
                <div className="space-y-3">
                  {txData.items.map((tx) => (
                    <article key={tx.transactionId} className={panel}>
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div>
                          <h3 className="font-bold">
                            {paymentKindText[tx.paymentKind]} · {tx.paymentMethod === 'VNPAY' ? (tx.isSimulated ? 'QR nội bộ (kiểm thử)' : 'VNPAY') : paymentMethodText[tx.paymentMethod]}
                          </h3>
                          <p className="break-all text-xs text-slate-500">
                            TX: {tx.transactionId} · Booking: {tx.bookingId}
                          </p>
                        </div>
                        <span className="text-lg font-bold">{formatMoney(tx.amount)}</span>
                      </div>
                      <p className="text-sm">
                        Kết quả: {transactionStatusText[tx.transactionStatus]} · Áp dụng:{' '}
                        {applicationStatusText[tx.applicationStatus]}
                      </p>
                      <div className="flex flex-wrap items-center justify-between gap-2 text-xs text-slate-500">
                        <span>Tạo lúc: {formatDateTime(tx.recordedAt)}</span>
                        <Link className="font-medium text-blue-700 underline" to={`/admin/bookings/${tx.bookingId}`}>
                          Xem chuyến thuê
                        </Link>
                      </div>
                    </article>
                  ))}
                </div>
              )}

              <nav aria-label="Phân trang" className="flex items-center justify-between gap-3">
                <button
                  type="button"
                  className={secondary}
                  disabled={txPage <= 1}
                  onClick={() => setTxPage((p) => p - 1)}
                >
                  Trước
                </button>
                <span>
                  Trang {txPage} / {Math.max(txData.totalPages, 1)}
                </span>
                <button
                  type="button"
                  className={secondary}
                  disabled={txPage >= txData.totalPages}
                  onClick={() => setTxPage((p) => p + 1)}
                >
                  Sau
                </button>
              </nav>
            </>
          )}
        </div>
      ) : (
        <div className="space-y-4">
          <div className={`${panel} grid gap-3 sm:grid-cols-3`}>
            <label className="block text-sm">
              Mã Booking (UUID)
              <input
                className={field}
                value={rfBookingId}
                onChange={(e) => {
                  setRfBookingId(e.target.value)
                  setRfPage(1)
                }}
              />
            </label>
            <label className="block text-sm">
              Trạng thái hoàn tiền
              <select
                className={field}
                value={rfStatus}
                onChange={(e) => {
                  setRfStatus(e.target.value as RefundStatus | '')
                  setRfPage(1)
                }}
              >
                <option value="">Tất cả</option>
                {RefundStatusValues.map((s) => (
                  <option key={s} value={s}>
                    {refundStatusText[s]}
                  </option>
                ))}
              </select>
            </label>
            <label className="block text-sm">
              Phương thức hoàn
              <select
                className={field}
                value={rfMethod}
                onChange={(e) => {
                  setRfMethod(e.target.value as RefundMethod | '')
                  setRfPage(1)
                }}
              >
                <option value="">Tất cả</option>
                {RefundMethodValues.map((m) => (
                  <option key={m} value={m}>
                    {refundMethodText[m]}
                  </option>
                ))}
              </select>
            </label>
          </div>

          {rfLoading && <LoadingState />}
          {rfData && !rfLoading && (
            <>
              <p className="text-sm text-slate-600">Tổng cộng {rfData.totalItems} yêu cầu hoàn tiền</p>
              {rfData.items.length === 0 ? (
                <EmptyState message="Không có yêu cầu hoàn tiền nào." />
              ) : (
                <div className="space-y-3">
                  {rfData.items.map((rf) => (
                    <article key={rf.refundId} className={panel}>
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div>
                          <h3 className="font-bold">
                            {refundMethodText[rf.refundMethod]} · {refundStatusText[rf.refundStatus]}
                          </h3>
                          <p className="break-all text-xs text-slate-500">
                            Refund: {rf.refundId} · Booking: {rf.bookingId}
                          </p>
                        </div>
                        <span className="text-lg font-bold">{formatMoney(rf.amount)}</span>
                      </div>
                      <p className="text-sm">Lý do: {rf.reasonCode}</p>
                      <p className="text-xs text-slate-500">
                        Tạo lúc: {formatDateTime(rf.createdAt)}
                        {rf.refundedAt ? ` · Hoàn lúc: ${formatDateTime(rf.refundedAt)}` : ''}
                      </p>
                      <div className="flex flex-wrap gap-2 pt-1">
                        {(rf.refundStatus === 'PENDING' || rf.refundStatus === 'UNKNOWN') && (
                          <button
                            type="button"
                            className={secondary}
                            disabled={actionBusy}
                            onClick={() => void handleReconcileRefund(rf.refundId)}
                          >
                            Đối soát hoàn tiền
                          </button>
                        )}
                        {rf.refundStatus === 'FAILED' && (
                          <button
                            type="button"
                            className={button}
                            disabled={actionBusy}
                            onClick={() => void handleRetryRefund(rf.refundId)}
                          >
                            Gửi lại hoàn tiền
                          </button>
                        )}
                        <Link className={secondary} to={`/admin/bookings/${rf.bookingId}`}>
                          Xem chuyến thuê
                        </Link>
                      </div>
                    </article>
                  ))}
                </div>
              )}

              <nav aria-label="Phân trang" className="flex items-center justify-between gap-3">
                <button
                  type="button"
                  className={secondary}
                  disabled={rfPage <= 1}
                  onClick={() => setRfPage((p) => p - 1)}
                >
                  Trước
                </button>
                <span>
                  Trang {rfPage} / {Math.max(rfData.totalPages, 1)}
                </span>
                <button
                  type="button"
                  className={secondary}
                  disabled={rfPage >= rfData.totalPages}
                  onClick={() => setRfPage((p) => p + 1)}
                >
                  Sau
                </button>
              </nav>
            </>
          )}
        </div>
      )}
    </main>
  )
}